using UnityEngine;

namespace Boxing.Data
{
    /// <summary>
    /// 动态碰撞评估器配置
    /// 
    /// DynamicCollisionEvaluatorConfig 存储所有物理碰撞评估相关的全局阈值和系数。
    /// 这是 B 承诺提供给 A 的"碰撞评估 DNA"的数据结构。
    /// 
    /// 职责：定义物理碰撞评估的参数，包括：
    /// - 最小冲量阈值（低于此值的碰撞将被忽略）
    /// - 冲量到伤害的转换系数
    /// - 硬直时间的最小值和最大值
    /// </summary>
    [CreateAssetMenu(fileName = "NewDynamicCollisionEvaluatorConfig", menuName = "Boxing/DynamicCollisionEvaluatorConfig")]
    public class DynamicCollisionEvaluatorConfigSO : ScriptableObject
    {
        #region Private Fields

        [Header("碰撞过滤")]
        [Tooltip("最小冲量阈值（低于此值的碰撞将被忽略，防止轻微摩擦触发伤害）")]
        [SerializeField] private float m_MinImpulseThreshold = 5.0f;

        [Header("伤害计算")]
        [Tooltip("冲量到伤害的转换系数（伤害 = 冲量 × 此系数）")]
        [SerializeField, Range(0.1f, 1.0f)] private float m_ImpulseToDamageFactor = 0.3f;

        [Header("硬直时间")]
        [Tooltip("最小硬直持续时间（秒）")]
        [SerializeField, Range(0.1f, 2.0f)] private float m_MinStunDuration = 0.3f;

        [Tooltip("最大硬直持续时间（秒）")]
        [SerializeField, Range(0.5f, 5.0f)] private float m_MaxStunDuration = 2.0f;

        [Tooltip("伤害到硬直的转换系数（硬直 = 伤害 × 此系数，然后限制在 Min/Max 范围内）")]
        [SerializeField, Range(0.01f, 0.1f)] private float m_DamageToStunFactor = 0.05f;

        [Header("攻击性判定")]
        [Tooltip("攻击性判定的容错阈值（m/s）。只有当自身速度投影显著大于对方此阈值时，才判定为攻击者。防止轻微擦碰也判定为攻击")]
        [SerializeField, Range(0.5f, 5.0f)] private float m_AttackThreshold = 2.0f;

        #endregion

        #region Public Properties

        /// <summary>
        /// 获取最小冲量阈值
        /// </summary>
        public float MinImpulseThreshold => m_MinImpulseThreshold;

        /// <summary>
        /// 获取冲量到伤害的转换系数
        /// </summary>
        public float ImpulseToDamageFactor => m_ImpulseToDamageFactor;

        /// <summary>
        /// 获取最小硬直持续时间
        /// </summary>
        public float MinStunDuration => m_MinStunDuration;

        /// <summary>
        /// 获取最大硬直持续时间
        /// </summary>
        public float MaxStunDuration => m_MaxStunDuration;

        /// <summary>
        /// 获取伤害到硬直的转换系数
        /// </summary>
        public float DamageToStunFactor => m_DamageToStunFactor;

        /// <summary>
        /// 获取攻击性判定的容错阈值
        /// </summary>
        public float AttackThreshold => m_AttackThreshold;

        #endregion
    }
}

