using UnityEngine;
using Boxing.Character;
using Boxing.Combat;
using Boxing.Data;
using FIMSpace.FProceduralAnimation;
using ERagdollBoneID = FIMSpace.FProceduralAnimation.ERagdollBoneID;

namespace Boxing.Physics
{
    /// <summary>
    /// Ragdoll 碰撞事件接收器
    /// 
    /// 职责：实现 IRagdollAnimator2Receiver 接口，接收 Ragdoll Animator 2 插件的碰撞事件，
    /// 处理碰撞检测和伤害计算。
    /// 
    /// 这个组件必须挂载在 PlayerCharacterController 或 AICharacterController 上，
    /// 并在 Ragdoll Animator 2 的 Features 中配置 RAF_CollisionEvents，指定此组件作为接收器。
    /// 
    /// 为什么需要这个组件：
    /// - Ragdoll Animator 2 插件运行时动态生成碰撞体，无法预先绑定组件
    /// - 插件通过 IRagdollAnimator2Receiver 接口发送碰撞事件
    /// - 接收器知道"我是谁"（通过角色控制器），可以正确识别攻击者和目标
    /// 
    /// 核心功能：
    /// 1. 物理监听 (Sensor)：接收 Ragdoll Animator 2 插件的碰撞事件
    /// 2. 过滤无效碰撞 (Filter)：自我碰撞防护、阈值筛选
    /// 3. 动态计算 (Calculator)：基于冲量大小，线性计算出伤害值和硬直时间
    /// 4. 伤害委托 (Delegate)：将计算好的数据打包成 HitResult，并调用受害者的 DamageHandler.ApplyHit()
    /// </summary>
    public class RagdollCollisionReceiver : MonoBehaviour, IRagdollAnimator2Receiver
    {
        #region Private Fields

        [Header("配置")]
        [Tooltip("碰撞评估配置（包含阈值和转换系数）")]
        [SerializeField] private DynamicCollisionEvaluatorConfigSO m_Config;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;

        /// <summary>
        /// 角色控制器引用（用于获取 CharacterBase）
        /// </summary>
        private PlayerCharacterController m_PlayerController;

        /// <summary>
        /// AI 角色控制器引用（如果这是 AI 角色）
        /// </summary>
        private AICharacterController m_AIController;

        /// <summary>
        /// 自身的逻辑根节点，用于识别"我是谁"
        /// </summary>
        private CharacterBase m_SelfCharacter;

        /// <summary>
        /// 伤害处理器实例（用于应用伤害）
        /// </summary>
        private DamageHandler m_DamageHandler;
        
        /// <summary>
        /// HybridAnimationPhysicsController 引用（用于检查是否在攻击中，以及控制 MusclesPower）
        /// </summary>
        private HybridAnimationPhysicsController m_HybridController;
        
        /// <summary>
        /// 物理逃逸协程引用（用于防止重复启动）
        /// </summary>
        private Coroutine m_TemporaryLimpCoroutine;

        #endregion
        
        #region Constants
        
        /// <summary>
        /// 物理逃逸的冲量阈值（超过此值触发临时卸力，防止过硬的手臂打到墙壁导致角色反弹飞出）
        /// </summary>
        private const float c_PhysicalEscapeImpulseThreshold = 20f;
        
        /// <summary>
        /// 临时卸力的 MusclesPower 值（模拟受阻卸力）
        /// </summary>
        private const float c_TemporaryLimpMusclesPower = 0.1f;
        
        /// <summary>
        /// 临时卸力持续时间（秒）
        /// </summary>
        private const float c_TemporaryLimpDuration = 0.2f;
        
        /// <summary>
        /// Idle 状态的 MusclesPower（用于恢复）
        /// </summary>
        private const float c_IdleMusclesPower = 0.3f;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // 不在这里初始化，因为角色控制器可能还没有创建 CharacterBase
            // 延迟到 Start() 中初始化，确保所有组件的 Awake() 都已执行
        }

        private void Start()
        {
            Initialize();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// 初始化组件
        /// </summary>
        private void Initialize()
        {
            // 1. 检查配置
            if (m_Config == null)
            {
                Debug.LogError($"[RagdollCollisionReceiver] ❌ 未配置 DynamicCollisionEvaluatorConfigSO！组件: {gameObject.name}");
                enabled = false;
                return;
            }

            // 2. 获取角色控制器（优先查找 Player，然后是 AI）
            m_PlayerController = GetComponent<PlayerCharacterController>();
            if (m_PlayerController == null)
            {
                m_AIController = GetComponent<AICharacterController>();
            }

            if (m_PlayerController == null && m_AIController == null)
            {
                Debug.LogError($"[RagdollCollisionReceiver] ❌ 未找到 PlayerCharacterController 或 AICharacterController！组件: {gameObject.name}");
                enabled = false;
                return;
            }

            // 3. 获取 CharacterBase
            m_SelfCharacter = m_PlayerController != null ? m_PlayerController.Character : m_AIController.Character;
            if (m_SelfCharacter == null)
            {
                Debug.LogError($"[RagdollCollisionReceiver] ❌ 未找到 CharacterBase！组件: {gameObject.name}");
                enabled = false;
                return;
            }
            
            // 3.5. 获取 HybridAnimationPhysicsController（用于物理逃逸逻辑）
            if (m_PlayerController != null)
            {
                m_HybridController = m_PlayerController.HybridController;
            }
            else if (m_AIController != null)
            {
                m_HybridController = m_AIController.HybridController;
            }
            
            if (m_HybridController == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[RagdollCollisionReceiver] ⚠️ 未找到 HybridAnimationPhysicsController，物理逃逸功能将不可用");
                }
            }

            // 4. 获取伤害处理器（从 CharacterBase）
            // 【修复】使用 CharacterBase.DamageHandler 而不是创建新实例
            // 这样可以确保所有伤害处理都通过同一个 DamageHandler 实例，保持架构一致性
            if (m_SelfCharacter != null && m_SelfCharacter.DamageHandler != null)
            {
                m_DamageHandler = m_SelfCharacter.DamageHandler;
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[RagdollCollisionReceiver] ✅ 已获取 DamageHandler 引用");
                }
            }
            else
            {
                Debug.LogError($"[RagdollCollisionReceiver] ❌ 未找到 DamageHandler！组件: {gameObject.name}");
                enabled = false;
                return;
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[RagdollCollisionReceiver] ✅ 初始化完成 - 组件: {gameObject.name}, 角色: {m_SelfCharacter.Name}");
            }
        }

        #endregion

        #region IRagdollAnimator2Receiver Implementation

        /// <summary>
        /// Ragdoll Animator 2 碰撞事件回调
        /// 当插件的骨骼发生碰撞时，会调用此方法
        /// </summary>
        /// <param name="hitted">被碰撞的骨骼处理器（包含骨骼信息）</param>
        /// <param name="mainCollision">Unity 碰撞信息</param>
        public void RagdollAnimator2_OnCollisionEnterEvent(RA2BoneCollisionHandler hitted, Collision mainCollision)
        {
            if (m_SelfCharacter == null || m_DamageHandler == null || m_Config == null)
            {
                return;
            }

            if (mainCollision == null || mainCollision.gameObject == null)
            {
                return;
            }

            // 0. 【地面过滤】过滤地面碰撞（名称包含 "Ground", "Floor", "Plane" 等）
            // 必须在记录日志之前过滤，避免刷屏
            string collisionName = mainCollision.gameObject.name.ToLower();
            if (collisionName.Contains("ground") || collisionName.Contains("floor") || 
                collisionName.Contains("plane") || collisionName.Contains("terrain") ||
                collisionName == "plane") // 直接匹配 "Plane"
            {
                // 静默忽略地面碰撞，不输出日志（避免刷屏）
                return;
            }

            // 1. 【安全防线】自我碰撞检查（必须在 GetTargetCharacter 之前检查）
            // 通过 Ragdoll Handler 检查是否是自我碰撞（更可靠）
            if (m_PlayerController != null && m_PlayerController.HybridController != null && 
                m_PlayerController.HybridController.Ragdoll != null)
            {
                var handler = m_PlayerController.HybridController.Ragdoll.Handler;
                // 检查碰撞体是否是自己的骨骼
                if (handler.ContainsBoneTransform(mainCollision.gameObject.transform) || 
                    handler.ContainsPhysicalBoneTransform(mainCollision.gameObject.transform))
                {
                    // 静默忽略自我碰撞，不输出日志（自我碰撞很频繁）
                    return;
                }
            }
            else if (m_AIController != null && m_AIController.HybridController != null && 
                     m_AIController.HybridController.Ragdoll != null)
            {
                var handler = m_AIController.HybridController.Ragdoll.Handler;
                // 检查碰撞体是否是自己的骨骼
                if (handler.ContainsBoneTransform(mainCollision.gameObject.transform) || 
                    handler.ContainsPhysicalBoneTransform(mainCollision.gameObject.transform))
                {
                    // 静默忽略自我碰撞，不输出日志（自我碰撞很频繁）
                    return;
                }
            }
            
            // 2. 获取目标角色（用于后续判断）
            CharacterBase targetCharacter = GetTargetCharacter(mainCollision);
            
            // 3. 【物理获取】获取碰撞冲量 (Impulse) - 提前获取，用于物理逃逸判断
            // collision.impulse.magnitude 代表了撞击的"猛烈程度"
            float impulseMagnitude = mainCollision.impulse.magnitude;
            Vector3 impulseDirection = mainCollision.impulse.normalized;
            
            // 3.5. 【物理逃逸】检查是否在攻击中遇到强阻挡（防止过硬的手臂打到墙壁导致角色反弹飞出）
            if (m_HybridController != null && m_HybridController.IsActionActive && impulseMagnitude > c_PhysicalEscapeImpulseThreshold)
            {
                // 判断是否是环境碰撞（非角色碰撞）
                if (targetCharacter == null)
                {
                    // 这是环境碰撞（墙壁、地面等），启动物理逃逸
                    StartTemporaryLimpRoutine();
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log($"[RagdollCollisionReceiver] 🛡️ 物理逃逸触发 - 攻击中遇到强阻挡（冲量: {impulseMagnitude:F1}），临时降低 MusclesPower");
                    }
                    
                    // 环境碰撞不继续处理伤害逻辑
                    return;
                }
            }
            
            if (targetCharacter == null)
            {
                // 撞到墙、地，或者没找到角色组件 -> 忽略
                // 不输出日志，避免刷屏（环境碰撞很常见）
                return;
            }

            // 如果撞到的人是我自己 -> 忽略（防止自残）
            // 这是关键：防止自我碰撞导致自残
            // 注意：这个检查是双重保险，因为上面已经通过 Handler 检查过了
            if (targetCharacter == m_SelfCharacter)
            {
                // 静默忽略自我碰撞，不输出日志（自我碰撞很频繁）
                return;
            }

            // 4. 【攻击性判定】基于速度投影判断谁是攻击者
            // 核心逻辑：谁的速度分量在碰撞法线方向上更大，谁就是攻击者
            // 这是防止双向碰撞导致双方都受伤的关键机制
            
            // 2.1 获取碰撞法线（从对方指向自己）
            Vector3 hitNormal = mainCollision.contacts.Length > 0 
                ? mainCollision.contacts[0].normal 
                : (hitted.PhysicalBone.position - mainCollision.gameObject.transform.position).normalized;
            
            // 2.2 获取自身 Rigidbody 的速度
            Vector3 selfVelocity = Vector3.zero;
            Rigidbody selfRigidbody = hitted.PhysicalBone.GetComponent<Rigidbody>();
            if (selfRigidbody != null)
            {
                // 使用 velocity 属性（所有 Unity 版本都支持）
                selfVelocity = selfRigidbody.velocity;
            }
            
            // 2.3 获取对方 Rigidbody 的速度
            Vector3 otherVelocity = Vector3.zero;
            Rigidbody otherRigidbody = mainCollision.rigidbody;
            if (otherRigidbody != null)
            {
                // 使用 velocity 属性（所有 Unity 版本都支持）
                otherVelocity = otherRigidbody.velocity;
            }
            
            // 2.4 计算速度在碰撞法线上的投影
            // Unity 的 collision.contacts[0].normal 是从碰撞点指向第一个碰撞体的表面法线
            // 为了判断攻击性，我们需要计算速度在"从对方指向自己"方向上的投影
            // 使用相对位置向量作为方向参考
            Vector3 directionToOther = (mainCollision.gameObject.transform.position - hitted.PhysicalBone.position).normalized;
            
            // 计算自身速度在"冲向对方"方向上的投影
            // 如果投影为正，说明我在冲向对方（我是攻击者）
            float selfContribution = Vector3.Dot(selfVelocity, directionToOther);
            
            // 计算对方速度在"冲向我"方向上的投影（方向相反）
            // 如果投影为正，说明对方在冲向我（对方是攻击者）
            float otherContribution = Vector3.Dot(otherVelocity, -directionToOther);
            
            // 2.5 攻击性判定：只有当我的"进攻分量"显著大于对方时，我才造成伤害
            // 使用配置中的容错阈值，防止轻微擦碰也判定为攻击
            float attackThreshold = m_Config.AttackThreshold;
            if (selfContribution <= otherContribution + attackThreshold)
            {
                // 我是被攻击者，或者双方势均力敌
                // 静默忽略，不造成伤害（避免双向碰撞导致双方都受伤）
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[RagdollCollisionReceiver] 🛡️ 被动受击，忽略 - " +
                             $"自身速度投影: {selfContribution:F2}, 对方速度投影: {otherContribution:F2}");
                }
                return;
            }
            
            // 5. 【阈值过滤】太轻的碰撞忽略
            if (impulseMagnitude < m_Config.MinImpulseThreshold)
            {
                // 静默忽略冲量过小的碰撞，不输出日志（避免刷屏）
                // 注意：到达这里的碰撞已经是不同角色之间的碰撞，但冲量太小，不值得记录
                return;
            }

            // 6. 【数值计算】动态计算伤害与硬直
            // 基础伤害 = 冲量 × 系数（例如 0.3）
            float physicalDamage = impulseMagnitude * m_Config.ImpulseToDamageFactor;
            
            // 【新增】应用动作配置的伤害倍率
            float finalBaseDamage = physicalDamage;
            if (m_HybridController != null && m_HybridController.IsActionActive)
            {
                var currentActionConfig = m_HybridController.CurrentAction;
                if (currentActionConfig != null && currentActionConfig.DamageMultiplier > 0f)
                {
                    finalBaseDamage = physicalDamage * currentActionConfig.DamageMultiplier;
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log($"[RagdollCollisionReceiver] 💥 应用伤害倍率: " +
                                 $"物理伤害 {physicalDamage:F2} × 倍率 {currentActionConfig.DamageMultiplier:F2} = {finalBaseDamage:F2}");
                    }
                }
            }

            // 硬直 = 伤害转换，并限制在配置的 Min/Max 范围内（使用应用倍率后的伤害）
            float stunDuration = Mathf.Clamp(
                finalBaseDamage * m_Config.DamageToStunFactor,
                m_Config.MinStunDuration,
                m_Config.MaxStunDuration
            );

            // 7. 【逻辑委托】生成结果并发送给受害者
            if (finalBaseDamage > 0 && m_DamageHandler != null)
            {
                // 获取碰撞点位置（用于特效和音效）
                Vector3 hitPosition = mainCollision.contacts.Length > 0 
                    ? mainCollision.contacts[0].point 
                    : hitted.PhysicalBone.position;

                // 【部位识别】获取受击部位（从 hitted 获取骨骼ID）
                ERagdollBoneID hitBodyPart = ERagdollBoneID.Unknown;
                if (hitted != null)
                {
                    // 方式1：直接从 BodyBoneID 获取（推荐）
                    hitBodyPart = hitted.BodyBoneID;
                    
                    // 方式2：如果 BodyBoneID 为 Unknown，尝试从 BoneSettings 获取
                    if (hitBodyPart == ERagdollBoneID.Unknown && hitted.BoneSettings != null)
                    {
                        hitBodyPart = hitted.BoneSettings.BoneID;
                    }
                    
                    // 方式3：如果前两种方式都失败，尝试从 ParentChain 获取（处理脚部等附属骨骼）
                    // 例如：撞到 Foot -> 归属 Leg Chain -> 获取 Leg 的 ID
                    if (hitBodyPart == ERagdollBoneID.Unknown && hitted.ParentChain != null && 
                        hitted.ParentChain.BoneSetups != null && hitted.ParentChain.BoneSetups.Count > 0)
                    {
                        hitBodyPart = hitted.ParentChain.BoneSetups[0].BoneID;
                    }
                }

                // 打包命中数据
                HitResult hitResult = new HitResult
                {
                    Attacker = m_SelfCharacter,        // 凶手
                    Target = targetCharacter,          // 受害者
                    BaseDamage = finalBaseDamage,      // 应用倍率后的伤害
                    StunDuration = stunDuration,        // 计算出的硬直
                    Impulse = impulseMagnitude,        // 原始物理冲量大小
                    HitDirection = impulseDirection,   // 冲量方向（用于 Ragdoll 物理反馈）
                    HitPosition = hitPosition,          // 碰撞点位置
                    HitBodyPart = hitBodyPart           // 受击部位
                };

                // [关键步骤] 调用受害者的逻辑层处理伤害
                // Receiver 只负责"发现"，DamageHandler 负责"裁决"
                m_DamageHandler.ApplyHit(targetCharacter, hitResult);

                if (m_EnableDebugLog)
                {
                    string attackerName = m_SelfCharacter != null ? m_SelfCharacter.Name : "Unknown";
                    string targetName = targetCharacter != null ? targetCharacter.Name : "Unknown";
                    string bodyPartInfo = hitBodyPart != ERagdollBoneID.Unknown ? $", 部位: {hitBodyPart}" : "";
                    Debug.Log($"[RagdollCollisionReceiver] 💥 命中! {attackerName} → {targetName}, " +
                             $"骨骼: {hitted.PhysicalBone.name}{bodyPartInfo}, " +
                             $"冲量: {impulseMagnitude:F1} → 伤害: {finalBaseDamage:F1}, 硬直: {stunDuration:F2}秒");
                }
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 获取目标角色的 CharacterBase
        /// 从碰撞对象中查找 PlayerCharacterController 或 AICharacterController
        /// 
        /// 注意：Ragdoll Animator 2 插件运行时生成的碰撞体（dummy bones）可能不在角色控制器的直接层级下，
        /// 需要通过多种方式查找。
        /// </summary>
        /// <param name="collision">碰撞信息</param>
        /// <returns>目标角色的 CharacterBase，如果未找到则返回 null</returns>
        private CharacterBase GetTargetCharacter(Collision collision)
        {
            if (collision == null || collision.gameObject == null)
            {
                return null;
            }

            GameObject collisionObject = collision.gameObject;

            // 方式1：直接在碰撞对象上查找
            var playerController = collisionObject.GetComponent<PlayerCharacterController>();
            if (playerController != null)
            {
                return playerController.Character;
            }

            var aiController = collisionObject.GetComponent<AICharacterController>();
            if (aiController != null)
            {
                return aiController.Character;
            }

            // 方式2：在父级中查找（适用于标准层级结构）
            playerController = collisionObject.GetComponentInParent<PlayerCharacterController>();
            if (playerController != null)
            {
                return playerController.Character;
            }

            aiController = collisionObject.GetComponentInParent<AICharacterController>();
            if (aiController != null)
            {
                return aiController.Character;
            }

            // 方式3：通过 Ragdoll Animator 2 查找（适用于插件生成的 dummy bones）
            // 查找场景中所有角色控制器，检查它们的 Ragdoll Handler 是否包含这个碰撞体
            PlayerCharacterController[] allPlayerControllers = Object.FindObjectsByType<PlayerCharacterController>(FindObjectsSortMode.None);
            foreach (var controller in allPlayerControllers)
            {
                if (controller.HybridController != null && controller.HybridController.Ragdoll != null)
                {
                    var handler = controller.HybridController.Ragdoll.Handler;
                    // 检查碰撞体是否是此角色的 ragdoll 骨骼
                    if (handler.ContainsBoneTransform(collisionObject.transform) || 
                        handler.ContainsPhysicalBoneTransform(collisionObject.transform))
                    {
                        return controller.Character;
                    }
                }
            }

            AICharacterController[] allAIControllers = Object.FindObjectsByType<AICharacterController>(FindObjectsSortMode.None);
            foreach (var controller in allAIControllers)
            {
                if (controller.HybridController != null && controller.HybridController.Ragdoll != null)
                {
                    var handler = controller.HybridController.Ragdoll.Handler;
                    // 检查碰撞体是否是此角色的 ragdoll 骨骼
                    if (handler.ContainsBoneTransform(collisionObject.transform) || 
                        handler.ContainsPhysicalBoneTransform(collisionObject.transform))
                    {
                        return controller.Character;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 获取 GameObject 的完整路径（用于调试）
        /// </summary>
        private string GetGameObjectPath(Transform transform)
        {
            if (transform == null) return "null";
            if (transform.parent == null) return transform.name;
            return GetGameObjectPath(transform.parent) + "/" + transform.name;
        }
        
        /// <summary>
        /// 启动临时卸力协程（物理逃逸）
        /// 当攻击中遇到强阻挡时，瞬间将 MusclesPower 降为 c_TemporaryLimpMusclesPower 并持续 c_TemporaryLimpDuration 秒，模拟受阻卸力
        /// </summary>
        private void StartTemporaryLimpRoutine()
        {
            if (m_HybridController == null || m_HybridController.Ragdoll == null)
            {
                return;
            }
            
            // 如果协程已在运行，先停止
            if (m_TemporaryLimpCoroutine != null)
            {
                StopCoroutine(m_TemporaryLimpCoroutine);
            }
            
            // 启动新的协程
            m_TemporaryLimpCoroutine = StartCoroutine(TemporaryLimpRoutine());
        }
        
        /// <summary>
        /// 临时卸力协程
        /// </summary>
        private System.Collections.IEnumerator TemporaryLimpRoutine()
        {
            if (m_HybridController == null || m_HybridController.Ragdoll == null)
            {
                yield break;
            }
            
            var ragdoll = m_HybridController.Ragdoll;
            var handler = ragdoll.Handler;
            
            // 保存原始 MusclesPower
            float originalPower = handler.MusclesPower;
            
            // 瞬间降低到临时卸力值（模拟受阻卸力）
            handler.MusclesPower = c_TemporaryLimpMusclesPower;
            handler.User_UpdateJointsPlayParameters(false);
            
            if (m_EnableDebugLog)
            {
                Debug.Log($"[RagdollCollisionReceiver] 💪 临时卸力 - MusclesPower: {originalPower:F3} → {c_TemporaryLimpMusclesPower}");
            }
            
            // 持续指定时间
            yield return new WaitForSeconds(c_TemporaryLimpDuration);
            
            // 恢复原始值（如果动作仍在执行，会在 Update 中被覆盖；如果已结束，则保持 Idle 值）
            if (m_HybridController != null && ragdoll != null)
            {
                // 如果动作仍在执行，不恢复（让 Update 中的逻辑接管）
                if (!m_HybridController.IsActionActive)
                {
                    handler.MusclesPower = c_IdleMusclesPower; // Idle 状态
                    handler.User_UpdateJointsPlayParameters(false);
                    
                    if (m_EnableDebugLog)
                    {
                        Debug.Log($"[RagdollCollisionReceiver] 💪 临时卸力结束 - MusclesPower 恢复为 {c_IdleMusclesPower}");
                    }
                }
            }
            
            m_TemporaryLimpCoroutine = null;
        }

        #endregion

        #region Editor Validation

        #if UNITY_EDITOR
        /// <summary>
        /// 编辑器验证（确保组件配置正确）
        /// </summary>
        private void OnValidate()
        {
            // 检查是否配置了 Config
            if (m_Config == null)
            {
                Debug.LogWarning($"[RagdollCollisionReceiver] ⚠️ 未配置 DynamicCollisionEvaluatorConfigSO！组件: {gameObject.name}");
            }

            // 检查是否有角色控制器
            if (GetComponent<PlayerCharacterController>() == null && GetComponent<AICharacterController>() == null)
            {
                Debug.LogWarning($"[RagdollCollisionReceiver] ⚠️ 未找到 PlayerCharacterController 或 AICharacterController！" +
                               $"组件: {gameObject.name}。此组件必须挂载在角色控制器上。");
            }
        }
        #endif

        #endregion
    }
}

