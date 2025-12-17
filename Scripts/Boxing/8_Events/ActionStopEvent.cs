using Boxing.Character;

namespace Boxing.Events
{
    /// <summary>
    /// 动作停止事件
    /// 
    /// 职责：当 AttackState 需要停止动作时，通过 EventBus 发布此事件。
    /// PlayerCharacterController 订阅此事件并调用 HybridController.StopAction()。
    /// 
    /// 这样设计的原因：
    /// - AttackState 是纯逻辑层，不能直接访问 MonoBehaviour（HybridController）
    /// - 通过事件系统解耦，保持架构的清晰性
    /// </summary>
    public class ActionStopEvent
    {
        #region Public Properties

        /// <summary>
        /// 需要停止动作的角色
        /// </summary>
        public CharacterBase Character { get; set; }

        /// <summary>
        /// 目标动画名称（可选，如果为空则使用默认待机动画）
        /// </summary>
        public string TargetAnimationName { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// 创建动作停止事件
        /// </summary>
        /// <param name="character">角色</param>
        /// <param name="targetAnimationName">目标动画名称（可选）</param>
        public ActionStopEvent(CharacterBase character, string targetAnimationName = null)
        {
            Character = character;
            TargetAnimationName = targetAnimationName;
        }

        #endregion
    }
}






