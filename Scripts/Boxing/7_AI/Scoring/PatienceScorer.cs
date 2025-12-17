using Boxing.Data;

namespace Boxing.AI.Scoring
{
    /// <summary>
    /// 耐心值评分器
    /// 
    /// 职责：
    /// - 根据耐心值计算动作分数
    /// - 耐心值高时，强制提升攻击动作的权重，打破僵局
    /// 
    /// 从 UtilityAIStrategy 中拆分出的组件
    /// </summary>
    public class PatienceScorer
    {
        private float _patience;
        private float _patienceThreshold;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="patienceThreshold">耐心值阈值</param>
        public PatienceScorer(float patienceThreshold = 5.0f)
        {
            _patienceThreshold = patienceThreshold;
        }

        /// <summary>
        /// 更新耐心值
        /// </summary>
        /// <param name="patience">当前耐心值</param>
        public void UpdatePatience(float patience)
        {
            _patience = patience;
        }

        /// <summary>
        /// 计算耐心值奖励
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <returns>耐心值奖励</returns>
        public float CalculateScore(ActionConfigSO action)
        {
            if (_patience > _patienceThreshold)
            {
                if (!action.IsMovement)
                {
                    // 耐心耗尽时，攻击动作大幅加分
                    return _patience * 20f;
                }
                else
                {
                    // 耐心耗尽时，移动/防御动作扣分
                    return -50f;
                }
            }
            
            return 0f;
        }
    }
}
