using UnityEngine;
using FIMSpace.FProceduralAnimation;

namespace Boxing.Data
{
    /// <summary>
    /// 伤害计算配置
    /// 
    /// 职责：存储所有伤害计算相关的参数，移除硬编码数值
    /// 这是全局配置，通过 DamageHandler 的单例模式访问
    /// </summary>
    [CreateAssetMenu(fileName = "NewDamageCalculationConfig", menuName = "Boxing/DamageCalculationConfig")]
    public class DamageCalculationConfigSO : ScriptableObject
    {
        #region Private Fields

        [Header("攻击力修正")]
        [Tooltip("攻击力修正系数（攻击力修正 = 1 + BaseAttack / 此值）")]
        [SerializeField, Range(50f, 200f)] private float m_AttackModifierDivisor = 100f;

        [Header("防御力修正")]
        [Tooltip("防御力修正系数（防御力减伤 = BaseDefense / (BaseDefense + 此值)）")]
        [SerializeField, Range(50f, 200f)] private float m_DefenseModifierDivisor = 100f;

        [Header("最小伤害")]
        [Tooltip("确保每次攻击至少造成的伤害值")]
        [SerializeField, Range(0.1f, 5f)] private float m_MinDamage = 1f;

        [Header("要害命中")]
        [Tooltip("要害命中的伤害倍率")]
        [SerializeField, Range(1.2f, 3f)] private float m_CriticalHitMultiplier = 1.5f;

        [Header("硬直系统")]
        [Tooltip("触发硬直的伤害阈值（伤害 >= 此值时触发硬直）")]
        [SerializeField, Range(5f, 50f)] private float m_StunThreshold = 20f;

        [Tooltip("基础硬直持续时间（秒）")]
        [SerializeField, Range(0.5f, 3f)] private float m_BaseStunDuration = 1f;

        [Header("部位倍率")]
        [Tooltip("手臂部位伤害倍率（左/右上臂、前臂、手、肩膀）")]
        [SerializeField, Range(0.1f, 2f)] private float m_ArmMultiplier = 0.5f;

        [Tooltip("躯干部位伤害倍率（胸部、腹部、脊柱、臀部）")]
        [SerializeField, Range(0.1f, 2f)] private float m_TorsoMultiplier = 1.0f;

        [Tooltip("头部部位伤害倍率")]
        [SerializeField, Range(0.1f, 3f)] private float m_HeadMultiplier = 2.0f;

        [Tooltip("腿部部位伤害倍率（大腿、小腿、脚）")]
        [SerializeField, Range(0.1f, 2f)] private float m_LegMultiplier = 0.8f;

        [Header("连击窗口期")]
        [Tooltip("连击窗口期持续时间（秒），在此时间内同一攻击者对同一目标的多次碰撞会触发\"补齐差价\"逻辑")]
        [SerializeField, Range(0.05f, 1f)] private float m_ComboWindowDuration = 0.2f;

        #endregion

        #region Public Properties

        /// <summary>
        /// 获取攻击力修正系数
        /// 
        /// 【使用状态】✅ 已使用
        /// - 使用位置：DamageHandler.CalculateFinalDamage() (第258行)
        /// - 用途：计算攻击力加成（attackMultiplier = 1 + BaseAttack / 此值）
        /// </summary>
        public float AttackModifierDivisor => m_AttackModifierDivisor;

        /// <summary>
        /// 获取防御力修正系数
        /// 
        /// 【使用状态】✅ 已使用
        /// - 使用位置：DamageHandler.CalculateFinalDamage() (第259行)
        /// - 用途：计算防御力减伤（defenseReduction = BaseDefense / (BaseDefense + 此值)）
        /// </summary>
        public float DefenseModifierDivisor => m_DefenseModifierDivisor;

        /// <summary>
        /// 获取最小伤害值
        /// 
        /// 【使用状态】✅ 已使用
        /// - 使用位置：DamageHandler.CalculateFinalDamage() (第260行, 第279行)
        /// - 用途：确保每次攻击至少造成的伤害值（Mathf.Max(minDamage, finalDamage)）
        /// </summary>
        public float MinDamage => m_MinDamage;

        /// <summary>
        /// 获取要害命中倍率
        /// 
        /// 【使用状态】✅ 已使用
        /// - 使用位置：DamageHandler.CalculateFinalDamage() (第344行)
        /// - 用途：当 HitResult.IsCriticalHit 为 true 时应用的伤害倍率
        /// </summary>
        public float CriticalHitMultiplier => m_CriticalHitMultiplier;

        /// <summary>
        /// 获取硬直阈值
        /// 
        /// 【使用状态】✅ 已使用
        /// - 使用位置：
        ///   - DamageHandler.ShouldTriggerStun() (第523行)
        ///   - DamageHandler.CalculateStunDuration() (第648行)
        /// - 用途：判断是否触发硬直状态（damage >= 此值时触发）
        /// </summary>
        public float StunThreshold => m_StunThreshold;

        /// <summary>
        /// 获取基础硬直持续时间
        /// 
        /// 【使用状态】✅ 已使用
        /// - 使用位置：DamageHandler.CalculateStunDuration() (第642行, 第647行)
        /// - 用途：计算硬直持续时间的基础值（baseDuration = 此值 * (damage / StunThreshold)）
        /// </summary>
        public float BaseStunDuration => m_BaseStunDuration;

        /// <summary>
        /// 获取手臂部位倍率
        /// </summary>
        public float ArmMultiplier => m_ArmMultiplier;

        /// <summary>
        /// 获取躯干部位倍率
        /// </summary>
        public float TorsoMultiplier => m_TorsoMultiplier;

        /// <summary>
        /// 获取头部部位倍率
        /// </summary>
        public float HeadMultiplier => m_HeadMultiplier;

        /// <summary>
        /// 获取腿部部位倍率
        /// </summary>
        public float LegMultiplier => m_LegMultiplier;

        /// <summary>
        /// 获取连击窗口期持续时间
        /// </summary>
        public float ComboWindowDuration => m_ComboWindowDuration;

        #endregion

        #region Public Methods

        /// <summary>
        /// 根据骨骼ID获取部位倍率
        /// </summary>
        /// <param name="boneID">骨骼ID</param>
        /// <returns>部位倍率</returns>
        public float GetBodyPartMultiplier(ERagdollBoneID boneID)
        {
            switch (boneID)
            {
                // 头部
                case ERagdollBoneID.Head:
                case ERagdollBoneID.Neck:
                    return m_HeadMultiplier;
                
                // 手臂
                case ERagdollBoneID.LeftUpperArm:
                case ERagdollBoneID.LeftLowerArm:
                case ERagdollBoneID.LeftHand:
                case ERagdollBoneID.RightUpperArm:
                case ERagdollBoneID.RightLowerArm:
                case ERagdollBoneID.RightHand:
                case ERagdollBoneID.LeftShoulder:
                case ERagdollBoneID.RightShoulder:
                    return m_ArmMultiplier;
                
                // 躯干
                case ERagdollBoneID.Chest:
                case ERagdollBoneID.UpperChest:
                case ERagdollBoneID.Spine:
                case ERagdollBoneID.Hips:
                    return m_TorsoMultiplier;
                
                // 腿部
                case ERagdollBoneID.LeftUpperLeg:
                case ERagdollBoneID.LeftLowerLeg:
                case ERagdollBoneID.LeftFoot:
                case ERagdollBoneID.RightUpperLeg:
                case ERagdollBoneID.RightLowerLeg:
                case ERagdollBoneID.RightFoot:
                case ERagdollBoneID.LeftToes:
                case ERagdollBoneID.RightToes:
                    return m_LegMultiplier;
                
                default:
                    return 1.0f; // 未知部位默认倍率
            }
        }

        #endregion
        
        #region 使用状态总结
        
        /*
         * 【配置属性使用状态】
         * 
         * ✅ 已使用（6/6）：
         * - AttackModifierDivisor    - 攻击力修正计算
         * - DefenseModifierDivisor  - 防御力修正计算
         * - MinDamage               - 最小伤害保证
         * - CriticalHitMultiplier   - 要害命中倍率
         * - StunThreshold           - 硬直触发阈值
         * - BaseStunDuration        - 基础硬直持续时间
         * 
         * ⏸️ 待使用（0/6）：
         * - 无（所有属性均已使用）
         * 
         * 说明：所有配置属性都已集成到 DamageHandler 中，移除了所有硬编码数值
         */
        
        #endregion
    }
}

