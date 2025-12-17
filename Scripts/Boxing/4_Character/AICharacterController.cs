using UnityEngine;
using System.Collections.Generic;
using Boxing.Character;
using Boxing.Combat;
using Boxing.AI;
using Boxing.Data;
using Boxing.Events;
using Boxing.Physics;
using Boxing.Sensors;
using Boxing.States;
using FIMSpace.FProceduralAnimation;

namespace Boxing.Character
{
    /// <summary>
    /// AI 角色控制器
    /// 
    /// 职责：负责实例化 CharacterBase、持有并驱动 IAIStrategy、并每帧调用 Character.Update()。
    /// 
    /// AICharacterController 是 AI 角色的 MonoBehaviour 包装器，它：
    /// - 在 Awake() 中实例化 CharacterBase
    /// - 在 Update() 中调用 CharacterBase.Update() 和 IAIStrategy.Decide()
    /// - 持有并驱动 AI 策略（IAIStrategy），将决策结果转换为命令并传递给 CharacterBase.CommandProcessor
    /// - 订阅状态事件（StunStateEnterEvent、KOStateEnterEvent 等），调用 Ragdoll 插件 API
    /// - 作为 Unity 生命周期和纯逻辑层之间的桥梁
    /// </summary>
    public class AICharacterController : MonoBehaviour
    {
        #region Private Fields
        
        [Header("角色配置")]
        [Tooltip("角色属性配置（ScriptableObject）")]
        [SerializeField] private CharacterStatsConfigSO m_StatsConfig;
        
        [Header("AI 配置")]
        [Tooltip("可用动作列表（用于创建 UtilityAIStrategy）。拖入 Move_Fwd, LeftHook 等 ActionConfigSO")]
        [SerializeField] private List<ActionConfigSO> m_AvailableActions = new List<ActionConfigSO>();
        
        [Tooltip("对手角色（用于 AI 决策）")]
        [SerializeField] private CharacterBase m_Opponent;
        
        // [Tooltip("AI 决策间隔（秒，用于控制 AI 决策频率）。注意：UtilityAIStrategy 内部也有决策间隔控制")]
        // [SerializeField] private float m_DecisionInterval = 0.5f;
        
        [Header("AI 行为配置")]
        [Tooltip("AI 行为配置（包含距离参数和性格参数）。如果不设置则使用默认值")]
        [SerializeField] private Boxing.AI.Config.AIBehaviorConfigSO m_BehaviorConfig;
        
        /// <summary>
        /// AI 策略实例（运行时自动创建，不序列化）
        /// 注意：接口类型无法在 Inspector 中序列化，因此改为运行时创建
        /// </summary>
        private IAIStrategy m_AIStrategy;
        
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;
        
        /// <summary>
        /// CharacterBase 实例（纯逻辑容器）
        /// </summary>
        private CharacterBase m_Character;
        
        /// <summary>
        /// HybridAnimationPhysicsController 实例（用于调用 Ragdoll 插件 API）
        /// </summary>
        private HybridAnimationPhysicsController m_HybridController;
        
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
        /// 获取或设置 AI 策略
        /// </summary>
        public IAIStrategy AIStrategy
        {
            get => m_AIStrategy;
            set
            {
                m_AIStrategy = value;
                InitializeStrategy();
            }
        }
        
        /// <summary>
        /// 获取或设置对手角色
        /// </summary>
        public CharacterBase Opponent
        {
            get => m_Opponent;
            set
            {
                m_Opponent = value;
                InitializeStrategy();
            }
        }
        
        /// <summary>
        /// 获取 HybridAnimationPhysicsController 实例
        /// </summary>
        public HybridAnimationPhysicsController HybridController => m_HybridController;
        
        #endregion
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            // 重要：在 Initialize() 之前订阅事件，确保事件订阅在状态机初始化之前完成
            EventBus.Subscribe<ActionExecuteEvent>(OnActionExecuteEvent);
            EventBus.Subscribe<ActionStopEvent>(OnActionStopEvent);
            EventBus.Subscribe<StunStateEnterEvent>(OnStunStateEnterEvent);
            EventBus.Subscribe<StunStateExitEvent>(OnStunStateExitEvent);
            EventBus.Subscribe<KOStateEnterEvent>(OnKOStateEnterEvent);
            
            Initialize();
        }
        
        private void OnEnable()
        {
            // 确保在对象重新启用时也能正常工作
            EventBus.Subscribe<ActionExecuteEvent>(OnActionExecuteEvent);
            EventBus.Subscribe<ActionStopEvent>(OnActionStopEvent);
            EventBus.Subscribe<StunStateEnterEvent>(OnStunStateEnterEvent);
            EventBus.Subscribe<StunStateExitEvent>(OnStunStateExitEvent);
            EventBus.Subscribe<KOStateEnterEvent>(OnKOStateEnterEvent);
        }
        
        private void OnDisable()
        {
            EventBus.Unsubscribe<ActionExecuteEvent>(OnActionExecuteEvent);
            EventBus.Unsubscribe<ActionStopEvent>(OnActionStopEvent);
            EventBus.Unsubscribe<StunStateEnterEvent>(OnStunStateEnterEvent);
            EventBus.Unsubscribe<StunStateExitEvent>(OnStunStateExitEvent);
            EventBus.Unsubscribe<KOStateEnterEvent>(OnKOStateEnterEvent);
        }
        
        private void Start()
        {
            // 在 Start 中初始化策略，确保所有对象都已创建
            InitializeStrategy();
        }
        
        private void Update()
        {
            // 更新角色逻辑
            if (m_Character != null)
            {
                m_Character.Update(Time.deltaTime);
            }
            
            // 更新 AI 决策
            UpdateAIDecision(Time.deltaTime);
        }
        
        #endregion
        
        #region Private Methods
        
        /// <summary>
        /// 初始化角色
        /// </summary>
        private void Initialize()
        {
            // 创建 CharacterBase 实例
            string characterName = gameObject.name;
            m_Character = new CharacterBase(characterName, m_StatsConfig, m_EnableDebugLog);
            
            // 设置 CharacterBase 的 Transform 和 Sensor 引用
            m_Character.SetTransform(transform);
            
            SpatialSensor sensor = GetComponent<SpatialSensor>();
            if (sensor == null)
            {
                // 如果未找到，尝试添加组件（可选）
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[AICharacterController] ⚠️ 未找到 SpatialSensor 组件！" +
                                   $"移动命令的环境检测功能将不可用。建议在角色 GameObject 上添加 SpatialSensor 组件。");
                }
            }
            else
            {
                m_Character.SetSensor(sensor);
            }
            
            // 获取 HybridAnimationPhysicsController 引用
            m_HybridController = GetComponent<HybridAnimationPhysicsController>();
            if (m_HybridController == null)
            {
                Debug.LogWarning($"[AICharacterController] ⚠️ 未找到 HybridAnimationPhysicsController 组件！" +
                               $"AI 角色将无法执行物理动作和受击反馈。组件: {gameObject.name}");
            }
            
            // 自动创建 UtilityAIStrategy（如果可用动作列表不为空）
            if (m_AvailableActions != null && m_AvailableActions.Count > 0)
            {
                // 创建 UtilityAIStrategy 实例（从行为配置读取参数）
                m_AIStrategy = new UtilityAIStrategy(
                    m_AvailableActions, 
                    commandRegistry: null, 
                    enableDebugLog: m_EnableDebugLog,
                    isPlayerAI: false, // 敌人AI
                    aggressiveness: 0.7f, // 默认值，如果 behaviorConfig 不为 null 则会被覆盖
                    defensiveness: 0.3f,
                    mobility: 0.4f,
                    comboTendency: 0.4f,
                    behaviorConfig: m_BehaviorConfig  // 传入行为配置（可选）
                );
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[AICharacterController] ✅ 自动创建 UtilityAIStrategy - 可用动作数: {m_AvailableActions.Count}, " +
                             $"行为配置: {(m_BehaviorConfig != null ? "已设置" : "未设置（使用默认值）")}");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AICharacterController] ⚠️ 未设置可用动作列表，AI 将无法决策！请在 Inspector 中配置 Available Actions。");
                }
            }
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[AICharacterController] ✅ 初始化完成 - {characterName}");
            }
        }
        
        /// <summary>
        /// 初始化 AI 策略
        /// </summary>
        private void InitializeStrategy()
        {
            if (m_Character == null)
            {
                return;
            }
            
            // 如果 AI 策略未创建，尝试创建它
            if (m_AIStrategy == null && m_AvailableActions != null && m_AvailableActions.Count > 0)
            {
                // 使用命名参数，保持向后兼容
                // 创建 UtilityAIStrategy 实例（敌人AI，传入性格参数和距离配置）
                
                // 添加调试日志，检查行为配置
                if (m_EnableDebugLog)
                {
                    if (m_BehaviorConfig != null)
                    {
                        Debug.Log($"[AICharacterController] ✅ 行为配置已设置 - 攻击范围: {m_BehaviorConfig.minAttackRange:F2}m-{m_BehaviorConfig.maxAttackRange:F2}m, 目标: {m_BehaviorConfig.targetAttackRange:F2}m, " +
                                 $"性格参数 - 攻击: {m_BehaviorConfig.aggressiveness:F2}, 防御: {m_BehaviorConfig.defensiveness:F2}, 移动: {m_BehaviorConfig.mobility:F2}, 连击: {m_BehaviorConfig.comboTendency:F2}");
                    }
                    else
                    {
                        Debug.LogWarning("[AICharacterController] ⚠️ 行为配置为null！请在Inspector中配置AIBehaviorConfig（可选，将使用默认值）");
                    }
                }
                
                m_AIStrategy = new UtilityAIStrategy(
                    m_AvailableActions, 
                    commandRegistry: null, 
                    enableDebugLog: m_EnableDebugLog,
                    isPlayerAI: false, // 敌人AI
                    aggressiveness: 0.7f, // 默认值，如果 behaviorConfig 不为 null 则会被覆盖
                    defensiveness: 0.3f,
                    mobility: 0.4f,
                    comboTendency: 0.4f,
                    behaviorConfig: m_BehaviorConfig  // 传入行为配置（可选）
                );
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[AICharacterController] ✅ 在 InitializeStrategy 中创建 UtilityAIStrategy - 可用动作数: {m_AvailableActions.Count}");
                }
            }
            
            if (m_AIStrategy == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AICharacterController] ⚠️ AI 策略未创建，无法初始化。请确保 Available Actions 列表不为空。");
                }
                return;
            }
            
            // 如果对手未设置，尝试从场景中查找
            if (m_Opponent == null)
            {
                FindOpponent();
            }
            
            // 初始化策略（传入自身和对手）
            if (m_Opponent != null)
            {
                m_AIStrategy.Initialize(m_Character, m_Opponent);
                m_StrategyInitialized = true;
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[AICharacterController] ✅ AI 策略已初始化 - {m_AIStrategy.GetType().Name}");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AICharacterController] ⚠️ 对手角色未设置，AI 策略无法初始化");
                }
            }
        }
        
        /// <summary>
        /// 查找对手角色
        /// </summary>
        private void FindOpponent()
        {
            // 尝试查找场景中的 PlayerCharacterController
            PlayerCharacterController playerController = FindFirstObjectByType<PlayerCharacterController>();
            if (playerController != null && playerController.Character != null)
            {
                m_Opponent = playerController.Character;
                
                if (m_EnableDebugLog)
                {
                    Debug.Log("[AICharacterController] ✅ 自动找到对手角色");
                }
            }
        }
        
        /// <summary>
        /// 更新 AI 决策
        /// </summary>
        /// <param name="deltaTime">时间增量</param>
        private void UpdateAIDecision(float deltaTime)
        {
            if (m_Character == null || m_AIStrategy == null || !m_StrategyInitialized)
            {
                return;
            }
            
            // 直接调用 Decide()，UtilityAIStrategy 内部已经处理了决策间隔
            // 注意：UtilityAIStrategy 内部有 0.8-1.2 秒的随机决策间隔，这里不再需要外部计时器
                Boxing.Commands.ICommand command = m_AIStrategy.Decide(deltaTime);
                
                // 如果 AI 决策返回了命令，将其传递给 CharacterBase
                if (command != null)
                {
                    m_Character.CommandProcessor?.Enqueue(command);
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log($"[AICharacterController] 🤖 AI 决策：{command.Id}");
                }
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 设置 AI 策略（运行时切换）
        /// </summary>
        /// <param name="newStrategy">新的 AI 策略</param>
        public void SetStrategy(IAIStrategy newStrategy)
        {
            m_AIStrategy = newStrategy;
            InitializeStrategy();
        }
        
        /// <summary>
        /// 设置对手角色（运行时设置）
        /// </summary>
        /// <param name="opponent">对手角色</param>
        public void SetOpponent(CharacterBase opponent)
        {
            m_Opponent = opponent;
            InitializeStrategy();
        }
        
        #endregion
        
        #region Event Handlers
        
        /// <summary>
        /// 动作执行事件处理器
        /// 接收 AttackState 发布的动作执行事件，调用 HybridController.ExecuteAction()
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
                    Debug.LogWarning("[AICharacterController] ⚠️ HybridController 未初始化，无法执行动作");
                }
                return;
            }

            m_HybridController.ExecuteAction(eventData.ActionConfig);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[AICharacterController] 🎬 收到动作执行事件 - {eventData.ActionConfig?.name}");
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
                    Debug.LogWarning("[AICharacterController] ⚠️ HybridController 未初始化，无法停止动作事件");
                }
                return;
            }

            // 调用 HybridController 停止动作
            m_HybridController.StopAction(eventData.TargetAnimationName);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[AICharacterController] 🛑 收到动作停止事件 - 目标动画: {eventData.TargetAnimationName ?? "默认待机"}");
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
                    Debug.LogWarning("[AICharacterController] ⚠️ HybridController 或 Ragdoll 未初始化，无法执行硬直状态操作");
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
                    Debug.Log($"[AICharacterController] ⚡ 硬直状态：已切换到 Falling 模式，对 {chainType} 施加冲量");
                }
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[AICharacterController] ⚡ 收到硬直状态进入事件 - {m_Character.Name}");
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

            // 2. 平滑过渡回站立模式
            if (handler.AnimatingMode != RagdollHandler.EAnimatingMode.Standing)
            {
                handler.User_TransitionToStandingMode(transitionDuration: 0.8f, delay: 0f);
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[AICharacterController] 🔄 收到硬直状态退出事件 - {m_Character.Name}，已重置覆盖混合值");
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
                    Debug.LogWarning("[AICharacterController] ⚠️ HybridController 或 Ragdoll 未初始化，无法执行 KO 状态操作");
                }
                return;
            }

            var handler = m_HybridController.Ragdoll.Handler;

            // 切换到 Sleep 模式（插件会自行处理其他相关数据）
            handler.User_SwitchFallState(RagdollHandler.EAnimatingMode.Sleep);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[AICharacterController] 💀 收到 KO 状态进入事件 - {m_Character.Name}，已切换到 Sleep 模式");
            }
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

