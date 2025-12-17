using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;
using Boxing.AI.Blackboard;
using Boxing.AI.Config;
using Boxing.Character;

namespace Boxing.AI.Decision
{
    /// <summary>
    /// 防御子策略
    /// 
    /// 职责：
    /// - 根据对手动作预测进行格挡、闪避
    /// - 考虑ThreatSensor的威胁等级
    /// - 使用DifficultyProfile的defensePrecision参数
    /// </summary>
    public class DefenseStrategy
    {
        private AIBlackboard _blackboard;
        private AIBehaviorConfigSO _behaviorConfig;
        private List<ActionConfigSO> _availableActions;
        private CharacterBase _self;
        private CharacterBase _opponent;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        public DefenseStrategy(AIBlackboard blackboard, AIBehaviorConfigSO behaviorConfig,
            List<ActionConfigSO> availableActions, CharacterBase self, CharacterBase opponent,
            bool enableDebugLog = true)
        {
            _blackboard = blackboard;
            _behaviorConfig = behaviorConfig;
            _availableActions = availableActions ?? new List<ActionConfigSO>();
            _self = self;
            _opponent = opponent;
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 选择防御动作
        /// 根据威胁等级和防御精度选择最佳防御动作
        /// </summary>
        /// <returns>防御动作，如果没有合适的动作则返回null</returns>
        public ActionConfigSO SelectDefenseAction()
        {
            if (_blackboard == null || _availableActions == null || _availableActions.Count == 0)
            {
                return null;
            }

            // 检查威胁等级
            float threatLevel = _blackboard.threatLevel;
            if (threatLevel < 0.3f)
            {
                // 威胁等级太低，不需要防御
                return null;
            }

            // 获取防御精度
            float defensePrecision = 0.5f;
            if (_behaviorConfig != null)
            {
                defensePrecision = _behaviorConfig.difficultyProfile.defensePrecision;
            }

            // 根据防御精度决定是否能够正确防御
            // 防御精度越高，正确防御的概率越大
            float randomValue = Random.Range(0f, 1f);
            if (randomValue > defensePrecision)
            {
                // 防御失败，不执行防御动作
                if (_enableDebugLog)
                {
                    Debug.Log($"[DefenseStrategy] ❌ 防御失败: 防御精度 {defensePrecision:F2} < 随机值 {randomValue:F2}");
                }
                return null;
            }

            // 查找防御动作（格挡、闪避等）
            ActionConfigSO bestDefenseAction = null;
            float bestScore = float.MinValue;

            foreach (var action in _availableActions)
            {
                if (action == null)
                {
                    continue;
                }

                // 判断是否为防御动作（可以通过动作名称或标签判断）
                // 这里简化处理：假设防御动作的名称包含"Block"或"Dodge"
                bool isDefenseAction = action.name.Contains("Block") || 
                                      action.name.Contains("Dodge") ||
                                      action.name.Contains("Defense");

                if (!isDefenseAction)
                {
                    continue;
                }

                // 计算防御动作的评分
                float score = action.BaseScore;

                // 威胁等级越高，防御动作评分越高
                score += threatLevel * 100f;

                // 考虑防御倾向
                if (_behaviorConfig != null)
                {
                    score += _behaviorConfig.difficultyProfile.defensiveness * 50f;
                }

                // 体力检查
                float stamina = _blackboard.stamina;
                if (action.StaminaCost > 0 && stamina * 100f < action.StaminaCost)
                {
                    score = -9999f; // 体力不足
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestDefenseAction = action;
                }
            }

            if (bestDefenseAction != null && bestScore > 0 && _enableDebugLog)
            {
                Debug.Log($"[DefenseStrategy] 🛡️ 选择防御动作: {bestDefenseAction.name} | 威胁等级: {threatLevel:F2}, 防御精度: {defensePrecision:F2}");
            }

            return bestDefenseAction;
        }
    }
}


