using Boxing.Character;

namespace Boxing.Events
{
    /// <summary>
    /// 防御状态退出事件
    /// 
    /// 职责：当 BlockState.Exit() 被调用时，通过 EventBus 发布此事件。
    /// PlayerCharacterController 订阅此事件并执行恢复操作（如恢复移动速度）。
    /// </summary>
    public class BlockStateExitEvent
    {
        #region Public Properties

        /// <summary>
        /// 需要退出防御状态的角色
        /// </summary>
        public CharacterBase Character { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// 创建防御状态退出事件
        /// </summary>
        /// <param name="character">角色</param>
        public BlockStateExitEvent(CharacterBase character)
        {
            Character = character;
        }

        #endregion
    }
}

