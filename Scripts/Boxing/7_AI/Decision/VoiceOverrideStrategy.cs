using Boxing.Data;
using Boxing.AI.Blackboard;
using System.Collections.Generic;

namespace Boxing.AI.Decision
{
    /// <summary>
    /// 玩家AI语音覆盖策略（可选）
    /// 
    /// 职责：
    /// - 处理玩家AI的语音指令
    /// - 根据语音意图覆盖默认决策
    /// - 从Blackboard读取playerVoiceIntent
    /// </summary>
    public class VoiceOverrideStrategy
    {
        private AIBlackboard _blackboard;
        private List<ActionConfigSO> _availableActions;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        public VoiceOverrideStrategy(AIBlackboard blackboard, List<ActionConfigSO> availableActions,
            bool enableDebugLog = true)
        {
            _blackboard = blackboard;
            _availableActions = availableActions ?? new List<ActionConfigSO>();
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 检查是否有语音覆盖意图
        /// </summary>
        /// <returns>如果有语音意图，返回对应的动作；否则返回null</returns>
        public ActionConfigSO CheckVoiceOverride()
        {
            if (_blackboard == null || string.IsNullOrEmpty(_blackboard.playerVoiceIntent))
            {
                return null;
            }

            string voiceIntent = _blackboard.playerVoiceIntent;

            // 根据语音意图查找对应的动作
            // 这里简化处理：根据动作名称匹配
            foreach (var action in _availableActions)
            {
                if (action == null)
                {
                    continue;
                }

                // 简单的名称匹配（可以根据实际需求扩展）
                if (action.name.Contains(voiceIntent) || voiceIntent.Contains(action.name))
                {
                    if (_enableDebugLog)
                    {
                        UnityEngine.Debug.Log($"[VoiceOverrideStrategy] 🎤 语音覆盖: {voiceIntent} -> {action.name}");
                    }
                    return action;
                }
            }

            if (_enableDebugLog)
            {
                UnityEngine.Debug.LogWarning($"[VoiceOverrideStrategy] ⚠️ 未找到匹配语音意图的动作: {voiceIntent}");
            }

            return null;
        }
    }
}


