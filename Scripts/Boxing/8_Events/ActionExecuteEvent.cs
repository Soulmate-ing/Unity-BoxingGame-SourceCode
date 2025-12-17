using Boxing.Data;
using Boxing.Character;

namespace Boxing.Events
{
    /// <summary>
    /// 动作执行事件
    /// 
    /// 职责：当 AttackState 需要执行动作时，通过 EventBus 发布此事件。
    /// PlayerCharacterController 订阅此事件并调用 HybridController.ExecuteAction()。
    /// 
    /// 这样设计的原因：
    /// - AttackState 是纯逻辑层，不能直接访问 MonoBehaviour（HybridController）
    /// - 通过事件系统解耦，保持架构的清晰性
    /// </summary>
    public class ActionExecuteEvent
    {
        #region Public Properties

        /// <summary>
        /// 需要执行动作的角色
        /// </summary>
        public CharacterBase Character { get; set; }

        /// <summary>
        /// 动作配置
        /// </summary>
        public ActionConfigSO ActionConfig { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// 创建动作执行事件
        /// </summary>
        /// <param name="character">角色</param>
        /// <param name="actionConfig">动作配置</param>
        public ActionExecuteEvent(CharacterBase character, ActionConfigSO actionConfig)
        {
            Character = character;
            ActionConfig = actionConfig;
        }

        #endregion
    }
}

