using Boxing.Character;
using Boxing.Combat;

namespace Boxing.Events
{
    /// <summary>
    /// KO 状态进入事件
    /// 
    /// 职责：当 KOState.Enter() 被调用时，通过 EventBus 发布此事件。
    /// PlayerCharacterController 订阅此事件并执行相应的 Ragdoll 操作。
    /// </summary>
    public class KOStateEnterEvent
    {
        #region Public Properties

        /// <summary>
        /// 需要进入 KO 状态的角色
        /// </summary>
        public CharacterBase Character { get; set; }

        /// <summary>
        /// 最后一击的命中结果（可选）
        /// </summary>
        public HitResult FinalHitResult { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// 创建 KO 状态进入事件
        /// </summary>
        /// <param name="character">角色</param>
        /// <param name="finalHitResult">最后一击的命中结果（可选）</param>
        public KOStateEnterEvent(CharacterBase character, HitResult finalHitResult = null)
        {
            Character = character;
            FinalHitResult = finalHitResult;
        }

        #endregion
    }
}

