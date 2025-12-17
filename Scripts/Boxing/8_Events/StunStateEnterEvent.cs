using Boxing.Character;
using Boxing.Combat;

namespace Boxing.Events
{
    /// <summary>
    /// 硬直状态进入事件
    /// 
    /// 职责：当 StunState.Enter() 被调用时，通过 EventBus 发布此事件。
    /// PlayerCharacterController 订阅此事件并执行相应的 Ragdoll 操作。
    /// </summary>
    public class StunStateEnterEvent
    {
        #region Public Properties

        /// <summary>
        /// 需要进入硬直状态的角色
        /// </summary>
        public CharacterBase Character { get; set; }

        /// <summary>
        /// 命中结果（包含受击信息）
        /// </summary>
        public HitResult HitResult { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// 创建硬直状态进入事件
        /// </summary>
        /// <param name="character">角色</param>
        /// <param name="hitResult">命中结果</param>
        public StunStateEnterEvent(CharacterBase character, HitResult hitResult)
        {
            Character = character;
            HitResult = hitResult;
        }

        #endregion
    }
}

