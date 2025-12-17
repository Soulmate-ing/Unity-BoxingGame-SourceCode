using Boxing.Character;
using Boxing.AI.Blackboard;

namespace Boxing.AI.Blackboard.Perception
{
    /// <summary>
    /// 体力感知器
    /// 
    /// 职责：
    /// - 感知自身体力状态
    /// - 更新Blackboard中的体力数据
    /// 
    /// 设计原则：
    /// - 只负责"看"（写入Blackboard），不负责判断
    /// </summary>
    public class StaminaSensor
    {
        /// <summary>
        /// 更新Blackboard中的体力数据
        /// </summary>
        /// <param name="blackboard">黑板</param>
        /// <param name="self">自身角色</param>
        public void UpdateBlackboard(AIBlackboard blackboard, CharacterBase self)
        {
            if (blackboard == null || self == null)
            {
                return;
            }
            
            // 获取体力百分比
            if (self.StaminaSystem != null)
            {
                blackboard.stamina = self.StaminaSystem.GetStaminaPercentage();
            }
            else
            {
                blackboard.stamina = 1f; // 默认满体力
            }
        }
    }
}
