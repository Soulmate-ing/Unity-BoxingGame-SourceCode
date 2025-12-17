using UnityEngine;
using System.Collections;
using Boxing.Events;
using Boxing.Character;
using Boxing.Physics;

namespace Boxing.Feedback
{
    /// <summary>
    /// 时间操控系统
    /// 
    /// 职责：管理游戏时间的暂停与变速，负责实现攻击命中时的"顿帧（Hit Stop）"与"慢动作（Slow Motion）"效果。
    /// 
    /// 设计理念：
    /// - 动态顿帧：顿帧时长由实际伤害/冲量大小动态决定，而非固定值
    /// - 公式：FinalDuration = Clamp(Damage × Sensitivity × Multiplier, MinDuration, MaxDuration)
    /// - 与 HitReactionFeedbackSystem 并行工作，共同作用于玩家感官
    /// 
    /// 注意事项：
    /// - Time.timeScale = 0 会导致 FixedUpdate 停止运行（物理引擎暂停）
    /// - AudioSource 默认不受 timeScale 影响，声音会继续播放（这是正确的）
    /// - UI 动画应使用 UnscaledTime，否则 UI 也会卡住
    /// </summary>
    public class TimeDilationSystem : MonoBehaviour
    {
        #region Private Fields

        [Header("动态顿帧配置")]
        [Tooltip("伤害敏感度：每 1 点伤害转换多少秒顿帧 (推荐 0.005 ~ 0.01)")]
        [SerializeField, Range(0.001f, 0.05f)]
        private float m_DamageSensitivity = 0.01f;

        [Tooltip("顿帧上限：防止伤害过高导致卡死 (推荐 0.2秒)")]
        [SerializeField, Range(0.05f, 1.0f)]
        private float m_MaxHitStop = 0.2f;

        [Tooltip("顿帧下限：低于此时间的计算结果将忽略 (推荐 0.02秒)")]
        [SerializeField, Range(0.01f, 0.1f)]
        private float m_MinHitStop = 0.02f;

        [Tooltip("最小物理阈值：冲量小于此值完全不计算顿帧")]
        [SerializeField, Range(0f, 20f)]
        private float m_MinImpulseThreshold = 5.0f;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField]
        private bool m_EnableDebugLog = false;

        /// <summary>
        /// 防止协程冲突的锁
        /// 在乱战中（多人混战），可能会在一帧内触发多次 HitEvent
        /// 必须加锁，防止协程多次启动导致 Time.timeScale 恢复逻辑混乱
        /// </summary>
        private bool m_IsFrozen = false;

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            EventBus.Subscribe<HitEvent>(OnHitReceived);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HitEvent>(OnHitReceived);
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// 受击事件处理器
        /// </summary>
        /// <param name="e">受击事件</param>
        private void OnHitReceived(HitEvent e)
        {
            if (e == null || e.HitResult == null)
            {
                return;
            }

            // 1. 物理层过滤：检查冲量是否达到阈值
            if (e.HitResult.Impulse < m_MinImpulseThreshold)
            {
                return;
            }

            // 2. 获取数值源（使用基础伤害）
            float damage = e.HitResult.BaseDamage;
            if (damage <= 0f)
            {
                return;
            }

            // 3. 获取动作配置的顿帧倍率（如果攻击者还在攻击状态）
            float hitStopMultiplier = 1.0f;
            if (e.Attacker != null && e.Attacker.transform != null)
            {
                // 通过 CharacterBase.transform 获取 GameObject，然后查找控制器
                GameObject attackerGameObject = e.Attacker.transform.gameObject;
                
                // 尝试从攻击者的 HybridController 获取当前动作配置
                var playerController = attackerGameObject.GetComponent<PlayerCharacterController>();
                if (playerController != null && playerController.HybridController != null)
                {
                    var currentAction = playerController.HybridController.CurrentAction;
                    if (currentAction != null)
                    {
                        hitStopMultiplier = currentAction.HitStopMultiplier;
                    }
                }
                else
                {
                    var aiController = attackerGameObject.GetComponent<AICharacterController>();
                    if (aiController != null && aiController.HybridController != null)
                    {
                        var currentAction = aiController.HybridController.CurrentAction;
                        if (currentAction != null)
                        {
                            hitStopMultiplier = currentAction.HitStopMultiplier;
                        }
                    }
                }
            }

            // 4. 计算时长
            // 公式：FinalDuration = Clamp(Damage × Sensitivity × Multiplier, MinDuration, MaxDuration)
            float calculatedDuration = damage * m_DamageSensitivity * hitStopMultiplier;

            // 5. 逻辑层过滤与截断
            if (calculatedDuration < m_MinHitStop)
            {
                // 时间太短，忽略
                return;
            }

            float finalDuration = Mathf.Min(calculatedDuration, m_MaxHitStop); // 封顶

            // 6. 执行
            // 策略：如果正在顿帧，不仅不打断，反而忽略新的（保护现有重击的体验）
            // 或者：选择"取最大值"策略
            if (!m_IsFrozen)
            {
                StartCoroutine(HitStopRoutine(finalDuration, damage, hitStopMultiplier));
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[TimeDilationSystem] ⏸️ 正在顿帧中，忽略新的顿帧请求 (伤害: {damage:F1}, 计算时长: {calculatedDuration:F3}s)");
                }
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 顿帧协程
        /// </summary>
        /// <param name="duration">顿帧持续时间（秒）</param>
        /// <param name="damage">伤害值（用于日志）</param>
        /// <param name="multiplier">倍率（用于日志）</param>
        private IEnumerator HitStopRoutine(float duration, float damage, float multiplier)
        {
            m_IsFrozen = true;

            // 记录原始时间流速（防止打断了原本就在慢放的流程，如 KO）
            float originalScale = Time.timeScale;

            if (m_EnableDebugLog)
            {
                Debug.Log($"[TimeDilationSystem] ⏸️ 开始顿帧 - 伤害: {damage:F1}, 倍率: {multiplier:F2}, 时长: {duration:F3}s, 原始 timeScale: {originalScale:F2}");
            }

            // A. 暂停
            Time.timeScale = 0f;

            // B. 等待（关键：使用 Realtime 忽略 timeScale 的影响）
            yield return new WaitForSecondsRealtime(duration);

            // C. 恢复
            Time.timeScale = originalScale; // 恢复到暂停前的值，而不是强制设为 1

            if (m_EnableDebugLog)
            {
                Debug.Log($"[TimeDilationSystem] ▶️ 顿帧结束 - 恢复 timeScale 到 {originalScale:F2}");
            }

            m_IsFrozen = false;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 手动触发顿帧（用于特殊场景，如 KO 特写）
        /// </summary>
        /// <param name="duration">顿帧持续时间（秒）</param>
        public void TriggerHitStop(float duration)
        {
            if (duration < m_MinHitStop || duration > m_MaxHitStop)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[TimeDilationSystem] ⚠️ 手动触发顿帧时长超出范围: {duration:F3}s (范围: {m_MinHitStop:F3} ~ {m_MaxHitStop:F3})");
                }
                duration = Mathf.Clamp(duration, m_MinHitStop, m_MaxHitStop);
            }

            if (!m_IsFrozen)
            {
                StartCoroutine(HitStopRoutine(duration, 0f, 1.0f));
            }
        }

        /// <summary>
        /// 检查是否正在顿帧
        /// </summary>
        /// <returns>如果正在顿帧返回 true</returns>
        public bool IsFrozen()
        {
            return m_IsFrozen;
        }

        #endregion
    }
}

