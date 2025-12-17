using Boxing.Character;
using Boxing.Combat;

namespace Boxing.Events
{
    /// <summary>
    /// 命中/伤害事件
    /// 
    /// 职责：封装一次攻击命中的信息，通过 EventBus 广播给所有订阅者（如 UI、音效系统等）。
    /// 
    /// HitEvent 是一个纯数据结构类，用于在 DamageHandler 和 UI 系统之间传递伤害信息。
    /// 它不包含任何逻辑，只负责数据的传输。
    /// </summary>
    public class HitEvent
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
        /// 造成的伤害值
        /// </summary>
        public float Damage { get; set; }
        
        /// <summary>
        /// 基础伤害值（未计算防御等之前）
        /// </summary>
        public float BaseDamage { get; set; }
        
        /// <summary>
        /// 是否触发暴击
        /// </summary>
        public bool IsCritical { get; set; }
        
        /// <summary>
        /// 是否造成硬直（Stun）
        /// </summary>
        public bool IsStun { get; set; }
        
        /// <summary>
        /// 硬直持续时间（秒）
        /// </summary>
        public float StunDuration { get; set; }
        
        /// <summary>
        /// 是否造成击倒（KO）
        /// </summary>
        public bool IsKnockdown { get; set; }
        
        /// <summary>
        /// 攻击动作的 ID（如 "LeftHook"）
        /// </summary>
        public string AttackId { get; set; }
        
        /// <summary>
        /// 命中位置（可选，用于特效和音效）
        /// </summary>
        public UnityEngine.Vector3 HitPosition { get; set; }
        
        /// <summary>
        /// 完整的命中结果（包含所有详细信息，用于物理反馈系统）
        /// </summary>
        public HitResult HitResult { get; set; }
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 创建命中事件
        /// </summary>
        /// <param name="attacker">攻击者</param>
        /// <param name="target">目标</param>
        /// <param name="damage">伤害值</param>
        /// <param name="attackId">攻击动作 ID</param>
        public HitEvent(CharacterBase attacker, CharacterBase target, float damage, string attackId = "")
        {
            Attacker = attacker;
            Target = target;
            Damage = damage;
            BaseDamage = damage;
            AttackId = attackId;
            IsCritical = false;
            IsStun = false;
            StunDuration = 0f;
            IsKnockdown = false;
            HitPosition = UnityEngine.Vector3.zero;
            HitResult = null;
        }
        
        /// <summary>
        /// 默认构造函数（用于序列化）
        /// </summary>
        public HitEvent()
        {
            Attacker = null;
            Target = null;
            Damage = 0f;
            BaseDamage = 0f;
            AttackId = string.Empty;
            IsCritical = false;
            IsStun = false;
            StunDuration = 0f;
            IsKnockdown = false;
            HitPosition = UnityEngine.Vector3.zero;
            HitResult = null;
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
            string critical = IsCritical ? " [暴击]" : "";
            string stun = IsStun ? $" [硬直 {StunDuration:F2}s]" : "";
            string knockdown = IsKnockdown ? " [击倒]" : "";
            
            return $"[HitEvent] {attackerName} → {targetName}: {Damage:F1} 伤害{critical}{stun}{knockdown} (攻击: {AttackId})";
        }
        
        #endregion
    }
}

