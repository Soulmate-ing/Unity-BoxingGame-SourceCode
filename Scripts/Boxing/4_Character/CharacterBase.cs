using UnityEngine;
using Boxing.Commands;
using Boxing.States;
using Boxing.Combat;
using Boxing.Sensors;
using System.Reflection;

namespace Boxing.Character
{
    /// <summary>
    /// 角色基础类（纯逻辑容器）
    /// 
    /// 职责：角色的核心控制器，集成所有战斗系统。
    /// 
    /// CharacterBase 是角色的"大脑"，它是一个纯逻辑容器，不继承 MonoBehaviour。
    /// 它由 MonoBehaviour 包装器（PlayerCharacterController 或 AICharacterController）驱动。
    /// 
    /// CharacterBase 负责：
    /// - 管理状态机（StateMachine）- 控制角色行为状态
    /// - 管理命令处理器（CommandProcessor）- 处理输入命令
    /// - 管理体力系统（StaminaSystem）- 管理资源消耗
    /// - 管理冷却系统（CooldownSystem）- 控制动作节奏
    /// - 管理角色属性（CharacterStats）- 存储角色配置
    /// 
    /// 它作为所有子系统的集成点，确保各个系统能够协同工作。
    /// </summary>
    public class CharacterBase
    {
        #region Private Fields
        
        /// <summary>
        /// 角色名称（用于调试和日志）
        /// </summary>
        private string m_Name;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool m_EnableDebugLog = true;
        
        /// <summary>
        /// 状态机实例
        /// </summary>
        private StateMachine m_StateMachine;
        
        /// <summary>
        /// 命令处理器实例
        /// </summary>
        private CommandProcessor m_CommandProcessor;
        
        /// <summary>
        /// 体力系统实例
        /// </summary>
        private StaminaSystem m_StaminaSystem;
        
        /// <summary>
        /// 冷却系统实例
        /// </summary>
        private CooldownSystem m_CooldownSystem;
        
        /// <summary>
        /// 生命值系统实例
        /// </summary>
        private HealthSystem m_HealthSystem;
        
        /// <summary>
        /// 伤害处理器实例
        /// </summary>
        private DamageHandler m_DamageHandler;
        
        /// <summary>
        /// 角色属性配置
        /// </summary>
        private CharacterStats m_Stats;
        
        /// <summary>
        /// Transform 引用（由 Controller 设置）
        /// </summary>
        private Transform m_Transform;
        
        /// <summary>
        /// 空间感知器引用（由 Controller 设置）
        /// </summary>
        private SpatialSensor m_Sensor;
        
        /// <summary>
        /// 上次执行重叠分离的时间戳（用于防止过于频繁触发）
        /// </summary>
        private float m_LastOverlapSeparationTime = -1f;
        
        /// <summary>
        /// 重叠分离的最小间隔时间（秒），防止过于频繁触发
        /// 【优化】从1.0f增加到2.0f，进一步降低触发频率，避免频繁弹开
        /// </summary>
        private const float c_OverlapSeparationCooldown = 2.0f;
        
        #endregion
        
        #region Public Properties
        
        /// <summary>
        /// 获取角色名称
        /// </summary>
        public string Name => m_Name;
        
        /// <summary>
        /// 获取状态机
        /// </summary>
        public StateMachine StateMachine => m_StateMachine;
        
        /// <summary>
        /// 获取命令处理器
        /// </summary>
        public CommandProcessor CommandProcessor => m_CommandProcessor;
        
        /// <summary>
        /// 获取体力系统
        /// </summary>
        public StaminaSystem StaminaSystem => m_StaminaSystem;
        
        /// <summary>
        /// 获取冷却系统
        /// </summary>
        public CooldownSystem CooldownSystem => m_CooldownSystem;
        
        /// <summary>
        /// 获取生命值系统
        /// </summary>
        public HealthSystem HealthSystem => m_HealthSystem;
        
        /// <summary>
        /// 获取伤害处理器
        /// </summary>
        public DamageHandler DamageHandler => m_DamageHandler;
        
        /// <summary>
        /// 获取角色属性配置
        /// </summary>
        public CharacterStats Stats => m_Stats;
        
        /// <summary>
        /// 获取 Transform 引用（用于移动命令等需要访问 Transform 的操作）
        /// </summary>
        public Transform transform => m_Transform;
        
        /// <summary>
        /// 获取空间感知器引用（用于移动命令的环境检测）
        /// </summary>
        public SpatialSensor Sensor => m_Sensor;

        /// <summary>
        /// 获取角色当前面朝方向（世界坐标，归一化，水平方向）
        /// 注意：这是 transform.forward 的包装，确保 y=0（水平方向）
        /// </summary>
        public Vector3 Forward
        {
            get
            {
                if (m_Transform == null)
                {
                    return Vector3.forward; // 默认值
                }
                Vector3 forward = m_Transform.forward;
                forward.y = 0; // 确保水平方向
                return forward.normalized;
            }
        }

        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="name">角色名称</param>
        /// <param name="statsConfig">角色属性配置（ScriptableObject）</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public CharacterBase(string name, CharacterStatsConfigSO statsConfig = null, bool enableDebugLog = true)
        {
            m_Name = name;
            m_EnableDebugLog = enableDebugLog;
            
            // 初始化角色属性配置（从 ConfigSO 创建运行时实例）
            if (statsConfig != null)
            {
                m_Stats = new CharacterStats(statsConfig);
            }
            else
            {
                m_Stats = new CharacterStats();
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[CharacterBase] ⚠️ {m_Name} 未设置 CharacterStatsConfigSO，使用默认配置");
                }
            }
            
            // 初始化所有系统
            Initialize();
        }
        
        /// <summary>
        /// 构造函数（使用 CharacterStats 实例）
        /// </summary>
        /// <param name="name">角色名称</param>
        /// <param name="stats">角色属性配置实例</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public CharacterBase(string name, CharacterStats stats, bool enableDebugLog = true)
        {
            m_Name = name;
            m_EnableDebugLog = enableDebugLog;
            m_Stats = stats ?? new CharacterStats();
            
            // 初始化所有系统
            Initialize();
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 更新角色逻辑（由 MonoBehaviour 包装器每帧调用）
        /// </summary>
        /// <param name="deltaTime">时间增量</param>
        public void Update(float deltaTime)
        {
            // 【重叠检测与自动分离】优先处理角色重叠情况
            CheckAndHandleOverlap();
            
            // 更新状态机
            if (m_StateMachine != null)
            {
                m_StateMachine.Update();
            }
            
            // 处理命令队列
            if (m_CommandProcessor != null)
            {
                m_CommandProcessor.ProcessCommands();
            }
        }
        
        /// <summary>
        /// 检查并处理角色重叠
        /// 【优化】引入不对称判断和状态检查，避免双方同时后退
        /// </summary>
        private void CheckAndHandleOverlap()
        {
            // 只在非KO状态下检测
            if (m_StateMachine == null || m_Sensor == null || m_Sensor.Opponent == null)
            {
                return;
            }
            
            var currentState = m_StateMachine.GetCurrentState();
            if (currentState is States.KOState)
            {
                return; // KO状态下不处理
            }
            
            // 【新增】如果正在攻击，禁用碰撞分离（近身肉搏是正常的）
            if (currentState is States.AttackState)
            {
                return; // 攻击状态下不触发分离，允许近身战斗
            }
            
            // 计算与对手的距离
            float distanceToOpponent = m_Sensor.DistToOpponent;
            
            // 【优化】降低重叠阈值：从0.5f降低到0.3f，更近才触发分离
            // 这样可以避免正常的近身战斗被强制弹开
            float overlapThreshold = 0.3f;
            
            if (distanceToOpponent < overlapThreshold)
            {
                // 【新增】不对称判断：检查对手状态，避免双方同时后退
                // 通过 Transform 获取对手的 CharacterBase
                CharacterBase opponentChar = GetOpponentCharacterBase(m_Sensor.Opponent);
                
                if (opponentChar != null)
                {
                    var opponentState = opponentChar.StateMachine?.GetCurrentState();
                    
                    // 如果对手正在攻击，自己不后退（让对手推着自己走）
                    if (opponentState is States.AttackState)
                    {
                        if (m_EnableDebugLog)
                        {
                            Debug.Log($"[CharacterBase] 🥊 对手正在攻击，不触发分离 - 角色: {m_Name}");
                        }
                        return; // 对手在攻击，自己不后退
                    }
                    
                    // 【方案A：基于InstanceID的不对称判断】
                    // 如果对手也在移动且距离很近，使用ID判断谁让路
                    if (opponentState is States.MoveState && distanceToOpponent < 0.35f)
                    {
                        // 获取双方的InstanceID（通过Transform的GetInstanceID）
                        int myID = m_Transform != null ? m_Transform.GetInstanceID() : 0;
                        int opponentID = opponentChar.transform != null ? opponentChar.transform.GetInstanceID() : 0;
                        
                        // ID小的让路（或者可以随机选择）
                        if (myID > opponentID)
                        {
                            if (m_EnableDebugLog)
                            {
                                Debug.Log($"[CharacterBase] 🔄 对手也在移动，基于ID判断：对手让路 - 角色: {m_Name} (ID: {myID} > {opponentID})");
                            }
                            return; // 对手让路，自己不后退
                        }
                    }
                }
                
                // 检测到重叠，执行自动分离
                HandleOverlapSeparation();
            }
        }
        
        /// <summary>
        /// 处理重叠分离：后退或侧移
        /// </summary>
        private void HandleOverlapSeparation()
        {
            if (m_Sensor == null || m_Sensor.Opponent == null || m_Transform == null)
            {
                return;
            }
            
            // 防止过于频繁触发：检查冷却时间
            float currentTime = Time.time;
            if (m_LastOverlapSeparationTime > 0 && (currentTime - m_LastOverlapSeparationTime) < c_OverlapSeparationCooldown)
            {
                return; // 还在冷却中，不重复触发
            }
            
            // 更新时间戳
            m_LastOverlapSeparationTime = currentTime;
            
            // 计算远离对手的方向
            Vector3 toOpponent = (m_Sensor.Opponent.position - m_Transform.position);
            toOpponent.y = 0;
            
            if (toOpponent.sqrMagnitude < 0.01f)
            {
                return; // 距离太近，无法计算方向
            }
            
            Vector3 awayFromOpponent = -toOpponent.normalized;
            
            // 检查后面是否有墙
            bool hasWallBehind = m_Sensor.IsWallBack;
            
            Vector3 moveDirection;
            float moveDistance = 0.8f; // 后退/侧移距离（稍大一些，确保分离）
            
            if (hasWallBehind)
            {
                // 后面有墙，改为侧移
                // 优先选择没有墙的一侧
                bool canMoveLeft = !m_Sensor.IsWallLeft;
                bool canMoveRight = !m_Sensor.IsWallRight;
                
                // 计算侧向方向（垂直于远离对手的方向）
                Vector3 rightDir = Vector3.Cross(Vector3.up, awayFromOpponent).normalized;
                
                if (canMoveLeft && canMoveRight)
                {
                    // 两侧都可以，随机选择
                    moveDirection = UnityEngine.Random.Range(0f, 1f) > 0.5f ? rightDir : -rightDir;
                }
                else if (canMoveLeft)
                {
                    // 只能左侧
                    moveDirection = rightDir;
                }
                else if (canMoveRight)
                {
                    // 只能右侧
                    moveDirection = -rightDir;
                }
                else
                {
                    // 两侧都有墙，无法移动，只能尝试后退（虽然后面有墙，但总比不移动好）
                    moveDirection = awayFromOpponent;
                }
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[CharacterBase] 🚨 检测到重叠且后面有墙，执行侧移分离 - 角色: {m_Name}, 方向: {moveDirection}");
                }
            }
            else
            {
                // 后面没有墙，直接后退
                moveDirection = awayFromOpponent;
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[CharacterBase] 🚨 检测到重叠，执行后退分离 - 角色: {m_Name}, 方向: {moveDirection}");
                }
            }
            
            // 创建紧急移动命令（使用高优先级，确保能够打断当前状态）
            // 方案：直接切换到移动状态，绕过命令系统，确保立即执行
            if (m_StateMachine != null)
            {
                // 获取移动速度和旋转速度
                float moveSpeed = m_Stats != null ? m_Stats.MoveSpeed : 2.0f;
                float rotationSpeed = m_Stats != null ? m_Stats.RotationSpeed : 360f;
                
                // 直接创建并切换到移动状态（高优先级，立即执行）
                // 使用 this（CharacterBase 本身）作为 owner
                var moveState = new States.MoveState(this, moveDirection, moveSpeed, rotationSpeed);
                m_StateMachine.ChangeState(moveState);
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[CharacterBase] ✅ 已切换到紧急分离移动状态 - 角色: {m_Name}");
                }
            }
        }
        
        #endregion
        
        #region Private Methods
        
        /// <summary>
        /// 通过 Transform 获取对手的 CharacterBase
        /// </summary>
        /// <param name="opponentTransform">对手的 Transform</param>
        /// <returns>对手的 CharacterBase，如果找不到则返回 null</returns>
        private CharacterBase GetOpponentCharacterBase(Transform opponentTransform)
        {
            if (opponentTransform == null)
            {
                return null;
            }
            
            // 尝试从 AICharacterController 获取
            var aiController = opponentTransform.GetComponent<AICharacterController>();
            if (aiController != null)
            {
                // 通过反射获取 m_Character 字段（因为它是 private）
                var field = typeof(AICharacterController).GetField("m_Character", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    return field.GetValue(aiController) as CharacterBase;
                }
            }
            
            // 尝试从 PlayerCharacterController 获取
            var playerController = opponentTransform.GetComponent<PlayerCharacterController>();
            if (playerController != null)
            {
                // 通过反射获取 m_Character 字段（因为它是 private）
                var field = typeof(PlayerCharacterController).GetField("m_Character", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    return field.GetValue(playerController) as CharacterBase;
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 初始化所有系统
        /// </summary>
        private void Initialize()
        {
            // 1. 初始化体力系统
            InitializeStaminaSystem();
            
            // 2. 初始化冷却系统
            InitializeCooldownSystem();
            
            // 3. 初始化生命值系统
            InitializeHealthSystem();
            
            // 4. 初始化伤害处理器
            InitializeDamageHandler();
            
            // 5. 初始化命令处理器
            InitializeCommandProcessor();
            
            // 6. 初始化状态机（最后初始化，因为它依赖其他系统）
            InitializeStateMachine();
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[CharacterBase] ✅ 初始化完成 - {m_Name}");
            }
        }
        
        /// <summary>
        /// 初始化体力系统
        /// </summary>
        private void InitializeStaminaSystem()
        {
            m_StaminaSystem = new StaminaSystem(m_Stats);
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[CharacterBase] ✅ 体力系统初始化完成 - 最大体力: {m_Stats.MaxStamina}, 恢复速率: {m_Stats.StaminaRecoveryRate}/秒");
            }
        }
        
        /// <summary>
        /// 初始化冷却系统
        /// </summary>
        private void InitializeCooldownSystem()
        {
            m_CooldownSystem = new CooldownSystem();
            
            if (m_EnableDebugLog)
            {
                Debug.Log("[CharacterBase] ✅ 冷却系统初始化完成");
            }
        }
        
        /// <summary>
        /// 初始化生命值系统
        /// </summary>
        private void InitializeHealthSystem()
        {
            // m_Stats 已经包含了从 CharacterStatsConfigSO 读取的 MaxHealth
            m_HealthSystem = new HealthSystem(m_Stats);
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[CharacterBase] ✅ 生命值系统初始化完成 - 最大生命值: {m_Stats.MaxHealth}");
            }
        }
        
        /// <summary>
        /// 初始化伤害处理器
        /// </summary>
        private void InitializeDamageHandler()
        {
            // 创建 DamageHandler 实例
            // 注意：DamageHandler 需要访问 CharacterBase 的其他系统（Stats, StateMachine, HealthSystem）
            // 因此通过构造函数传入配置，但实际使用时通过 ApplyHit() 方法传入 CharacterBase 引用
            m_DamageHandler = new DamageHandler(
                eventBus: null,  // 使用默认的静态 EventBus
                globalStats: null,  // 使用实例的 Stats（通过 ApplyHit 传入的 CharacterBase 访问）
                damageConfig: null,  // 使用全局配置（通过 DamageHandler.SetGlobalConfig() 设置）
                enableDebugLog: m_EnableDebugLog
            );
            
            if (m_EnableDebugLog)
            {
                Debug.Log("[CharacterBase] ✅ 伤害处理器初始化完成");
            }
        }
        
        /// <summary>
        /// 初始化命令处理器
        /// </summary>
        private void InitializeCommandProcessor()
        {
            m_CommandProcessor = new CommandProcessor(this);
            
            if (m_EnableDebugLog)
            {
                Debug.Log("[CharacterBase] ✅ 命令处理器初始化完成");
            }
        }
        
        /// <summary>
        /// 初始化状态机
        /// </summary>
        private void InitializeStateMachine()
        {
            // 创建初始状态（IdleState）
            IdleState initialState = new IdleState(this);
            
            // 创建状态机
            m_StateMachine = new StateMachine(this, initialState);
            
            if (m_EnableDebugLog)
            {
                Debug.Log("[CharacterBase] ✅ 状态机初始化完成 - 初始状态: IdleState");
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 重置角色到初始状态（用于重新开始或重置）
        /// </summary>
        public void ResetToInitialState()
        {
            // 清空命令队列
            m_CommandProcessor?.ClearQueue();
            m_CommandProcessor?.ClearCurrentAction();
            
            // 重置冷却
            m_CooldownSystem?.ClearAll();
            
            // 重置体力（恢复到最大值）
            if (m_StaminaSystem != null)
            {
                // 通过重新初始化来重置体力
                m_StaminaSystem = new StaminaSystem(m_Stats);
            }
            
            // 重置生命值（恢复到最大值）
            if (m_HealthSystem != null)
            {
                m_HealthSystem.ResetToMax();
            }
            
            // 切换回待机状态
            if (m_StateMachine != null)
            {
                IdleState idleState = new IdleState(this);
                m_StateMachine.ChangeState(idleState);
            }
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[CharacterBase] 🔄 {m_Name} 已重置到初始状态");
            }
        }
        
        /// <summary>
        /// 获取当前体力百分比（0-1）
        /// </summary>
        /// <returns>当前体力百分比</returns>
        public float GetStaminaPercentage()
        {
            if (m_StaminaSystem == null)
            {
                return 0f;
            }
            
            float current = m_StaminaSystem.GetCurrentStamina();
            float max = m_StaminaSystem.GetMaxStamina();
            
            if (max <= 0)
            {
                return 0f;
            }
            
            return Mathf.Clamp01(current / max);
        }
        
        /// <summary>
        /// 设置 Transform 引用（由 Controller 在初始化后调用）
        /// </summary>
        /// <param name="transform">角色的 Transform 组件</param>
        public void SetTransform(Transform transform)
        {
            m_Transform = transform;
            if (m_EnableDebugLog)
            {
                Debug.Log($"[CharacterBase] ✅ Transform 引用已设置 - {m_Name}");
            }
        }
        
        /// <summary>
        /// 设置空间感知器引用（由 Controller 在初始化后调用）
        /// </summary>
        /// <param name="sensor">空间感知器组件</param>
        public void SetSensor(SpatialSensor sensor)
        {
            m_Sensor = sensor;
            if (m_EnableDebugLog)
            {
                Debug.Log($"[CharacterBase] ✅ SpatialSensor 引用已设置 - {m_Name}");
            }
        }
        
        #endregion
    }
}


