using Boxing.Data;
using System.Collections.Generic;

namespace Boxing.AI.Scoring
{
    /// <summary>
    /// 玩家指令偏好评分器
    /// 
    /// 职责：
    /// - 计算玩家指令偏好分数（教练模式）
    /// - 当玩家喊话"多用左拳"时，增加左勾拳的权重
    /// 
    /// 从 UtilityAIStrategy 中拆分出的组件
    /// </summary>
    public class PlayerBiasScorer
    {
        private Dictionary<string, float> _playerBiases;

        /// <summary>
        /// 构造函数
        /// </summary>
        public PlayerBiasScorer()
        {
            _playerBiases = new Dictionary<string, float>();
        }

        /// <summary>
        /// 设置玩家指令偏好
        /// </summary>
        /// <param name="actionName">动作名称</param>
        /// <param name="biasScore">额外加分</param>
        public void SetPlayerBias(string actionName, float biasScore)
        {
            if (string.IsNullOrEmpty(actionName))
            {
                return;
            }
            
            if (_playerBiases.ContainsKey(actionName))
            {
                _playerBiases[actionName] = biasScore;
            }
            else
            {
                _playerBiases.Add(actionName, biasScore);
            }
        }

        /// <summary>
        /// 清除玩家指令偏好
        /// </summary>
        /// <param name="actionName">动作名称</param>
        public void ClearPlayerBias(string actionName)
        {
            if (_playerBiases.ContainsKey(actionName))
            {
                _playerBiases.Remove(actionName);
            }
        }

        /// <summary>
        /// 清除所有玩家指令偏好
        /// </summary>
        public void ClearAllPlayerBiases()
        {
            _playerBiases.Clear();
        }

        /// <summary>
        /// 衰减玩家指令偏好
        /// </summary>
        /// <param name="dt">时间增量</param>
        /// <param name="decayRate">衰减速率（每秒）</param>
        public void DecayBiases(float dt, float decayRate = 5.0f)
        {
            var keys = new List<string>(_playerBiases.Keys);
            foreach (var key in keys)
            {
                if (_playerBiases[key] > 0)
                {
                    _playerBiases[key] -= dt * decayRate;
                    if (_playerBiases[key] < 0)
                    {
                        _playerBiases[key] = 0;
                    }
                }
            }
        }

        /// <summary>
        /// 计算玩家指令偏好分数
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <returns>玩家指令偏好分数</returns>
        public float CalculateScore(ActionConfigSO action)
        {
            if (_playerBiases.TryGetValue(action.name, out float bias))
            {
                return bias;
            }
            
            return 0f;
        }
    }
}
