using Boxing.Data;
using Boxing.AI.Blackboard;

namespace Boxing.AI.Scoring
{
    /// <summary>
    /// 状态评分器
    /// 
    /// 职责：
    /// - 根据角色状态（体力、血量等）计算动作分数
    /// - 体力低时降低攻击分数，提高防御/移动分数
    /// - 体力充足时提高攻击分数
    /// 
    /// 【第二阶段重构】接口变更：不再接收 staminaPercentage，只接收 Blackboard
    /// </summary>
    public class StateScorer
    {
        private float _staminaConservationThreshold;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="staminaConservationThreshold">体力管理阈值（0-1），体力低于此值时强制回气</param>
        public StateScorer(float staminaConservationThreshold = 0.3f)
        {
            _staminaConservationThreshold = staminaConservationThreshold;
        }
        
        /// <summary>
        /// 计算状态评分
        /// 【第二阶段重构】接口变更：不再接收 staminaPercentage，只接收 Blackboard
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <param name="blackboard">AI黑板（包含 stamina 等状态数据）</param>
        /// <returns>状态评分</returns>
        public float CalculateScore(ActionConfigSO action, AIBlackboard blackboard)
        {
            if (blackboard == null)
            {
                return 0f;
            }
            
            // 从 Blackboard 获取体力数据
            float staminaPercentage = blackboard.stamina;
            
            float score = 0f;
            
            // 体力低时，攻击动作分数降低，防御/移动动作分数提高
            if (staminaPercentage < _staminaConservationThreshold)
            {
                if (action.IsMovement)
                {
                    // 体力低时，移动（后撤）分数提高
                    score += 30f;
                }
                else
                {
                    // 体力低时，攻击动作分数大幅降低
                    score -= 200f;
                }
            }
            
            // 体力充足时，攻击动作分数提高
            if (staminaPercentage > 0.7f && !action.IsMovement)
            {
                score += 20f;
            }
            
            return score;
        }
    }
}
