using UnityEngine;
using System.Collections.Generic;
using Boxing.Combat;
using Boxing.Physics;
using Boxing.Events;
using Boxing.Data;
using Boxing.Sensors;
using Boxing.AI;
using Boxing.States;
using FIMSpace.FProceduralAnimation;
using BoxingAI.Input.Core;

namespace Boxing.Character
{
    /// <summary>
    /// 玩家角色控制器
    /// 
    /// 职责：负责实例化 CharacterBase、接收 Keyboard/VoiceInput、并每帧调用 Character.Update()。
    /// 
    /// PlayerCharacterController 是玩家角色的 MonoBehaviour 包装器，它：
    /// - 在 Awake() 中实例化 CharacterBase
    /// - 在 Update() 中调用 CharacterBase.Update()
    /// - 接收键盘输入或语音输入，转换为命令并传递给 CharacterBase.CommandProcessor
    /// - 作为 Unity 生命周期和纯逻辑层之间的桥梁
    /// </summary>
    public class PlayerCharacterController : MonoBehaviour
    {
        #region Private Fields
        
        [Header("角色配置")]
        [Tooltip("角色属性配置（ScriptableObject）")]
        [SerializeField] private CharacterStatsConfigSO m_StatsConfig;
        
        [Header("输入系统")]
        [Tooltip("语音输入系统管理器（可选）")]
        [SerializeField] private VoiceInputSystemManager m_VoiceInputSystem;
        
        [Header("物理与动画")]
        [Tooltip("混合动画物理控制器（必须在角色 GameObject 上添加）")]
        [SerializeField] private HybridAnimationPhysicsController m_HybridController;
        
        [Header("AI 自驱动配置（教练模式）")]
        [Tooltip("可用动作列表（用于创建 UtilityAIStrategy）。拖入 Move_Fwd, LeftHook 等 ActionConfigSO")]
        [SerializeField] private List<ActionConfigSO> m_AvailableActions = new List<ActionConfigSO>();
        
        [Tooltip("对手角色（用于 AI 决策）。如果不设置，将自动查找场景中的 AICharacterController")]
        [SerializeField] private CharacterBase m_Opponent;
        
        [Tooltip("是否启用 AI 自驱动（教练模式）。启用后，角色会自动执行 AI 决策，玩家可以通过按键或语音指令干预")]
        [SerializeField] private bool m_EnableAutoPilot = true;
        
        [Header("AI 行为配置（教练模式）")]
        [Tooltip("AI 行为配置（包含距离参数和性格参数）。用于教练模式的AI自驱动。如果不设置则使用默认值")]
        [SerializeField] private Boxing.AI.Config.AIBehaviorConfigSO m_BehaviorConfig;
        
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;
        
        /// <summary>
        /// CharacterBase 实例（纯逻辑容器）
        /// </summary>
        private CharacterBase m_Character;
        
        /// <summary>
        /// 当前移动速度倍率（用于状态影响，如防御状态）
        /// </summary>
        private float m_CurrentMovementSpeedMultiplier = 1.0f;
        
        /// <summary>
        /// AI 自驱动策略实例（用于教练模式）
        /// </summary>
        private UtilityAIStrategy m_SelfDrivingAI;
        
        /// <summary>
        /// 是否已初始化 AI 策略
        /// </summary>
        private bool m_StrategyInitialized = false;
        
        #endregion
        
        #region Public Properties
        
        /// <summary>
        /// 获取 CharacterBase 实例
        /// </summary>
        public CharacterBase Character => m_Character;

        /// <summary>
        /// 获取 HybridAnimationPhysicsController 实例
        /// </summary>
        public HybridAnimationPhysicsController HybridController => m_HybridController;
        
        /// <summary>
        /// 获取或设置 AI 自驱动开关
        /// </summary>
        public bool EnableAutoPilot
        {
            get => m_EnableAutoPilot;
            set => m_EnableAutoPilot = value;
        }
        
        #endregion
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            // 重要：在 Initialize() 之前订阅事件，确保事件订阅在状态机初始化之前完成
            // 这样可以避免 AttackState.Enter() 发布事件时，事件订阅尚未完成的问题
            EventBus.Subscribe<ActionExecuteEvent>(OnActionExecuteEvent);
            EventBus.Subscribe<ActionStopEvent>(OnActionStopEvent);
            EventBus.Subscribe<StunStateEnterEvent>(OnStunStateEnterEvent);
            EventBus.Subscribe<StunStateExitEvent>(OnStunStateExitEvent);
            EventBus.Subscribe<KOStateEnterEvent>(OnKOStateEnterEvent);
            EventBus.Subscribe<BlockStateEnterEvent>(OnBlockStateEnterEvent);
            EventBus.Subscribe<BlockStateExitEvent>(OnBlockStateExitEvent);
            
            Initialize();
        }

        private void OnEnable()
        {
            // 确保在对象重新启用时也能正常工作
            // EventBus 会处理重复订阅（如果已经订阅过，不会重复添加）
            EventBus.Subscribe<ActionExecuteEvent>(OnActionExecuteEvent);
            EventBus.Subscribe<ActionStopEvent>(OnActionStopEvent);
            EventBus.Subscribe<StunStateEnterEvent>(OnStunStateEnterEvent);
            EventBus.Subscribe<StunStateExitEvent>(OnStunStateExitEvent);
            EventBus.Subscribe<KOStateEnterEvent>(OnKOStateEnterEvent);
            EventBus.Subscribe<BlockStateEnterEvent>(OnBlockStateEnterEvent);
            EventBus.Subscribe<BlockStateExitEvent>(OnBlockStateExitEvent);
        }

        private void OnDisable()
        {
            // 取消订阅所有事件，防止内存泄漏
            EventBus.Unsubscribe<ActionExecuteEvent>(OnActionExecuteEvent);
            EventBus.Unsubscribe<ActionStopEvent>(OnActionStopEvent);
            EventBus.Unsubscribe<StunStateEnterEvent>(OnStunStateEnterEvent);
            EventBus.Unsubscribe<StunStateExitEvent>(OnStunStateExitEvent);
            EventBus.Unsubscribe<KOStateEnterEvent>(OnKOStateEnterEvent);
            EventBus.Unsubscribe<BlockStateEnterEvent>(OnBlockStateEnterEvent);
            EventBus.Unsubscribe<BlockStateExitEvent>(OnBlockStateExitEvent);
            
            // 取消订阅语音输入事件
            if (m_VoiceInputSystem != null)
            {
                m_VoiceInputSystem.OnCommandReady -= OnCommandReceived;
            }
        }
        
        private void Start()
        {
            // 【构建修复】延迟查找 VoiceInputSystemManager，确保所有组件都已初始化
            // 在 Start 中再次尝试连接，因为 Awake 时可能组件还未初始化
            if (m_VoiceInputSystem == null)
            {
                m_VoiceInputSystem = FindObjectOfType<VoiceInputSystemManager>();
                
                if (m_VoiceInputSystem != null && m_Character != null)
                {
                    InitializeVoiceInput();
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log("[PlayerCharacterController] ✅ 在 Start 中成功连接语音输入系统");
                    }
                }
            }
            
            // 在 Start 中再次尝试初始化 AI 策略（确保所有对象都已创建）
            if (!m_StrategyInitialized && m_SelfDrivingAI != null)
            {
                InitializeAIStrategy();
            }
        }
        
        private void Update()
        {
            // 更新角色逻辑
            if (m_Character != null)
            {
                m_Character.Update(Time.deltaTime);
            }
            
            // === 通道 A: AI 自驱动 (Priority 0) ===
            // AI 命令优先级低，只在空闲时执行，玩家手动命令可以打断
            if (m_EnableAutoPilot && m_SelfDrivingAI != null && m_StrategyInitialized)
            {
                var aiCmd = m_SelfDrivingAI.Decide(Time.deltaTime);
                if (aiCmd != null)
                {
                    // AI 命令优先级设为 0（低优先级），玩家手动命令优先级为 10（高优先级）
                    // 这样玩家按键时可以立即打断 AI 的动作
                    // 注意：如果 Command 类没有 Priority 属性，需要在创建时设置
                    m_Character.CommandProcessor?.Enqueue(aiCmd);
                }
            }
            
            // === 通道 B: 玩家手动命令 (Priority 10) ===
            // 保持原有的键盘/语音输入逻辑
            // 只要这里生成的 Command Priority 是 10，就会自动打断 AI 的动作
            HandleManualInput();
            
            // === 通道 C: 模拟教练策略输入 (测试用) ===
            // 按 K 键模拟喊话 "多出左拳！"
            if (Input.GetKeyDown(KeyCode.K))
            {
                // 注意：字符串要和你的 ActionConfigSO 名字一致（去掉 "Config" 后缀）
                // 例如：如果 ActionConfigSO 名字是 "LeftHookConfig"，这里应该传入 "LeftHook"
                ModifyStrategy("LeftHook", 100f);
                
                if (m_EnableDebugLog)
                {
                    Debug.Log("[PlayerCharacterController] 🎯 测试：教练指令 - 左勾拳权重增加 100!");
                }
            }
        }
        
        /// <summary>
        /// 处理玩家手动输入（键盘/手柄等）
        /// 注意：这里只是占位符，实际输入处理应该在专门的输入系统中
        /// </summary>
        private void HandleManualInput()
        {
            // TODO: 实现键盘输入处理
            // 例如：
            // if (Input.GetKeyDown(KeyCode.Z))
            // {
            //     // 创建左勾拳命令，优先级设为 10（高优先级）
            //     var cmd = new LeftHookCommand(leftHookConfig);
            //     cmd.Priority = 10; // 高优先级，可以打断 AI 命令
            //     m_Character.CommandProcessor?.Enqueue(cmd);
            // }
        }
        
        private void OnDestroy()
        {
            // 【修复】确保在对象销毁时取消所有事件订阅
            // 注意：OnDisable() 在某些情况下可能不会被调用（如对象直接被销毁）
            // 因此需要在 OnDestroy() 中也取消订阅，作为双重保险
            EventBus.Unsubscribe<ActionExecuteEvent>(OnActionExecuteEvent);
            EventBus.Unsubscribe<StunStateEnterEvent>(OnStunStateEnterEvent);
            EventBus.Unsubscribe<StunStateExitEvent>(OnStunStateExitEvent);
            EventBus.Unsubscribe<KOStateEnterEvent>(OnKOStateEnterEvent);
            EventBus.Unsubscribe<BlockStateEnterEvent>(OnBlockStateEnterEvent);
            EventBus.Unsubscribe<BlockStateExitEvent>(OnBlockStateExitEvent);
            
            // 清理资源：取消订阅语音输入事件
            if (m_VoiceInputSystem != null)
            {
                m_VoiceInputSystem.OnCommandReady -= OnCommandReceived;
            }
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] 🧹 已清理事件订阅 - {gameObject.name}");
            }
        }
        
        #endregion
        
        #region Private Methods
        
        /// <summary>
        /// 初始化角色和输入系统
        /// </summary>
        private void Initialize()
        {
            // 1. 创建 CharacterBase 实例
            string characterName = gameObject.name;
            m_Character = new CharacterBase(characterName, m_StatsConfig, m_EnableDebugLog);
            
            // 1.5. 设置 CharacterBase 的 Transform 和 Sensor 引用
            m_Character.SetTransform(transform);
            
            SpatialSensor sensor = GetComponent<SpatialSensor>();
            if (sensor == null)
            {
                // 如果未找到，尝试添加组件（可选）
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[PlayerCharacterController] ⚠️ 未找到 SpatialSensor 组件！" +
                                   $"移动命令的环境检测功能将不可用。建议在角色 GameObject 上添加 SpatialSensor 组件。");
                }
            }
            else
            {
                m_Character.SetSensor(sensor);
            }
            
            // 2. 自动查找 HybridController（如果未分配）
            if (m_HybridController == null)
            {
                m_HybridController = GetComponent<HybridAnimationPhysicsController>();
                if (m_HybridController == null)
                {
                    Debug.LogWarning($"[PlayerCharacterController] ⚠️ 未找到 HybridAnimationPhysicsController 组件！" +
                                   $"请在角色 GameObject 上添加此组件。");
                }
            }
            
            // 3. 初始化语音输入系统（自动查找或使用 Inspector 配置）
            // 【构建修复】构建后 Inspector 引用可能丢失，需要自动查找
            if (m_VoiceInputSystem == null)
            {
                m_VoiceInputSystem = FindObjectOfType<VoiceInputSystemManager>();
            }
            
            if (m_VoiceInputSystem != null)
            {
                InitializeVoiceInput();
            }
            else if (m_EnableDebugLog)
            {
                Debug.LogWarning("[PlayerCharacterController] ⚠️ 未找到 VoiceInputSystemManager，将在 Start 中重试");
            }
            
            // 4. 初始化 AI 自驱动策略（教练模式）
            InitializeAIStrategy();
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] ✅ 初始化完成 - {characterName}, " +
                         $"HybridController: {m_HybridController != null}, " +
                         $"VoiceInputSystem: {m_VoiceInputSystem != null}, " +
                         $"AutoPilot: {m_EnableAutoPilot}, AIStrategy: {m_SelfDrivingAI != null}");
            }
        }
        
        /// <summary>
        /// 初始化 AI 自驱动策略
        /// </summary>
        private void InitializeAIStrategy()
        {
            if (m_Character == null)
            {
                return;
            }
            
            // 如果可用动作列表不为空，创建 UtilityAIStrategy
            if (m_AvailableActions != null && m_AvailableActions.Count > 0)
            {
                // 创建 UtilityAIStrategy 实例（玩家AI，从行为配置读取参数）
                m_SelfDrivingAI = new UtilityAIStrategy(
                    m_AvailableActions, 
                    commandRegistry: null, 
                    enableDebugLog: m_EnableDebugLog,
                    isPlayerAI: true, // 玩家AI
                    aggressiveness: 0.4f, // 默认值（玩家AI更保守），如果 behaviorConfig 不为 null 则会被覆盖
                    defensiveness: 0.5f, // 默认值（玩家AI更倾向于防御）
                    mobility: 0.5f, // 默认值（玩家AI更倾向于移动）
                    comboTendency: 0.2f, // 默认值（玩家AI连击倾向较低）
                    behaviorConfig: m_BehaviorConfig  // 传入行为配置（可选）
                );
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[PlayerCharacterController] ✅ 创建 UtilityAIStrategy - 可用动作数: {m_AvailableActions.Count}");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[PlayerCharacterController] ⚠️ 未设置可用动作列表，AI 自驱动功能将不可用。请在 Inspector 中配置 Available Actions。");
                }
                return;
            }
            
            // 如果对手未设置，尝试从场景中查找
            if (m_Opponent == null)
            {
                FindOpponent();
            }
            
            // 初始化策略（传入自身和对手）
            if (m_Opponent != null && m_SelfDrivingAI != null)
            {
                m_SelfDrivingAI.Initialize(m_Character, m_Opponent);
                m_StrategyInitialized = true;
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[PlayerCharacterController] ✅ AI 策略已初始化 - {m_SelfDrivingAI.GetType().Name}");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[PlayerCharacterController] ⚠️ 对手角色未设置，AI 策略无法初始化。将在 Start 中重试。");
                }
            }
        }
        
        /// <summary>
        /// 查找对手角色
        /// </summary>
        private void FindOpponent()
        {
            // 尝试查找场景中的 AICharacterController
            AICharacterController aiController = FindFirstObjectByType<AICharacterController>();
            if (aiController != null && aiController.Character != null)
            {
                m_Opponent = aiController.Character;
                
                if (m_EnableDebugLog)
                {
                    Debug.Log("[PlayerCharacterController] ✅ 自动找到对手角色");
                }
            }
        }
        
        /// <summary>
        /// 初始化语音输入系统
        /// </summary>
        private void InitializeVoiceInput()
        {
            if (m_VoiceInputSystem == null || m_Character == null)
            {
                return;
            }
            
            // 订阅语音输入系统的命令事件
            // 当语音识别完成并转换为命令后，将命令传递给 CharacterBase.CommandProcessor
            m_VoiceInputSystem.OnCommandReady += OnCommandReceived;
            
            if (m_EnableDebugLog)
            {
                Debug.Log("[PlayerCharacterController] ✅ 语音输入系统已连接，已订阅 OnCommandReady 事件");
            }
        }
        
        /// <summary>
        /// 接收命令（由语音输入系统调用）
        /// </summary>
        /// <param name="command">接收到的命令</param>
        private void OnCommandReceived(Boxing.Commands.ICommand command)
        {
            if (m_Character == null || command == null)
            {
                return;
            }
            
            // 将命令传递给 CharacterBase
            m_Character.CommandProcessor?.Enqueue(command);
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] 🎙️ 语音输入：{command.Id}");
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 手动发送命令（供外部系统调用）
        /// </summary>
        /// <param name="command">要发送的命令</param>
        public void SendCommand(Boxing.Commands.ICommand command)
        {
            if (m_Character == null || command == null)
            {
                return;
            }
            
            m_Character.CommandProcessor?.Enqueue(command);
        }

        /// <summary>
        /// 执行动作（供外部系统调用）
        /// </summary>
        /// <param name="actionConfig">动作配置</param>
        public void ExecuteAction(ActionConfigSO actionConfig)
        {
            if (m_HybridController == null)
            {
                Debug.LogWarning("[PlayerCharacterController] ⚠️ HybridController 未初始化，无法执行动作");
                return;
            }

            if (actionConfig == null)
            {
                Debug.LogWarning("[PlayerCharacterController] ⚠️ ActionConfigSO 为空，无法执行动作");
                return;
            }

            m_HybridController.ExecuteAction(actionConfig);
        }
        
        /// <summary>
        /// 修改 AI 策略（教练模式）
        /// 当玩家喊话"多用左拳"时，调用此方法增加左勾拳的权重
        /// </summary>
        /// <param name="actionName">动作名称（需与 ActionConfigSO.name 匹配，去掉 "Config" 后缀）</param>
        /// <param name="biasScore">额外加分（权重增加量）</param>
        public void ModifyStrategy(string actionName, float biasScore)
        {
            if (m_SelfDrivingAI != null)
            {
                m_SelfDrivingAI.SetPlayerBias(actionName, biasScore);
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[PlayerCharacterController] 🎯 教练指令: {actionName} 权重增加 {biasScore}!");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[PlayerCharacterController] ⚠️ AI 策略未初始化，无法修改策略");
                }
            }
        }
        
        /// <summary>
        /// 清除 AI 策略偏好（教练模式）
        /// </summary>
        /// <param name="actionName">动作名称</param>
        public void ClearStrategyBias(string actionName)
        {
            if (m_SelfDrivingAI != null)
            {
                m_SelfDrivingAI.ClearPlayerBias(actionName);
            }
        }
        
        /// <summary>
        /// 清除所有 AI 策略偏好（教练模式）
        /// </summary>
        public void ClearAllStrategyBiases()
        {
            if (m_SelfDrivingAI != null)
            {
                m_SelfDrivingAI.ClearAllPlayerBiases();
            }
        }
        
        #endregion

        #region Event Handlers

        /// <summary>
        /// 动作执行事件处理器
        /// 当 AttackState 发布 ActionExecuteEvent 时，调用 HybridController.ExecuteAction()
        /// </summary>
        /// <param name="eventData">事件数据</param>
        private void OnActionExecuteEvent(ActionExecuteEvent eventData)
        {
            // 只处理属于当前角色的事件
            if (eventData == null || eventData.Character != m_Character)
            {
                return;
            }

            if (m_HybridController == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[PlayerCharacterController] ⚠️ HybridController 未初始化，无法执行动作事件");
                }
                return;
            }

            // 调用 HybridController 执行动作
            m_HybridController.ExecuteAction(eventData.ActionConfig);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] 🎬 收到动作执行事件 - {eventData.ActionConfig?.name}");
            }
        }
        
        /// <summary>
        /// 动作停止事件处理器
        /// 当 AttackState 发布 ActionStopEvent 时，调用 HybridController.StopAction()
        /// </summary>
        /// <param name="eventData">事件数据</param>
        private void OnActionStopEvent(ActionStopEvent eventData)
        {
            // 只处理属于当前角色的事件
            if (eventData == null || eventData.Character != m_Character)
            {
                return;
            }

            if (m_HybridController == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[PlayerCharacterController] ⚠️ HybridController 未初始化，无法停止动作事件");
                }
                return;
            }

            // 调用 HybridController 停止动作
            m_HybridController.StopAction(eventData.TargetAnimationName);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] 🛑 收到动作停止事件 - 目标动画: {eventData.TargetAnimationName ?? "默认待机"}");
            }
        }

        /// <summary>
        /// 硬直状态进入事件处理器
        /// 执行：StopAction → SwitchFallState → AddChainImpact
        /// </summary>
        /// <param name="eventData">事件数据</param>
        private void OnStunStateEnterEvent(StunStateEnterEvent eventData)
        {
            // 只处理属于当前角色的事件
            if (eventData == null || eventData.Character != m_Character)
            {
                return;
            }

            if (m_HybridController == null || m_HybridController.Ragdoll == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[PlayerCharacterController] ⚠️ HybridController 或 Ragdoll 未初始化，无法执行硬直状态操作");
                }
                return;
            }

            var ragdoll = m_HybridController.Ragdoll;
            var handler = ragdoll.Handler;
            var hitResult = eventData.HitResult;

            // 1. 停止当前动作
            m_HybridController.StopAction();

            // 2. 切换到 Falling 模式
            handler.User_SwitchFallState(RagdollHandler.EAnimatingMode.Falling);

            // 3. 根据受击部位施加冲量
            if (hitResult != null)
            {
                // 根据受击方向判断受击部位
                ERagdollChainType chainType = DetermineHitChain(hitResult.HitDirection);
                Vector3 impulse = hitResult.HitDirection.normalized * hitResult.Impulse;

                // 对指定部位施加冲量
                handler.User_AddChainImpact(chainType, impulse, 0f, ForceMode.Impulse);

                if (m_EnableDebugLog)
                {
                    Debug.Log($"[PlayerCharacterController] ⚡ 硬直状态：已切换到 Falling 模式，对 {chainType} 施加冲量");
                }
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] ⚡ 收到硬直状态进入事件 - {m_Character.Name}");
            }
        }

        /// <summary>
        /// 硬直状态退出事件处理器
        /// 执行：ResetOverrideBlends 和 TransitionToStandingMode
        /// </summary>
        /// <param name="eventData">事件数据</param>
        private void OnStunStateExitEvent(StunStateExitEvent eventData)
        {
            // 只处理属于当前角色的事件
            if (eventData == null || eventData.Character != m_Character)
            {
                return;
            }

            if (m_HybridController == null || m_HybridController.Ragdoll == null)
            {
                return;
            }

            var handler = m_HybridController.Ragdoll.Handler;

            // 1. 重置覆盖混合值
            handler.User_ResetOverrideBlends();

            // 2. 平滑过渡回站立模式（在 Update 中计时器结束后调用）
            // 注意：这里不调用 TransitionToStandingMode，因为应该在 Update 中计时器结束后调用
            // 但为了确保在 Exit 时也能恢复，我们在这里也调用一次
            if (handler.AnimatingMode != RagdollHandler.EAnimatingMode.Standing)
            {
                handler.User_TransitionToStandingMode(transitionDuration: 0.8f, delay: 0f);
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] 🔄 收到硬直状态退出事件 - {m_Character.Name}，已重置覆盖混合值");
            }
        }

        /// <summary>
        /// KO 状态进入事件处理器
        /// 执行：SwitchFallState(Sleep) - 插件会自行处理其他相关数据
        /// </summary>
        /// <param name="eventData">事件数据</param>
        private void OnKOStateEnterEvent(KOStateEnterEvent eventData)
        {
            // 只处理属于当前角色的事件
            if (eventData == null || eventData.Character != m_Character)
            {
                return;
            }

            if (m_HybridController == null || m_HybridController.Ragdoll == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[PlayerCharacterController] ⚠️ HybridController 或 Ragdoll 未初始化，无法执行 KO 状态操作");
                }
                return;
            }

            var handler = m_HybridController.Ragdoll.Handler;

            // 切换到 Sleep 模式（插件会自行处理其他相关数据）
            handler.User_SwitchFallState(RagdollHandler.EAnimatingMode.Sleep);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] 💀 收到 KO 状态进入事件 - {m_Character.Name}，已切换到 Sleep 模式");
            }
        }

        /// <summary>
        /// 防御状态进入事件处理器
        /// 执行：应用移动速度限制
        /// </summary>
        /// <param name="eventData">事件数据</param>
        private void OnBlockStateEnterEvent(BlockStateEnterEvent eventData)
        {
            // 只处理属于当前角色的事件
            if (eventData == null || eventData.Character != m_Character)
            {
                return;
            }

            // 应用移动速度倍率
            m_CurrentMovementSpeedMultiplier = eventData.MovementSpeedMultiplier;

            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] 🛡️ 收到防御状态进入事件 - {m_Character.Name}, 移动速度倍率: {m_CurrentMovementSpeedMultiplier * 100:F0}%, 伤害减免: {eventData.DamageReduction * 100:F0}%");
            }

            // TODO: 如果需要直接控制移动系统，可以在这里添加代码
            // 例如：如果有 Rigidbody 或 CharacterController，可以在这里修改速度
        }

        /// <summary>
        /// 防御状态退出事件处理器
        /// 执行：恢复移动速度
        /// </summary>
        /// <param name="eventData">事件数据</param>
        private void OnBlockStateExitEvent(BlockStateExitEvent eventData)
        {
            // 只处理属于当前角色的事件
            if (eventData == null || eventData.Character != m_Character)
            {
                return;
            }

            // 恢复移动速度倍率
            m_CurrentMovementSpeedMultiplier = 1.0f;

            if (m_EnableDebugLog)
            {
                Debug.Log($"[PlayerCharacterController] 🔄 收到防御状态退出事件 - {m_Character.Name}，已恢复移动速度");
            }

            // TODO: 如果需要直接控制移动系统，可以在这里添加代码
            // 例如：如果有 Rigidbody 或 CharacterController，可以在这里恢复速度
        }

        /// <summary>
        /// 根据受击方向判断受击部位
        /// </summary>
        /// <param name="hitDirection">受击方向</param>
        /// <returns>受击部位链类型</returns>
        private ERagdollChainType DetermineHitChain(Vector3 hitDirection)
        {
            // 简化实现：根据受击方向的 X 分量判断左右
            // 可以根据需要扩展更复杂的判断逻辑
            if (hitDirection.x > 0.3f)
            {
                return ERagdollChainType.RightArm;
            }
            else if (hitDirection.x < -0.3f)
            {
                return ERagdollChainType.LeftArm;
            }
            else if (hitDirection.y > 0.5f)
            {
                // 上方受击，可能是头部
                return ERagdollChainType.Core;
            }
            else
            {
                // 默认躯干
                return ERagdollChainType.Core;
            }
        }

        #endregion

        #region Debug Visualization

        // 可视化已移至 GizmosVisualizationManager 统一管理
        // 此方法保留为空，避免与统一管理器冲突

        #endregion
    }
}
