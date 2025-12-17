using Boxing.Data;
using Boxing.AI.Config;
using System.Collections.Generic;

namespace Boxing.AI.Scoring
{
    /// <summary>
    /// AI性格评分器
    /// 
    /// 职责：
    /// - 根据AI性格参数计算动作分数
    /// - 让不同的AI有不同的行为倾向，避免所有AI行为一致
    /// 
    /// 从 UtilityAIStrategy 中拆分出的组件
    /// </summary>
    public class PersonalityScorer
    {
        private float _aggressiveness;
        private float _defensiveness;
        private float _mobility;
        private float _comboTendency;
        private bool _isPlayerAI;
        private Queue<string> _recentActionHistory;

        /// <summary>
        /// 构造函数（从DifficultyProfile读取参数）
        /// </summary>
        /// <param name="difficultyProfile">难度配置</param>
        /// <param name="isPlayerAI">是否为玩家AI</param>
        /// <param name="recentActionHistory">最近动作历史记录</param>
        public PersonalityScorer(
            DifficultyProfile difficultyProfile,
            bool isPlayerAI = false,
            Queue<string> recentActionHistory = null)
        {
            _aggressiveness = difficultyProfile.aggressiveness;
            _defensiveness = difficultyProfile.defensiveness;
            _mobility = difficultyProfile.movementTendency;
            _comboTendency = difficultyProfile.comboTendency;
            _isPlayerAI = isPlayerAI;
            _recentActionHistory = recentActionHistory ?? new Queue<string>();
        }

        /// <summary>
        /// 构造函数（向后兼容，使用单独参数）
        /// </summary>
        /// <param name="aggressiveness">攻击倾向（0.0-1.0）</param>
        /// <param name="defensiveness">防御倾向（0.0-1.0）</param>
        /// <param name="mobility">移动倾向（0.0-1.0）</param>
        /// <param name="comboTendency">连击倾向（0.0-1.0）</param>
        /// <param name="isPlayerAI">是否为玩家AI</param>
        /// <param name="recentActionHistory">最近动作历史记录</param>
        public PersonalityScorer(
            float aggressiveness = 0.5f,
            float defensiveness = 0.3f,
            float mobility = 0.4f,
            float comboTendency = 0.3f,
            bool isPlayerAI = false,
            Queue<string> recentActionHistory = null)
        {
            _aggressiveness = aggressiveness;
            _defensiveness = defensiveness;
            _mobility = mobility;
            _comboTendency = comboTendency;
            _isPlayerAI = isPlayerAI;
            _recentActionHistory = recentActionHistory ?? new Queue<string>();
        }

        /// <summary>
        /// 更新动作历史记录
        /// </summary>
        /// <param name="history">动作历史记录</param>
        public void UpdateActionHistory(Queue<string> history)
        {
            _recentActionHistory = history;
        }

        /// <summary>
        /// 计算性格评分
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <returns>性格评分分数</returns>
        public float CalculateScore(ActionConfigSO action)
        {
            float score = 0f;
            
            // 攻击动作：根据攻击倾向加分
            if (!action.IsMovement && !action.name.Contains("Block"))
            {
                // 攻击倾向越高，攻击动作分数越高
                score += _aggressiveness * 50f; // 最高50分
                
                // 连击倾向：如果最近有攻击动作，继续攻击的分数更高
                if (_comboTendency > 0.3f && _recentActionHistory.Count > 0)
                {
                    bool recentAttack = false;
                    foreach (var recentAction in _recentActionHistory)
                    {
                        if (!recentAction.Contains("Move") && !recentAction.Contains("Block"))
                        {
                            recentAttack = true;
                            break;
                        }
                    }
                    
                    if (recentAttack)
                    {
                        score += _comboTendency * 30f; // 连击倾向加分
                    }
                }
            }
            
            // 防御动作：根据防御倾向加分
            if (action.name.Contains("Block"))
            {
                score += _defensiveness * 40f; // 最高40分
            }
            
            // 移动动作：根据移动倾向加分
            if (action.IsMovement)
            {
                score += _mobility * 30f; // 最高30分
            }
            
            // 【AI差异化】玩家AI和敌人AI的差异化行为
            if (_isPlayerAI)
            {
                // 玩家AI：更倾向于防御和移动，攻击更谨慎
                if (action.name.Contains("Block"))
                {
                    score += 20f; // 玩家AI更倾向于防御
                }
                if (action.IsMovement)
                {
                    score += 15f; // 玩家AI更倾向于移动
                }
            }
            else
            {
                // 敌人AI：更倾向于攻击，更激进
                if (!action.IsMovement && !action.name.Contains("Block"))
                {
                    score += 25f; // 敌人AI更倾向于攻击
                }
            }
            
            return score;
        }
    }
}
