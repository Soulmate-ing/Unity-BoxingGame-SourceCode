using Boxing.Data;
using System.Collections.Generic;

namespace Boxing.AI.Scoring
{
    /// <summary>
    /// 重复惩罚评分器
    /// 
    /// 职责：
    /// - 计算重复惩罚分数
    /// - 如果动作在最近使用的历史记录中，降低其分数，避免 AI 重复使用同一动作
    /// 
    /// 从 UtilityAIStrategy 中拆分出的组件
    /// </summary>
    public class RepetitionPenaltyScorer
    {
        private Queue<string> _recentActionHistory;
        private float _repetitionPenalty;
        private int _actionHistorySize;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="repetitionPenalty">重复惩罚系数</param>
        /// <param name="actionHistorySize">动作历史记录的最大长度</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public RepetitionPenaltyScorer(float repetitionPenalty = 20f, int actionHistorySize = 5, bool enableDebugLog = true)
        {
            _repetitionPenalty = repetitionPenalty;
            _actionHistorySize = actionHistorySize;
            _enableDebugLog = enableDebugLog;
            _recentActionHistory = new Queue<string>();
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
        /// 计算重复惩罚分数
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <returns>重复惩罚分数（负数，会降低总分）</returns>
        public float CalculateScore(ActionConfigSO action)
        {
            if (action == null || string.IsNullOrEmpty(action.name))
            {
                return 0f;
            }
            
            // 检查动作是否在历史记录中
            int repetitionCount = 0;
            foreach (var recentAction in _recentActionHistory)
            {
                if (recentAction == action.name)
                {
                    repetitionCount++;
                }
            }
            
            // 如果重复了，应用惩罚（重复次数越多，惩罚越大）
            if (repetitionCount > 0)
            {
                // 惩罚公式：基础惩罚 × 重复次数
                float penalty = -(_repetitionPenalty * repetitionCount);
                
                // 只在严重重复时输出警告（重复2次以上）
                if (_enableDebugLog && repetitionCount >= 2)
                {
                    UnityEngine.Debug.Log($"[RepetitionPenaltyScorer] ⚠️ 动作 {action.name} 在最近 {_actionHistorySize} 个动作中重复了 {repetitionCount} 次，惩罚: {penalty:F1}");
                }
                
                return penalty;
            }
            
            return 0f;
        }
    }
}
