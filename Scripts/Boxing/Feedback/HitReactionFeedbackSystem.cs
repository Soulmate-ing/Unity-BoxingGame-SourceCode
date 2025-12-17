using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Boxing.Events;
using Boxing.Character;
using Boxing.Physics;
using Boxing.Combat;
using FIMSpace.FProceduralAnimation;
using ERagdollBoneID = FIMSpace.FProceduralAnimation.ERagdollBoneID;
using ERagdollChainType = FIMSpace.FProceduralAnimation.ERagdollChainType;

namespace Boxing.Feedback
{
    /// <summary>
    /// 受击反馈系统 - 局部物理卸力方案
    /// 
    /// 职责：监听受击事件并实现局部物理卸力效果，通过降低受击部位的 MusclesForce 来让该部位自然地被攻击冲量推歪。
    /// 
    /// 核心原理：
    /// - 平时：全身 MusclesForce = 1.0（硬直，完全匹配动画）
    /// - 受击瞬间：找到受击部位对应的骨骼链，将其 MusclesForce 瞬间降至极低（如 0.05-0.6，根据部位而定）
    /// - 物理表现：由于失去了肌肉支撑，该部位会被攻击者的冲量猛烈撞歪
    /// - 由于身体其他部位依然是硬的（1.0），角色下盘稳固，不会倒地
    /// 
    /// 设计理念：
    /// - 做减法：不施加额外的力，而是瞬间移除特定部位的抵抗力
    /// - 让敌人攻击的动能自然地推歪该部位
    /// - 实现拳拳到肉、打击感真实且夸张的效果
    /// </summary>
    public class HitReactionFeedbackSystem : MonoBehaviour
    {
        #region Private Fields

        [Header("核心引用")]
        [Tooltip("混合动画物理控制器（用于获取 Ragdoll Handler）")]
        [SerializeField] private HybridAnimationPhysicsController m_HybridController;

        [Header("卸力参数")]
        [Tooltip("最小冲量阈值：低于此值的冲量不施加物理反馈")]
        [SerializeField] private float m_ForceThreshold = 10.0f;

        [Tooltip("卸力持续时间（秒）：身体变软的时间")]
        [SerializeField] private float m_RelaxDuration = 0.1f;

        [Tooltip("回弹时间（秒）：肌肉紧绷复原的时间")]
        [SerializeField] private float m_RecoverDuration = 0.25f;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;

        /// <summary>
        /// 角色引用（用于验证事件目标）
        /// </summary>
        private CharacterBase m_Character;

        /// <summary>
        /// 活跃的协程字典：跟踪每个链条的卸力协程，防止连续受击时状态冲突
        /// </summary>
        private Dictionary<ERagdollChainType, Coroutine> m_ActiveRoutines = new Dictionary<ERagdollChainType, Coroutine>();

        #endregion

        #region Constants

        /// <summary>
        /// 手臂最小倍率（极软，可以让手臂被打得像鞭子一样甩出去）
        /// </summary>
        private const float c_ArmMinMultiplier = 0.05f;

        /// <summary>
        /// 头部最小倍率（保留支撑，防止断头现象）
        /// </summary>
        private const float c_HeadMinMultiplier = 0.2f;

        /// <summary>
        /// 躯干最小倍率（必须硬一点，否则会跪下）
        /// </summary>
        private const float c_CoreMinMultiplier = 0.6f;

        /// <summary>
        /// 腿部最小倍率（建议不处理，或保持高倍率）
        /// </summary>
        private const float c_LegMinMultiplier = 0.8f;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // 不在这里初始化，因为角色控制器可能还没有创建 CharacterBase
        }

        private void Start()
        {
            Initialize();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<HitEvent>(OnHitReceived);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HitEvent>(OnHitReceived);
        }

        #endregion

        #region Initialization

        /// <summary>
        /// 初始化组件
        /// </summary>
        private void Initialize()
        {
            // 1. 自动查找 HybridController（如果未分配）
            if (m_HybridController == null)
            {
                m_HybridController = GetComponent<HybridAnimationPhysicsController>();
                if (m_HybridController == null)
                {
                    Debug.LogWarning($"[HitReactionFeedbackSystem] ⚠️ 未找到 HybridAnimationPhysicsController 组件！组件: {gameObject.name}");
                }
            }

            // 2. 获取角色引用（通过 PlayerCharacterController 或 AICharacterController）
            var playerController = GetComponent<PlayerCharacterController>();
            if (playerController != null)
            {
                m_Character = playerController.Character;
            }
            else
            {
                var aiController = GetComponent<AICharacterController>();
                if (aiController != null)
                {
                    m_Character = aiController.Character;
                }
            }

            if (m_Character == null)
            {
                Debug.LogWarning($"[HitReactionFeedbackSystem] ⚠️ 未找到角色引用！组件: {gameObject.name}");
            }

            if (m_EnableDebugLog && m_HybridController != null && m_Character != null)
            {
                Debug.Log($"[HitReactionFeedbackSystem] ✅ 初始化完成 - 组件: {gameObject.name}, 角色: {m_Character.Name}");
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// 受击事件处理器
        /// </summary>
        /// <param name="hitEvent">受击事件</param>
        private void OnHitReceived(HitEvent hitEvent)
        {
            // 1. 过滤：只处理属于当前角色的事件
            if (hitEvent == null || hitEvent.Target != m_Character)
            {
                return;
            }

            // 2. 过滤：检查组件是否已初始化
            if (m_HybridController == null || m_HybridController.Ragdoll == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[HitReactionFeedbackSystem] ⚠️ HybridController 或 Ragdoll 未初始化，无法执行物理反馈");
                }
                return;
            }

            // 3. 过滤：检查 HitResult 是否存在
            if (hitEvent.HitResult == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[HitReactionFeedbackSystem] ⚠️ HitEvent.HitResult 为空，无法执行物理反馈");
                }
                return;
            }

            // 4. 过滤：检查冲量是否达到阈值
            if (hitEvent.HitResult.Impulse < m_ForceThreshold)
            {
                return;
            }

            // 5. 执行局部卸力
            ApplyLocalRelaxation(hitEvent.HitResult);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 应用局部物理卸力
        /// </summary>
        /// <param name="hitResult">命中结果</param>
        private void ApplyLocalRelaxation(HitResult hitResult)
        {
            if (hitResult == null || m_HybridController == null || m_HybridController.Ragdoll == null)
            {
                return;
            }

            var handler = m_HybridController.Ragdoll.Handler;

            // 1. 找到受击的骨骼链类型
            ERagdollChainType targetChainType = MapBodyPartToChain(hitResult.HitBodyPart);
            if (targetChainType == ERagdollChainType.Unknown)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[HitReactionFeedbackSystem] ⚠️ 无法映射受击部位 {hitResult.HitBodyPart} 到骨骼链类型");
                }
                return;
            }

            // 2. 获取链条实例
            var chain = handler.GetChain(targetChainType);
            if (chain == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[HitReactionFeedbackSystem] ⚠️ 无法获取骨骼链 {targetChainType}");
                }
                return;
            }

            // 3. 决定"软度"（不同部位不能一样软）
            float minMultiplier = c_ArmMinMultiplier; // 默认极软（手臂/腿）
            
            // 注意：ERagdollChainType 中没有 Head，头部通常属于 Core 链
            // 需要先检查头部，再检查 Core，因为头部和躯干都需要特殊处理
            if (hitResult.HitBodyPart == ERagdollBoneID.Head || hitResult.HitBodyPart == ERagdollBoneID.Neck)
            {
                // 头部：保留一点支撑，防止脖子断了
                minMultiplier = c_HeadMinMultiplier;
            }
            else if (targetChainType == ERagdollChainType.Core)
            {
                // 躯干：必须硬一点，否则会跪下
                minMultiplier = c_CoreMinMultiplier;
            }
            else if (targetChainType == ERagdollChainType.LeftLeg || targetChainType == ERagdollChainType.RightLeg)
            {
                // 腿部：建议不处理，或保持高倍率
                minMultiplier = c_LegMinMultiplier;
            }

            // 4. 处理连续受击：如果同一个部位再次受击，停止旧协程
            if (m_ActiveRoutines.ContainsKey(targetChainType) && m_ActiveRoutines[targetChainType] != null)
            {
                StopCoroutine(m_ActiveRoutines[targetChainType]);
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[HitReactionFeedbackSystem] 🔄 停止旧的卸力协程 - 链条: {targetChainType}");
                }
            }

            // 5. 启动新的卸力协程
            m_ActiveRoutines[targetChainType] = StartCoroutine(LocalTwitchRoutine(chain, minMultiplier, m_RelaxDuration, m_RecoverDuration));

            if (m_EnableDebugLog)
            {
                Debug.Log($"[HitReactionFeedbackSystem] 💥 启动局部卸力 - 链条: {targetChainType}, 最小倍率: {minMultiplier:F2}, 冲量: {hitResult.Impulse:F1}");
            }
        }

        /// <summary>
        /// 局部卸力协程：实现瞬间卸力 → 保持软态 → 平滑恢复
        /// </summary>
        /// <param name="chain">目标骨骼链</param>
        /// <param name="minMult">最小倍率（软度）</param>
        /// <param name="stayTime">保持软态的时间</param>
        /// <param name="recoverTime">恢复时间</param>
        private IEnumerator LocalTwitchRoutine(RagdollBonesChain chain, float minMult, float stayTime, float recoverTime)
        {
            if (m_HybridController == null || m_HybridController.Ragdoll == null)
            {
                yield break;
            }

            var handler = m_HybridController.Ragdoll.Handler;

            // 记录原始值（通常是 1.0）
            float originalMult = chain.MusclesForce;

            // --- 阶段 A: 瞬间卸力 (Snap) ---
            chain.MusclesForce = minMult;
            // 【关键修复】立即应用参数，确保修改生效
            handler.User_UpdateJointsPlayParameters(false);

            // 保持软态，让物理惯性飞一会儿
            // 在等待期间，每帧重新应用局部修改，防止被全局更新覆盖
            float stayTimer = 0f;
            while (stayTimer < stayTime)
            {
                stayTimer += Time.deltaTime;
                // 【关键修复】每帧重新应用局部修改，防止被 HybridAnimationPhysicsController.Update() 覆盖
                chain.MusclesForce = minMult;
                handler.User_UpdateJointsPlayParameters(false);
                yield return null;
            }

            // --- 阶段 B: 弹性回正 (Spring back) ---
            float timer = 0f;
            while (timer < recoverTime)
            {
                timer += Time.deltaTime;
                // 使用 Lerp 平滑恢复
                float currentMult = Mathf.Lerp(minMult, originalMult, timer / recoverTime);
                chain.MusclesForce = currentMult;
                // 【关键修复】每帧重新应用局部修改，防止被全局更新覆盖
                handler.User_UpdateJointsPlayParameters(false);
                yield return null;
            }

            // 确保归位
            chain.MusclesForce = originalMult;
            // 【关键修复】最终应用参数，确保恢复完成
            handler.User_UpdateJointsPlayParameters(false);

            // 从字典中移除（协程已完成）
            var chainType = chain.ChainType;
            if (m_ActiveRoutines.ContainsKey(chainType))
            {
                m_ActiveRoutines[chainType] = null;
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[HitReactionFeedbackSystem] ✅ 卸力协程完成 - 链条: {chainType}");
            }
        }

        /// <summary>
        /// 将 ERagdollBoneID 映射到 ERagdollChainType
        /// </summary>
        /// <param name="boneID">骨骼 ID</param>
        /// <returns>骨骼链类型</returns>
        private ERagdollChainType MapBodyPartToChain(ERagdollBoneID boneID)
        {
            switch (boneID)
            {
                // 头部和颈部（属于 Core 链，但需要特殊处理）
                case ERagdollBoneID.Head:
                case ERagdollBoneID.Neck:
                    return ERagdollChainType.Core;

                // 左臂
                case ERagdollBoneID.LeftUpperArm:
                case ERagdollBoneID.LeftLowerArm:
                case ERagdollBoneID.LeftHand:
                case ERagdollBoneID.LeftShoulder:
                    return ERagdollChainType.LeftArm;

                // 右臂
                case ERagdollBoneID.RightUpperArm:
                case ERagdollBoneID.RightLowerArm:
                case ERagdollBoneID.RightHand:
                case ERagdollBoneID.RightShoulder:
                    return ERagdollChainType.RightArm;

                // 左腿
                case ERagdollBoneID.LeftUpperLeg:
                case ERagdollBoneID.LeftLowerLeg:
                case ERagdollBoneID.LeftFoot:
                case ERagdollBoneID.LeftToes:
                    return ERagdollChainType.LeftLeg;

                // 右腿
                case ERagdollBoneID.RightUpperLeg:
                case ERagdollBoneID.RightLowerLeg:
                case ERagdollBoneID.RightFoot:
                case ERagdollBoneID.RightToes:
                    return ERagdollChainType.RightLeg;

                // 躯干
                case ERagdollBoneID.Hips:
                case ERagdollBoneID.Spine:
                case ERagdollBoneID.Chest:
                case ERagdollBoneID.UpperChest:
                    return ERagdollChainType.Core;

                // 未知部位
                case ERagdollBoneID.Unknown:
                default:
                    return ERagdollChainType.Unknown;
            }
        }

        #endregion
    }
}

