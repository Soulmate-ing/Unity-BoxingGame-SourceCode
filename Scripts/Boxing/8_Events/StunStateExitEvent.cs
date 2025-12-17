using Boxing.Character;

namespace Boxing.Events
{
    /// <summary>
    /// 硬直状态退出事件
    /// 
    /// 职责：当 StunState.Exit() 被调用时，通过 EventBus 发布此事件。
    /// PlayerCharacterController 订阅此事件并执行恢复操作。
    /// </summary>
    public class StunStateExitEvent
    {
        #region Public Properties

        /// <summary>
        /// 需要退出硬直状态的角色
        /// </summary>
        public CharacterBase Character { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// 创建硬直状态退出事件
        /// </summary>
        /// <param name="character">角色</param>
        public StunStateExitEvent(CharacterBase character)
        {
            Character = character;
        }

        #endregion
    }
}

