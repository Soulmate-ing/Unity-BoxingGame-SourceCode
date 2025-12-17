using Boxing.Character;

namespace Boxing.Events
{
    /// <summary>
    /// 击倒（KO）事件
    ///
    /// 职责：封装一次角色被击倒的信息，通过 EventBus 广播给所有订阅者（如 UI、音效系统、游戏结束逻辑等）。
    ///
    /// KOEvent 是一个纯数据结构类，用于在 DamageHandler 和 UI/游戏逻辑 系统之间传递 KO 信息。
    /// 它不包含任何逻辑，只负责数据的传输。
    /// </summary>
    public class KOEvent
    {
        #region Public Properties

        /// <summary>
        /// 被击倒的角色
        /// </summary>
        public CharacterBase KOTarget { get; set; }

        /// <summary>
        /// 最后一击的攻击者（可选）
        /// </summary>
        public CharacterBase FinalAttacker { get; set; }

        /// <summary>
        /// KO 类型（如 "Technical KO", "Full KO" 等）
        /// </summary>
        public string KOType { get; set; }

        /// <summary>
        /// 最后一击的命中位置（用于特效和音效）
        /// </summary>
        public UnityEngine.Vector3 FinalHitPosition { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// 创建 KO 事件
        /// </summary>
        /// <param name="koTarget">被击倒的角色</param>
        /// <param name="finalAttacker">最后一击的攻击者（可选）</param>
        /// <param name="koType">KO 类型</param>
        public KOEvent(CharacterBase koTarget, CharacterBase finalAttacker = null, string koType = "Full KO")
        {
            KOTarget = koTarget;
            FinalAttacker = finalAttacker;
            KOType = koType;
            FinalHitPosition = UnityEngine.Vector3.zero;
        }

        /// <summary>
        /// 默认构造函数（用于序列化）
        /// </summary>
        public KOEvent()
        {
            KOTarget = null;
            FinalAttacker = null;
            KOType = "Full KO";
            FinalHitPosition = UnityEngine.Vector3.zero;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 转换为字符串（用于调试）
        /// </summary>
        public override string ToString()
        {
            string targetName = KOTarget != null ? KOTarget.Name : "Unknown";
            string attackerName = FinalAttacker != null ? FinalAttacker.Name : "Unknown";

            return $"[KOEvent] {targetName} 被击倒！类型: {KOType}, 最后一击: {attackerName}";
        }

        #endregion
    }
}
