using UnityEngine;
using Boxing.Character;
using FIMSpace.FProceduralAnimation;

namespace Boxing.Combat
{
    /// <summary>
    /// 命中结果
    /// 
    /// 职责：封装一次物理碰撞或命中判定的结果信息，用于传递给 DamageHandler 进行伤害计算。
    /// 
    /// HitResult 是一个纯数据结构类，用于在 RagdollCollisionReceiver 和 DamageHandler 之间传递命中信息。
    /// 它包含了攻击者、目标、基础伤害、命中位置等关键信息。
    /// </summary>
    public class HitResult
    {
        #region Public Properties
        
        /// <summary>
        /// 攻击者角色
        /// </summary>
        public CharacterBase Attacker { get; set; }
        
        /// <summary>
        /// 受击者/目标角色
        /// </summary>
        public CharacterBase Target { get; set; }
        
        /// <summary>
        /// 基础伤害值（来自 ActionConfigSO.BaseDamage 或物理冲量计算）
        /// </summary>
        public float BaseDamage { get; set; }
        
        /// <summary>
        /// 攻击动作的 ID（如 "LeftHook"）
        /// </summary>
        public string AttackId { get; set; }
        
        /// <summary>
        /// 命中位置（用于特效和音效）
        /// </summary>
        public Vector3 HitPosition { get; set; }
        
        /// <summary>
        /// 命中方向（用于击退和物理效果）
        /// </summary>
        public Vector3 HitDirection { get; set; }
        
        /// <summary>
        /// 物理冲量（如果基于物理计算伤害）
        /// </summary>
        public float Impulse { get; set; }
        
        /// <summary>
        /// 是否命中要害部位（影响伤害倍率）
        /// </summary>
        public bool IsCriticalHit { get; set; }
        
        /// <summary>
        /// 硬直持续时间（秒，由 DamageHandler 计算）
        /// </summary>
        public float StunDuration { get; set; }
        
        /// <summary>
        /// 受击部位（用于计算部位倍率）
        /// </summary>
        public ERagdollBoneID HitBodyPart { get; set; } = ERagdollBoneID.Unknown;
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 创建命中结果
        /// </summary>
        /// <param name="attacker">攻击者</param>
        /// <param name="target">目标</param>
        /// <param name="baseDamage">基础伤害值</param>
        /// <param name="attackId">攻击动作 ID</param>
        public HitResult(CharacterBase attacker, CharacterBase target, float baseDamage, string attackId = "")
        {
            Attacker = attacker;
            Target = target;
            BaseDamage = baseDamage;
            AttackId = attackId;
            HitPosition = Vector3.zero;
            HitDirection = Vector3.zero;
            Impulse = 0f;
            IsCriticalHit = false;
            StunDuration = 0f;
            HitBodyPart = ERagdollBoneID.Unknown;
        }
        
        /// <summary>
        /// 默认构造函数（用于序列化）
        /// </summary>
        public HitResult()
        {
            Attacker = null;
            Target = null;
            BaseDamage = 0f;
            AttackId = string.Empty;
            HitPosition = Vector3.zero;
            HitDirection = Vector3.zero;
            Impulse = 0f;
            IsCriticalHit = false;
            StunDuration = 0f;
            HitBodyPart = ERagdollBoneID.Unknown;
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 转换为字符串（用于调试）
        /// </summary>
        public override string ToString()
        {
            string attackerName = Attacker != null ? Attacker.Name : "Unknown";
            string targetName = Target != null ? Target.Name : "Unknown";
            string critical = IsCriticalHit ? " [要害]" : "";
            string bodyPart = HitBodyPart != ERagdollBoneID.Unknown ? $" [部位: {HitBodyPart}]" : "";
            
            return $"[HitResult] {attackerName} → {targetName}: {BaseDamage:F1} 基础伤害{critical}{bodyPart} (攻击: {AttackId})";
        }
        
        #endregion
    }
}

