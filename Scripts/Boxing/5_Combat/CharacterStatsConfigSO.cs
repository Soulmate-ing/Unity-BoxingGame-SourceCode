using UnityEngine;

namespace Boxing.Combat
{
    /// <summary>
    /// 角色属性配置 ScriptableObject
    /// 
    /// 职责：存储角色的所有基础属性配置，实现数据驱动的角色设计。
    /// 
    /// CharacterStatsConfigSO 是角色的"属性表"资产，它定义了角色的基础能力值，
    /// 包括体力系统、战斗属性、状态抗性和特殊属性。
    /// 这些属性在角色初始化时被读取，并用于各个战斗系统的计算。
    /// 
    /// 使用 ScriptableObject 的好处：
    /// - 可以在 Unity 编辑器中可视化配置
    /// - 可以创建多个预设（如：玩家角色、AI角色、不同难度等）
    /// - 可以在运行时动态切换配置
    /// - 便于团队协作和版本控制
    /// </summary>
    [CreateAssetMenu(fileName = "NewCharacterStatsConfig", menuName = "Boxing/CharacterStatsConfig")]
    public class CharacterStatsConfigSO : ScriptableObject
    {
        #region 体力系统
        
        [Header("体力系统")]
        [Tooltip("角色的最大体力值")]
        [Range(0f, 1000f)]
        public float MaxStamina = 100.0f;
        
        [Tooltip("每秒恢复的体力值")]
        [Range(0f, 100f)]
        public float StaminaRecoveryRate = 10.0f;
        
        #endregion
        
        #region 生命值系统
        
        [Header("生命值系统")]
        [Tooltip("角色的最大生命值")]
        [Range(0f, 1000f)]
        public float MaxHealth = 100.0f;
        
        #endregion
        
        #region 战斗属性
        
        [Header("战斗属性")]
        [Tooltip("基础攻击力，影响所有攻击动作的基础伤害")]
        [Range(0f, 200f)]
        public float BaseAttack = 10.0f;
        
        [Tooltip("基础防御力，减少受到的伤害")]
        [Range(0f, 100f)]
        public float BaseDefense = 5.0f;
        
        [Tooltip("攻击速度倍率（1.0 = 正常速度）")]
        [Range(0.1f, 3.0f)]
        public float AttackSpeed = 1.0f;
        
        #endregion
        
        #region 移动系统
        
        [Header("移动系统")]
        [Tooltip("基础移动速度（米/秒）")]
        [Range(1f, 10f)]
        public float MoveSpeed = 2.5f;
        
        [Tooltip("移动时的旋转速度（度/秒）")]
        [Range(90f, 720f)]
        public float RotationSpeed = 360f;
        
        [Tooltip("移动体力消耗（每米）")]
        [Range(0f, 20f)]
        public float MoveStaminaCost = 5.0f;
        
        #endregion
        
        #region 状态抗性
        
        [Header("状态抗性")]
        [Tooltip("硬直抗性（0.0 = 无抗性，1.0 = 完全免疫）")]
        [Range(0f, 1f)]
        public float StunResistance = 0.0f;
        
        [Tooltip("击倒抗性（0.0 = 无抗性，1.0 = 完全免疫）")]
        [Range(0f, 1f)]
        public float KnockdownResistance = 0.0f;
        
        #endregion
        
        #region 特殊属性
        
        [Header("特殊属性")]
        [Tooltip("暴击率（0.0 = 0%，1.0 = 100%）")]
        [Range(0f, 1f)]
        public float CriticalChance = 0.1f;
        
        [Tooltip("暴击倍率（1.0 = 无加成，2.0 = 双倍伤害）")]
        [Range(1f, 5f)]
        public float CriticalMultiplier = 2.0f;
        
        #endregion
        
        // =======================================================
        // 注意：ToCharacterStats() 方法已移除
        // 转换逻辑现在由 CharacterStats 的构造函数处理
        // 这样可以实现更清晰的依赖注入和职责分离
        // =======================================================
    }
}

