using UnityEngine;
using Boxing.Data;
using Boxing.Animation;
using FIMSpace.FProceduralAnimation;

namespace Boxing.Physics
{
    /// <summary>
    /// 混合动画物理控制器
    /// 
    /// 职责：连接逻辑层（ActionConfigSO/AnimationTimelineManager）与 Ragdoll Animator 2 插件。
    /// 这是动画/物理混合系统的核心桥梁，负责协调动画播放和物理驱动的混合。
    /// 
    /// 核心功能：
    /// - 接收动作配置（ActionConfigSO）并启动动画和物理系统
    /// - 每帧根据 NormalizedTime 采样 MusclePowerCurve 并设置 MusclesPower
    /// - 管理动作的完整生命周期（启动、执行、停止）
    /// 
    /// 【当前使用的系统】：
    /// - RagdollBlend：始终保持 1.0（确保碰撞体始终有效）
    /// - MusclesPower：根据 MusclePowerCurve 和 NormalizedTime 动态调整（0.0-2.0）
    /// - NormalizedTime：从 AnimationTimelineManager 获取，用于采样曲线
    /// 
    /// 【已弃用】：
    /// - PhysicsWeight → RagdollBlend 的映射（不再使用）
    /// 
    /// 架构约束：
    /// - 这是一个 MonoBehaviour 组件，必须在 Unity 层（PlayerCharacterController）中持有
    /// - CharacterBase 不能持有此引用（保持纯逻辑层分离）
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class HybridAnimationPhysicsController : MonoBehaviour
    {
        #region Private Fields

        [Header("Ragdoll 组件")]
        [Tooltip("Ragdoll Animator 2 组件引用（必须在角色 Prefab 上添加）")]
        [SerializeField] private RagdollAnimator2 m_Ragdoll;

        [Header("移动系统")]
        [Tooltip("目标对手 Transform（用于战术移动时的朝向计算，可选）")]
        [SerializeField] private Transform m_TargetOpponent;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;

        /// <summary>
        /// Animator 组件引用（用于播放动画）
        /// </summary>
        private Animator m_Animator;

        /// <summary>
        /// 主 Rigidbody 组件引用（用于物理移动）
        /// </summary>
        private Rigidbody m_MainRigidbody;

        /// <summary>
        /// 动画时间线管理器（纯逻辑类）
        /// </summary>
        private AnimationTimelineManager m_TimelineManager;

        /// <summary>
        /// 当前执行的动作配置
        /// </summary>
        private ActionConfigSO m_CurrentAction;

        /// <summary>
        /// 是否正在执行动作
        /// </summary>
        private bool m_IsActionActive;

        /// <summary>
        /// 上一个动作配置（用于过渡）
        /// </summary>
        private ActionConfigSO m_PreviousAction;

        /// <summary>
        /// 是否正在过渡中
        /// </summary>
        private bool m_IsTransitioning;

        #endregion
        
        #region Constants
        
        /// <summary>
        /// RagdollBlend 固定值（始终保持物理驱动，确保碰撞体始终有效）
        /// </summary>
        private const float c_RagdollBlendValue = 1.0f;
        
        /// <summary>
        /// Idle 状态的肌肉力量（保持呼吸感）
        /// </summary>
        private const float c_IdleMusclesPower = 0.9f;
        
        /// <summary>
        /// 默认曲线的峰值保持比例（前 90% 保持最大值）
        /// </summary>
        private const float c_DefaultCurvePeakRatio = 0.9f;

        /// <summary>
        /// 面向敌人的角度容忍值（度）
        /// 角色朝向与敌人方向的夹角超过此值时，会旋转面向敌人
        /// 核心原则：所有移动行为都要面向敌人，角度偏差控制在 ±10 度以内
        /// </summary>
        private const float c_FaceOpponentAngleTolerance = 10f;
        
        /// <summary>
        /// 默认曲线的最大值
        /// </summary>
        private const float c_DefaultCurveMaxValue = 1.0f;
        
        /// <summary>
        /// 默认曲线的结束值（动作结束时的肌肉力量）
        /// </summary>
        private const float c_DefaultCurveEndValue = 0.3f;
        
        /// <summary>
        /// 下半身动画层索引（用于移动动画）
        /// Base Layer = 0, Lower Body Layer = 1
        /// </summary>
        private const int c_LowerBodyLayerIndex = 1;
        
        /// <summary>
        /// Base Layer 索引
        /// </summary>
        private const int c_BaseLayerIndex = 0;

        #endregion

        #region Public Properties

        /// <summary>
        /// 获取 Ragdoll Animator 2 组件
        /// </summary>
        public RagdollAnimator2 Ragdoll => m_Ragdoll;

        /// <summary>
        /// 获取动画时间线管理器
        /// </summary>
        public AnimationTimelineManager TimelineManager => m_TimelineManager;

        /// <summary>
        /// 获取当前是否正在执行动作
        /// </summary>
        public bool IsActionActive => m_IsActionActive;

        /// <summary>
        /// 获取当前动作配置
        /// </summary>
        public ActionConfigSO CurrentAction => m_CurrentAction;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            Initialize();
        }

        private void Update()
        {
            // 【修复】添加组件初始化检查，防止 NullReferenceException
            if (m_Animator == null || m_Ragdoll == null || m_TimelineManager == null)
            {
                return; // 组件未初始化，跳过更新
            }
            
            // 每帧更新时间线并同步肌肉力量
            if (m_IsActionActive)
            {
                // 更新时间线（计算 NormalizedTime）
                m_TimelineManager.UpdateTimeline(Time.deltaTime);

                // 【新方案】根据 NormalizedTime 采样 MusclePowerCurve 并设置 MusclesPower
                if (m_Ragdoll != null && m_CurrentAction != null)
                {
                    // 始终保持 RagdollBlend = 1.0（确保碰撞体始终有效）
                    m_Ragdoll.RagdollBlend = c_RagdollBlendValue;
                    
                    // 采样肌肉力量曲线
                    float normalizedTime = m_TimelineManager.NormalizedTime;
                    float curveValue = c_DefaultCurveMaxValue; // 默认值
                    
                    if (m_CurrentAction.MusclePowerCurve != null && m_CurrentAction.MusclePowerCurve.keys.Length > 0)
                    {
                        // 使用配置的曲线
                        curveValue = m_CurrentAction.MusclePowerCurve.Evaluate(normalizedTime);
                    }
                    else
                    {
                        // 如果没有配置曲线，使用默认曲线：起手即 1.0，结束前快速下降
                        if (normalizedTime < c_DefaultCurvePeakRatio)
                        {
                            curveValue = c_DefaultCurveMaxValue; // 前 90% 保持最大值
                        }
                        else
                        {
                            // 最后 10% 快速下降
                            float falloff = (normalizedTime - c_DefaultCurvePeakRatio) / (1.0f - c_DefaultCurvePeakRatio);
                            curveValue = Mathf.Lerp(c_DefaultCurveMaxValue, c_DefaultCurveEndValue, falloff);
                        }
                    }
                    
                    // 应用倍率
                    float targetPower = curveValue * m_CurrentAction.MuscleMultiplier;
                    
                    // 设置肌肉力量
                    m_Ragdoll.Handler.MusclesPower = targetPower;
                    
                    // 应用参数（必须在设置后调用）
                    m_Ragdoll.Handler.User_UpdateJointsPlayParameters(false);

                if (m_EnableDebugLog && Time.frameCount % 60 == 0) // 每 60 帧打印一次，避免日志过多
                {
                        Debug.Log($"[HybridController] NormalizedTime: {normalizedTime:F3}, " +
                                 $"MusclesPower: {targetPower:F3}, " +
                             $"RagdollBlend: {m_Ragdoll.RagdollBlend:F3}, " +
                             $"Phase: {m_TimelineManager.CurrentPhase}");
                    }
                }
            }
            else
            {
                // 动作未执行时，确保 RagdollBlend = 1.0，MusclesPower = 0.3（Idle 状态）
                if (m_Ragdoll != null)
                {
                    if (m_Ragdoll.RagdollBlend != c_RagdollBlendValue)
                {
                        m_Ragdoll.RagdollBlend = c_RagdollBlendValue;
                    }
                    
                    if (m_Ragdoll.Handler.MusclesPower != c_IdleMusclesPower)
                    {
                        m_Ragdoll.Handler.MusclesPower = c_IdleMusclesPower;
                        m_Ragdoll.Handler.User_UpdateJointsPlayParameters(false);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            // 清理事件订阅
            if (m_TimelineManager != null)
            {
                m_TimelineManager.OnActionCompleted -= OnActionCompletedHandler;
                m_TimelineManager.OnPhaseChanged -= OnPhaseChangedHandler;
            }
        }

        #endregion

        #region Initialization

        /// <summary>
        /// 初始化组件
        /// </summary>
        private void Initialize()
        {
            // 1. 获取 Animator 组件
            m_Animator = GetComponent<Animator>();
            if (m_Animator == null)
            {
                Debug.LogError("[HybridController] ❌ 未找到 Animator 组件！");
                return;
            }

            // 2. 获取 Rigidbody 组件（用于物理移动）
            m_MainRigidbody = GetComponent<Rigidbody>();
            if (m_MainRigidbody == null)
            {
                Debug.LogWarning("[HybridController] ⚠️ 未找到 Rigidbody 组件！物理移动功能将不可用。");
            }

            // 3. 检查 RagdollAnimator2 组件
            if (m_Ragdoll == null)
            {
                m_Ragdoll = GetComponent<RagdollAnimator2>();
                if (m_Ragdoll == null)
                {
                    Debug.LogWarning("[HybridController] ⚠️ 未找到 RagdollAnimator2 组件！物理混合功能将不可用。");
                }
            }

            // 4. 创建时间线管理器
            m_TimelineManager = new AnimationTimelineManager();
            m_TimelineManager.OnActionCompleted += OnActionCompletedHandler;
            m_TimelineManager.OnPhaseChanged += OnPhaseChangedHandler;

            // 5. 初始化 Ragdoll 参数（新方案：始终保持 RagdollBlend = 1.0）
            if (m_Ragdoll != null)
            {
                // 强制设置 RagdollBlend = 1.0（确保碰撞体始终有效）
                m_Ragdoll.RagdollBlend = c_RagdollBlendValue;
                
                // 设置初始肌肉力量（Idle 时的呼吸感）
                m_Ragdoll.Handler.MusclesPower = c_IdleMusclesPower;
                
                // 应用参数
                m_Ragdoll.Handler.User_UpdateJointsPlayParameters(false);
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[HybridController] ✅ 已初始化 Ragdoll 参数 - RagdollBlend: {c_RagdollBlendValue}, MusclesPower: {c_IdleMusclesPower}");
                }
            }

            // 6. 初始化状态
            m_IsActionActive = false;
            m_CurrentAction = null;

            if (m_EnableDebugLog)
            {
                Debug.Log($"[HybridController] ✅ 初始化完成 - Animator: {m_Animator != null}, " +
                         $"Ragdoll: {m_Ragdoll != null}, TimelineManager: {m_TimelineManager != null}");
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 执行动作
        /// 
        /// 职责：
        /// 1. 启动 AnimationTimelineManager
        /// 2. 设置初始 RagdollBlend = 0（完全动画驱动）
        /// 3. 播放动画（通过 Animator）
        /// 4. 更新关节参数（如果配置了 JointMotorConfigSO）
        /// </summary>
        /// <param name="actionConfig">动作配置</param>
        public void ExecuteAction(ActionConfigSO actionConfig)
        {
            if (actionConfig == null)
            {
                Debug.LogError("[HybridController] ❌ ExecuteAction 失败：ActionConfigSO 为空");
                return;
            }

            // 【修复】添加组件初始化检查
            if (m_Animator == null)
            {
                Debug.LogError("[HybridController] ❌ ExecuteAction 失败：Animator 未初始化");
                return;
            }

            if (m_TimelineManager == null)
            {
                Debug.LogError("[HybridController] ❌ ExecuteAction 失败：TimelineManager 未初始化");
                return;
            }

            // 保存上一个动作配置（用于过渡）
            m_PreviousAction = m_CurrentAction;

            // 如果已有动作在执行，先停止旧动作（确保动画被中断）
            if (m_IsActionActive)
            {
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[HybridController] 🔄 检测到旧动作正在执行，先停止旧动作: {m_CurrentAction?.name}");
                }
                
                // 【修复】先停止旧动作，确保动画被正确中断
                // 注意：这里不传入目标动画，让 StopAction 使用默认过渡
                StopAction();
                
                // 标记为过渡中
                m_IsTransitioning = true;
            }

            // 保存当前动作配置
            m_CurrentAction = actionConfig;
            m_IsActionActive = true;

            // 1. 启动时间线管理器
            if (m_TimelineManager != null)
            {
                m_TimelineManager.StartAction(actionConfig);
            }

            // 2. 设置 Ragdoll 参数（新方案：始终保持 RagdollBlend = 1.0）
            if (m_Ragdoll != null)
            {
                // 始终保持 RagdollBlend = 1.0（确保碰撞体始终有效）
                m_Ragdoll.RagdollBlend = c_RagdollBlendValue;
                
                // 确保处于 Standing 模式
                if (m_Ragdoll.Handler.AnimatingMode != RagdollHandler.EAnimatingMode.Standing)
                {
                    m_Ragdoll.Handler.User_SwitchFallState(RagdollHandler.EAnimatingMode.Standing);
                }

                // 初始肌肉力量（将在 Update 中根据曲线动态调整）
                // 如果配置了曲线，从曲线起点采样；否则使用默认值 1.0
                float initialPower = c_DefaultCurveMaxValue;
                if (actionConfig.MusclePowerCurve != null && actionConfig.MusclePowerCurve.keys.Length > 0)
                {
                    initialPower = actionConfig.MusclePowerCurve.Evaluate(0f) * actionConfig.MuscleMultiplier;
                }
                else
                {
                    initialPower = c_DefaultCurveMaxValue * actionConfig.MuscleMultiplier;
                }
                
                m_Ragdoll.Handler.MusclesPower = initialPower;
                
                // 应用参数
                    m_Ragdoll.Handler.User_UpdateJointsPlayParameters(false);
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[HybridController] 🎬 动作开始 - RagdollBlend: {c_RagdollBlendValue}, 初始 MusclesPower: {initialPower:F3}");
                }
            }

            // 4. 播放动画（使用过渡时间）
            if (!string.IsNullOrEmpty(actionConfig.AnimationName))
            {
                // 使用进入过渡时间进行动画切换
                float transitionTime = actionConfig.EnterTransitionTime;
                
                // 如果是从另一个动作切换过来，使用进入过渡时间
                if (m_PreviousAction != null && m_IsTransitioning)
                {
                    // 使用 CrossFade 实现平滑过渡
                    m_Animator.CrossFade(actionConfig.AnimationName, transitionTime, 0, 0f);
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log($"[HybridController] 🎬 执行动作（过渡） - 动画: {actionConfig.AnimationName}, " +
                                 $"过渡时间: {transitionTime}秒, " +
                                 $"持续时间: {actionConfig.ActionDuration}秒, " +
                                 $"伤害倍率: {actionConfig.DamageMultiplier:F2}");
                    }
                    
                    // 重置过渡标志
                    m_IsTransitioning = false;
                }
                else
                {
                    // 如果没有上一个动作，直接播放（首次播放或从待机状态）
                    m_Animator.CrossFade(actionConfig.AnimationName, transitionTime, 0, 0f);
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[HybridController] 🎬 执行动作 - 动画: {actionConfig.AnimationName}, " +
                                 $"过渡时间: {transitionTime}秒, " +
                             $"持续时间: {actionConfig.ActionDuration}秒, " +
                             $"伤害倍率: {actionConfig.DamageMultiplier}");
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[HybridController] ⚠️ ActionConfigSO '{actionConfig.name}' 的 AnimationName 为空，无法播放动画");
            }
        }

        /// <summary>
        /// 停止动作
        /// 
        /// 职责：
        /// 1. 停止时间线管理器
        /// 2. 使用退出过渡时间切换回待机动画
        /// 3. 调用 handler.User_TransitionToStandingMode() 平滑过渡回站立模式
        /// 4. 重置状态
        /// </summary>
        /// <param name="targetAnimationName">目标动画名称（可选，如果为空则使用默认待机动画）</param>
        public void StopAction(string targetAnimationName = null)
        {
            // 【修复】添加组件初始化检查
            if (m_Animator == null)
        {
                Debug.LogWarning("[HybridController] ⚠️ StopAction 失败：Animator 未初始化");
                return;
            }
            
            if (!m_IsActionActive)
            {
                return;
            }

            // 1. 停止时间线管理器
            if (m_TimelineManager != null)
            {
                m_TimelineManager.StopAction();
            }

            // 2. 使用退出过渡时间切换动画
            if (m_CurrentAction != null)
            {
                float exitTransitionTime = m_CurrentAction.ExitTransitionTime;
                
                // 如果指定了目标动画，切换到目标动画；否则切换到待机动画
                if (!string.IsNullOrEmpty(targetAnimationName))
                {
                    m_Animator.CrossFade(targetAnimationName, exitTransitionTime, 0, 0f);
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log($"[HybridController] 🛑 停止动作（过渡到 {targetAnimationName}） - 过渡时间: {exitTransitionTime}秒");
                    }
                }
                else
                {
                    // 如果没有指定目标动画，尝试切换到 "Idle" 或保持当前状态
                    // 注意：这里假设有 "Idle" 动画，如果没有可以忽略动画切换
                    if (m_Animator.HasState(0, Animator.StringToHash("Idle")))
                    {
                        m_Animator.CrossFade("Idle", exitTransitionTime, 0, 0f);
                    }
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log($"[HybridController] 🛑 停止动作 - 过渡时间: {exitTransitionTime}秒");
                    }
                }
            }

            // 3. 平滑过渡回站立模式并重置肌肉力量
            if (m_Ragdoll != null)
            {
                // 始终保持 RagdollBlend = 1.0
                m_Ragdoll.RagdollBlend = c_RagdollBlendValue;
                
                // 如果当前不在 Standing 模式，则过渡回 Standing
                if (m_Ragdoll.Handler.AnimatingMode != RagdollHandler.EAnimatingMode.Standing)
                {
                    // 使用两个参数的版本，明确指定 delay = 0f 以消除重载歧义
                    m_Ragdoll.Handler.User_TransitionToStandingMode(transitionDuration: 0.8f, delay: 0f);
                }
                
                // 重置肌肉力量到 Idle 状态（保持呼吸感）
                m_Ragdoll.Handler.MusclesPower = c_IdleMusclesPower;
                
                // 应用参数
                m_Ragdoll.Handler.User_UpdateJointsPlayParameters(false);
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[HybridController] 🛑 动作停止 - RagdollBlend: {c_RagdollBlendValue}, MusclesPower 重置为 {c_IdleMusclesPower}");
                }
            }

            // 4. 重置状态
            m_PreviousAction = m_CurrentAction;
            m_IsActionActive = false;
            m_CurrentAction = null;
            m_IsTransitioning = false;
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// 动作完成事件处理器
        /// </summary>
        private void OnActionCompletedHandler()
        {
            if (m_EnableDebugLog)
            {
                Debug.Log("[HybridController] ✅ 动作完成事件触发");
            }

            // 动作完成后，停止动作（这会触发过渡回站立模式）
            StopAction();
        }

        /// <summary>
        /// 阶段切换事件处理器
        /// </summary>
        /// <param name="phase">新阶段</param>
        private void OnPhaseChangedHandler(PhaseType phase)
        {
            if (m_EnableDebugLog)
            {
                Debug.Log($"[HybridController] 🔄 阶段切换: {phase}");
            }

            // 可以根据阶段执行不同的逻辑
            // 例如：在 Active 阶段开启碰撞检测等（Week 3 实现）
        }

        #endregion

        #region Movement System

        /// <summary>
        /// 驱动角色移动（参数化）
        /// 
        /// 职责：同时处理物理移动和动画混合，确保物理与视觉同步
        /// </summary>
        /// <param name="worldMoveDir">世界坐标下的移动方向（归一化）</param>
        /// <param name="speed">移动速度（米/秒）</param>
        /// <param name="rotationSpeed">转身速度（度/秒）</param>
        public void DriveMovement(Vector3 worldMoveDir, float speed, float rotationSpeed)
        {
            if (m_MainRigidbody == null || m_Animator == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[HybridController] ⚠️ Rigidbody 或 Animator 未初始化，无法驱动移动");
                }
                return;
            }

            // 【修复 NaN 问题】验证输入参数的有效性
            if (float.IsNaN(speed) || float.IsNaN(rotationSpeed) || speed < 0)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[HybridController] ⚠️ 无效的移动参数 - speed: {speed}, rotationSpeed: {rotationSpeed}");
                }
                return;
            }

            // 【优化】最小速度阈值：低于此值不更新动画状态，避免微小移动触发动画混合
            const float MIN_ANIMATION_SPEED = 0.1f; // 最小动画更新速度（米/秒）
            if (speed < MIN_ANIMATION_SPEED)
            {
                // 速度太小，停止移动并重置动画
                StopMovement();
                return;
            }

            // 【修复 NaN 问题】检查 worldMoveDir 是否有效
            if (float.IsNaN(worldMoveDir.x) || float.IsNaN(worldMoveDir.y) || float.IsNaN(worldMoveDir.z))
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[HybridController] ⚠️ worldMoveDir 包含 NaN 值: {worldMoveDir}");
                }
                StopMovement(); // 停止移动并重置动画
                return;
            }

            // 【修复 NaN 问题】如果方向为零向量，停止移动
            if (worldMoveDir.sqrMagnitude < 0.0001f)
            {
                StopMovement();
                return;
            }

            // 确保方向已归一化
            Vector3 normalizedDir = worldMoveDir.normalized;
            if (float.IsNaN(normalizedDir.x) || float.IsNaN(normalizedDir.y) || float.IsNaN(normalizedDir.z))
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[HybridController] ⚠️ 归一化后的方向包含 NaN 值: {normalizedDir}");
                }
                StopMovement();
                return;
            }

            // 1. 物理驱动 (Physics)
            // 根据 Rigidbody 模式选择不同的移动方式
            if (m_MainRigidbody.isKinematic)
            {
                // Kinematic 模式：使用 MovePosition
                Vector3 currentPos = m_MainRigidbody.position;
                Vector3 moveDelta = normalizedDir * speed * Time.fixedDeltaTime;
                Vector3 newPos = currentPos + moveDelta;
                
                // 【修复 NaN 问题】验证位置值
                if (float.IsNaN(newPos.x) || float.IsNaN(newPos.y) || float.IsNaN(newPos.z))
                {
                    if (m_EnableDebugLog)
                    {
                        Debug.LogWarning($"[HybridController] ⚠️ 计算后的位置包含 NaN 值: {newPos}");
                    }
                    StopMovement();
                    return;
                }
                
                m_MainRigidbody.MovePosition(newPos);
            }
            else
            {
                // Dynamic 模式：使用 velocity
                Vector3 currentVel = m_MainRigidbody.velocity;
                Vector3 targetVel = normalizedDir * speed;

                // 使用 Lerp 增加一点惯性，防止瞬时启停造成的物理抖动
                // 注意：这里使用 Time.fixedDeltaTime 是因为 Rigidbody 在 FixedUpdate 中更新
                float lerpFactor = Mathf.Clamp01(Time.fixedDeltaTime * 10f);
                Vector3 newVel = Vector3.Lerp(currentVel, targetVel, lerpFactor);
                newVel.y = currentVel.y; // 保持垂直速度（重力）

                // 【修复 NaN 问题】验证速度值
                if (float.IsNaN(newVel.x) || float.IsNaN(newVel.y) || float.IsNaN(newVel.z))
                {
                    if (m_EnableDebugLog)
                    {
                        Debug.LogWarning($"[HybridController] ⚠️ 计算后的速度包含 NaN 值: {newVel}");
                    }
                    StopMovement();
                    return;
                }

                m_MainRigidbody.velocity = newVel;
            }

            // 2. 转向逻辑 (Rotation) - 优先级最高
            // 【核心原则】所有移动行为都要面向敌人，移动动画本身只支持随时面朝敌人的移动
            // 移动方向（normalizedDir）和角色朝向（transform.forward）是两个独立的概念：
            // - 移动方向决定角色往哪里移动（例如：侧移时，移动方向是侧向）
            // - 角色朝向决定角色面向哪里（必须始终面向敌人）
            // 例如：侧移时，角色面向敌人，但移动方向是侧向
            // 【重要】必须先面向敌人，再计算动画参数，因为动画参数是基于角色朝向的本地坐标
            if (m_TargetOpponent != null)
            {
                Vector3 lookDir = (m_TargetOpponent.position - transform.position);
                lookDir.y = 0;
                if (lookDir.sqrMagnitude > 0.01f) // 使用 sqrMagnitude 更高效
                {
                    lookDir.Normalize();
                    if (!float.IsNaN(lookDir.x) && !float.IsNaN(lookDir.y) && !float.IsNaN(lookDir.z))
                    {
                        // 计算当前朝向与敌人方向的夹角
                        float angle = Vector3.Angle(transform.forward, lookDir);
                        
                        // 【强化】角度偏差超过容忍值时立即旋转，确保角色始终面向敌人
                        // 如果角度偏差较大（> 30度），使用更快的旋转速度
                        if (angle > c_FaceOpponentAngleTolerance)
                        {
                            Quaternion targetRot = Quaternion.LookRotation(lookDir);
                            
                            // 根据角度偏差调整旋转速度：偏差越大，旋转越快
                            float adjustedRotationSpeed = rotationSpeed;
                            if (angle > 45f)
                            {
                                // 角度偏差很大时，使用2倍旋转速度
                                adjustedRotationSpeed = rotationSpeed * 2f;
                            }
                            else if (angle > 30f)
                            {
                                // 角度偏差较大时，使用1.5倍旋转速度
                                adjustedRotationSpeed = rotationSpeed * 1.5f;
                            }
                            
                            // 使用 MoveRotation 配合物理更新
                            float rotationStep = adjustedRotationSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime;
                            m_MainRigidbody.MoveRotation(Quaternion.RotateTowards(m_MainRigidbody.rotation, targetRot, rotationStep));
                            
                            // 可选：调试日志（仅在角度偏差较大时记录，避免日志过多）
                            if (m_EnableDebugLog && angle > 30f)
                            {
                                Debug.Log($"[HybridController] 🔄 调整角色朝向面向敌人 - 当前角度偏差: {angle:F1}度, 容忍值: {c_FaceOpponentAngleTolerance}度, 旋转速度: {adjustedRotationSpeed:F1}度/秒");
                            }
                        }
                    }
                }
            }

            // 3. 动画驱动 (Animation)
            // 【下半身动画】将移动动画播放在下半身层，上半身保持Base Layer的当前状态
            // 将世界移动向量转换为角色的本地向量 (Local Space)
            // 例如：世界向左，角色面向前 -> 本地为 (-1, 0)
            Vector3 localDir = transform.InverseTransformDirection(normalizedDir);
            
            // 【修复 NaN 问题】验证转换后的本地方向
            if (float.IsNaN(localDir.x) || float.IsNaN(localDir.y) || float.IsNaN(localDir.z))
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[HybridController] ⚠️ 转换后的本地方向包含 NaN 值: {localDir}, worldMoveDir: {normalizedDir}");
                }
                // 重置动画参数为 0（在下半身层）
                ResetLowerBodyAnimationParameters();
                return;
            }

            // 【下半身动画】确保下半身层存在且激活
            if (HasLowerBodyLayer())
            {
                // 设置下半身层的权重为1.0（完全激活）
                m_Animator.SetLayerWeight(c_LowerBodyLayerIndex, 1.0f);
                
                // 【重要】确保下半身层进入Locomotion状态（如果存在）
                // 如果下半身层有"Locomotion"状态，尝试切换到该状态
                // 注意：这需要下半身层的状态机有从Entry到Locomotion的过渡，或者Locomotion是默认状态
                if (m_Animator.HasState(c_LowerBodyLayerIndex, Animator.StringToHash("Locomotion")))
                {
                    // 检查当前是否已经在Locomotion状态
                    AnimatorStateInfo stateInfo = m_Animator.GetCurrentAnimatorStateInfo(c_LowerBodyLayerIndex);
                    if (!stateInfo.IsName("Locomotion"))
                    {
                        // 切换到Locomotion状态（使用很短的过渡时间，避免突兀）
                        m_Animator.CrossFade("Locomotion", 0.1f, c_LowerBodyLayerIndex, 0f);
                        
                        if (m_EnableDebugLog)
                        {
                            Debug.Log("[HybridController] 🎬 下半身层切换到Locomotion状态");
                        }
                    }
                }
                
                // 在下半身层设置动画参数
                // 使用 Damp 平滑动画参数，避免 Blend Tree 切换过快
                // SetFloat 的第三个参数是阻尼时间，第四个参数是 deltaTime
                // 注意：Animator参数是全局的，所有层都能访问，但只有下半身层的状态机会响应这些参数
                if (HasAnimatorParameter("InputX"))
                {
                    m_Animator.SetFloat("InputX", localDir.x, 0.1f, Time.deltaTime);
                }
                if (HasAnimatorParameter("InputY"))
                {
                    m_Animator.SetFloat("InputY", localDir.z, 0.1f, Time.deltaTime);
                }
                
                // 【新增】传递速度参数到Animator（如果存在Speed参数）
                // 速度归一化：将实际速度（米/秒）转换为0-1范围，用于动画混合树的速度控制
                // 假设最大移动速度为3.0m/s，将speed归一化到0-1范围
                float maxMoveSpeed = 3.0f; // 可以根据配置调整
                float normalizedSpeed = Mathf.Clamp01(speed / maxMoveSpeed);
                if (HasAnimatorParameter("Speed"))
                {
                    m_Animator.SetFloat("Speed", normalizedSpeed, 0.1f, Time.deltaTime);
                }
                
                // 调试信息（每60帧打印一次，避免日志过多）
                if (m_EnableDebugLog && Time.frameCount % 60 == 0)
                {
                    AnimatorStateInfo lowerBodyState = m_Animator.GetCurrentAnimatorStateInfo(c_LowerBodyLayerIndex);
                    Debug.Log($"[HybridController] 🦵 下半身层状态 - 名称: {lowerBodyState.IsName("Locomotion")}, " +
                             $"权重: {m_Animator.GetLayerWeight(c_LowerBodyLayerIndex):F2}, " +
                             $"InputX: {localDir.x:F2}, InputY: {localDir.z:F2}");
                }
            }
            else
            {
                // 如果没有下半身层，回退到Base Layer（向后兼容）
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[HybridController] ⚠️ 未找到下半身层，使用Base Layer播放移动动画");
                }
                
                if (HasAnimatorParameter("InputX"))
                {
                    m_Animator.SetFloat("InputX", localDir.x, 0.1f, Time.deltaTime);
                }
                if (HasAnimatorParameter("InputY"))
                {
                    m_Animator.SetFloat("InputY", localDir.z, 0.1f, Time.deltaTime);
                }
                
                float maxMoveSpeed = 3.0f;
                float normalizedSpeed = Mathf.Clamp01(speed / maxMoveSpeed);
                if (HasAnimatorParameter("Speed"))
                {
                    m_Animator.SetFloat("Speed", normalizedSpeed, 0.1f, Time.deltaTime);
                }
            }
        }

        /// <summary>
        /// 停止移动并重置动画
        /// </summary>
        public void StopMovement()
        {
            if (m_MainRigidbody != null)
            {
                // 根据 Rigidbody 模式选择不同的停止方式
                if (m_MainRigidbody.isKinematic)
                {
                    // Kinematic 模式：虽然 MovePosition 会自动处理，但为了确保停止，
                    // 我们可以通过不调用 DriveMovement 来停止移动
                    // 这里只需要确保动画参数被重置即可
                }
                else
                {
                    // Dynamic 模式：只停止水平速度，保持垂直速度（重力）
                    Vector3 currentVel = m_MainRigidbody.velocity;
                    m_MainRigidbody.velocity = new Vector3(0, currentVel.y, 0);
                }
            }

            if (m_Animator != null)
            {
                // 【下半身动画】停止移动时，重置下半身层的动画参数
                if (HasLowerBodyLayer())
                {
                    // 重置下半身层的动画参数
                    ResetLowerBodyAnimationParameters();
                    
                    // 保持下半身层权重为1，但参数为0，让下半身层回到待机状态
                    // 这样上半身可以继续播放当前动画（如攻击、防御等）
                    // 如果下半身层有Idle状态，它会自动过渡到Idle
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log("[HybridController] 🛑 下半身层动画参数已重置，保持层权重为1");
                    }
                }
                else
                {
                    // 如果没有下半身层，在Base Layer重置参数（向后兼容）
                    if (HasAnimatorParameter("InputX"))
                    {
                        m_Animator.SetFloat("InputX", 0f);
                    }
                    if (HasAnimatorParameter("InputY"))
                    {
                        m_Animator.SetFloat("InputY", 0f);
                    }
                    if (HasAnimatorParameter("Speed"))
                    {
                        m_Animator.SetFloat("Speed", 0f);
                    }
                }
            }
            
            if (m_EnableDebugLog)
            {
                Debug.Log("[HybridController] 🛑 停止移动");
            }
        }
        
        /// <summary>
        /// 检查 Animator 是否有指定的参数
        /// </summary>
        /// <param name="paramName">参数名称</param>
        /// <returns>如果参数存在返回 true</returns>
        private bool HasAnimatorParameter(string paramName)
        {
            if (m_Animator == null)
            {
                return false;
            }
            
            // 遍历所有参数检查是否存在
            foreach (AnimatorControllerParameter param in m_Animator.parameters)
            {
                if (param.name == paramName)
                {
                    return true;
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// 检查 Animator 是否有下半身层
        /// </summary>
        /// <returns>如果下半身层存在返回 true</returns>
        private bool HasLowerBodyLayer()
        {
            if (m_Animator == null)
            {
                return false;
            }
            
            // 检查层索引是否存在
            if (m_Animator.layerCount <= c_LowerBodyLayerIndex)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[HybridController] ⚠️ 下半身层不存在 - 当前层数: {m_Animator.layerCount}, 需要层索引: {c_LowerBodyLayerIndex}");
                }
                return false;
            }
            
            // 检查下半身层的权重（如果权重为0，可能被禁用了）
            float layerWeight = m_Animator.GetLayerWeight(c_LowerBodyLayerIndex);
            if (layerWeight <= 0.01f && m_EnableDebugLog)
            {
                Debug.LogWarning($"[HybridController] ⚠️ 下半身层权重为0，正在激活 - 当前权重: {layerWeight}");
            }
            
            return true;
        }
        
        /// <summary>
        /// 重置下半身层的动画参数
        /// </summary>
        private void ResetLowerBodyAnimationParameters()
        {
            if (m_Animator == null)
            {
                return;
            }
            
            // 【取消移动后摇】直接设置动画参数为0，不使用阻尼，立即停止移动动画
            // 注意：这些参数是全局的，但通过在下半身层设置，只影响下半身层
            if (HasAnimatorParameter("InputX"))
            {
                m_Animator.SetFloat("InputX", 0f);
            }
            if (HasAnimatorParameter("InputY"))
            {
                m_Animator.SetFloat("InputY", 0f);
            }
            // 重置速度参数
            if (HasAnimatorParameter("Speed"))
            {
                m_Animator.SetFloat("Speed", 0f);
            }
        }

        /// <summary>
        /// 设置目标对手（用于战术移动时的朝向计算）
        /// </summary>
        /// <param name="target">目标对手 Transform</param>
        public void SetTargetOpponent(Transform target)
        {
            m_TargetOpponent = target;
        }

        /// <summary>
        /// 持续面向目标敌人（用于非移动状态，如IdleState）
        /// 核心原则：角色必须始终面向敌人，角度偏差控制在 ±10 度以内
        /// </summary>
        /// <param name="rotationSpeed">旋转速度（度/秒）</param>
        public void FaceTargetOpponent(float rotationSpeed)
        {
            if (m_TargetOpponent == null || m_MainRigidbody == null)
            {
                return;
            }

            Vector3 lookDir = (m_TargetOpponent.position - transform.position);
            lookDir.y = 0;
            
            if (lookDir.sqrMagnitude < 0.01f)
            {
                return; // 距离太近，不调整
            }

            lookDir.Normalize();
            
            if (float.IsNaN(lookDir.x) || float.IsNaN(lookDir.y) || float.IsNaN(lookDir.z))
            {
                return;
            }

            // 计算当前朝向与敌人方向的夹角
            float angle = Vector3.Angle(transform.forward, lookDir);
            
            // 角度偏差超过容忍值时立即旋转，确保角色始终面向敌人（±10度容忍值）
            if (angle > c_FaceOpponentAngleTolerance)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                
                // 使用 MoveRotation 配合物理更新（如果是 Dynamic Rigidbody）
                // 或者直接使用 transform.rotation（如果是 Kinematic Rigidbody）
                if (m_MainRigidbody.isKinematic)
                {
                    float rotationStep = rotationSpeed * Mathf.Deg2Rad * Time.deltaTime;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationStep);
                }
                else
                {
                    float rotationStep = rotationSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime;
                    m_MainRigidbody.MoveRotation(Quaternion.RotateTowards(m_MainRigidbody.rotation, targetRot, rotationStep));
                }
            }
        }

        #endregion

        #region Editor Validation

        #if UNITY_EDITOR
        /// <summary>
        /// 编辑器验证（确保组件配置正确）
        /// </summary>
        private void OnValidate()
        {
            // 如果 RagdollAnimator2 未分配，尝试自动查找
            if (m_Ragdoll == null)
            {
                m_Ragdoll = GetComponent<RagdollAnimator2>();
            }
        }
        #endif

        #endregion
    }
}

