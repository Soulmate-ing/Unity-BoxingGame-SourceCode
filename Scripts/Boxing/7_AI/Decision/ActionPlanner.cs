/*
 * Author: chenziqiong
 * Module: AI Decision System
 * Description: 高层策略规划器，负责战术意图规划（攻击/防御/移动）。
 * 使用Utility评分选择策略意图，从Blackboard读取数据，不直接访问CharacterBase。
 */
using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;
using Boxing.AI.Blackboard;
using Boxing.AI.Config;
using Boxing.AI.Scoring;

namespace Boxing.AI.Decision
{
    /// <summary>
    /// 策略意图枚举
    /// 定义AI的高层战术决策
    /// </summary>
    public enum ActionIntent
    {
        None,          // 无意图（空闲状态）
        Idle,          // 待机（体力恢复）
        CloseGap,      // 靠近目标
        KeepDistance,  // 保持安全距离
        AttackIntent,  // 准备攻击
        DefendIntent,  // 准备防御
        Retreat,       // 撤退（恐慌状态）
        AdjustRange    // 距离修正
    }

    /// <summary>
    /// 高层策略规划器
    /// 
    /// 职责：
    /// - 规划策略意图（战术决策）
    /// - 使用Utility评分选择策略意图
    /// - 从Blackboard读取数据，不直接访问CharacterBase
    /// - 考虑DifficultyProfile中的参数
    /// </summary>
    public class ActionPlanner
    {
        private AIBlackboard _blackboard;
        private AIBehaviorConfigSO _behaviorConfig;
        private List<ActionConfigSO> _availableActions;
        private bool _enableDebugLog;

        // 评分器组件（用于计算意图评分）
        private DistanceScorer _distanceScorer;
        private StateScorer _stateScorer;
        private PersonalityScorer _personalityScorer;

        /// <summary>
        /// 构造函数
        /// </summary>
        public ActionPlanner(AIBlackboard blackboard, AIBehaviorConfigSO behaviorConfig, 
            List<ActionConfigSO> availableActions, bool enableDebugLog = true)
        {
            _blackboard = blackboard;
            _behaviorConfig = behaviorConfig;
            _availableActions = availableActions ?? new List<ActionConfigSO>();
            _enableDebugLog = enableDebugLog;

            // 初始化评分器
            _distanceScorer = new DistanceScorer(behaviorConfig);
            
            float staminaConservationThreshold = 0.3f;
            if (behaviorConfig != null)
            {
                staminaConservationThreshold = behaviorConfig.difficultyProfile.staminaConservation;
            }
            _stateScorer = new StateScorer(staminaConservationThreshold);
            
            // PersonalityScorer需要从blackboard获取动作历史
            if (behaviorConfig != null && _blackboard != null)
            {
                _personalityScorer = new PersonalityScorer(
                    behaviorConfig.difficultyProfile, false, _blackboard.lastActions);
            }
        }

        /// <summary>
        /// 规划策略意图
        /// 【第三阶段重构】纯粹基于 Blackboard 进行宏观意图决策
        /// 不再关注具体的 ActionConfigSO，只关注战术意图
        /// </summary>
        /// <param name="blackboard">AI黑板（显式传入，确保使用最新数据）</param>
        /// <returns>策略意图</returns>
        public ActionIntent PlanIntent(AIBlackboard blackboard)
        {
            if (blackboard == null)
            {
                return ActionIntent.AttackIntent; // 默认意图
            }

            // 1. 恐慌检查（最高优先级）
            if (_behaviorConfig != null)
            {
                float panicThreshold = _behaviorConfig.difficultyProfile.panicThreshold;
                if (blackboard.healthPercentage < panicThreshold && blackboard.stamina < 0.3f)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[ActionPlanner] 🚨 恐慌状态：血量 {blackboard.healthPercentage * 100f:F1}% < 阈值 {panicThreshold * 100f:F1}%，体力 {blackboard.stamina * 100f:F1}%");
                    }
                    return ActionIntent.Retreat;
                }
            }

            // 2. 威胁检查（高优先级，但降低阈值以增加防御触发频率）
            // 【优化】降低阈值从0.8到0.6，使防御更容易触发
            if (blackboard.threatLevel > 0.6f)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[ActionPlanner] 🛡️ 高威胁等级：{blackboard.threatLevel:F2}，选择防御意图");
                }
                return ActionIntent.DefendIntent;
            }

            // 3. 意图评分（Utility Scoring）
            float attackScore = CalculateAttackScore(blackboard);
            float moveScore = CalculateMoveScore(blackboard);
            float idleScore = CalculateIdleScore(blackboard);
            float defenseScore = CalculateDefenseScore(blackboard); // 【新增】防御意图评分

            // 4. 赢家通吃
            float bestScore = attackScore;
            ActionIntent bestIntent = ActionIntent.AttackIntent;
            
            if (moveScore > bestScore)
            {
                bestScore = moveScore;
                bestIntent = ActionIntent.AdjustRange;
            }
            if (idleScore > bestScore)
            {
                bestScore = idleScore;
                bestIntent = ActionIntent.Idle;
            }
            if (defenseScore > bestScore)
            {
                bestScore = defenseScore;
                bestIntent = ActionIntent.DefendIntent;
            }
            
            if (_enableDebugLog)
            {
                Debug.Log($"[ActionPlanner] 🧠 策略意图: {bestIntent} | 评分: {bestScore:F1} (攻击: {attackScore:F1}, 移动: {moveScore:F1}, 待机: {idleScore:F1}, 防御: {defenseScore:F1})");
            }
            return bestIntent;
        }
        
        /// <summary>
        /// 计算攻击意图评分
        /// </summary>
        private float CalculateAttackScore(AIBlackboard bb)
        {
            if (bb == null) return 0f;
            
            float score = 0f;
            float distance = bb.enemyDistance;
            float stamina = bb.stamina;
            
            float minAttackRange = _behaviorConfig != null ? _behaviorConfig.minAttackRange : 0.7f;
            float maxAttackRange = _behaviorConfig != null ? _behaviorConfig.maxAttackRange : 1.0f;
            float targetAttackRange = _behaviorConfig != null ? _behaviorConfig.targetAttackRange : 0.85f;
            
            // 距离合适时，攻击意图评分高
            if (distance >= minAttackRange && distance <= maxAttackRange)
            {
                float distanceError = Mathf.Abs(distance - targetAttackRange);
                score = 100f - distanceError * 100f; // 距离越接近，评分越高
                
                // 考虑攻击欲望
                if (_behaviorConfig != null)
                {
                    score += _behaviorConfig.difficultyProfile.aggressiveness * 50f;
                }
            }
            
            // 体力充足时，攻击意图评分更高
            if (stamina > 0.5f)
            {
                score += stamina * 30f;
            }
            
            return score;
        }
        
        /// <summary>
        /// 计算移动意图评分
        /// </summary>
        private float CalculateMoveScore(AIBlackboard bb)
        {
            if (bb == null) return 0f;
            
            float score = 0f;
            float distance = bb.enemyDistance;
            
            float minAttackRange = _behaviorConfig != null ? _behaviorConfig.minAttackRange : 0.7f;
            float maxAttackRange = _behaviorConfig != null ? _behaviorConfig.maxAttackRange : 1.0f;
            float targetAttackRange = _behaviorConfig != null ? _behaviorConfig.targetAttackRange : 0.85f;
            
            // 距离太远时，靠近意图评分高
            if (distance > maxAttackRange)
            {
                float distanceExcess = distance - maxAttackRange;
                score = 100f + distanceExcess * 50f;
                if (_behaviorConfig != null)
                {
                    score += _behaviorConfig.difficultyProfile.aggressiveness * 30f;
                }
            }
            // 距离太近时，保持距离意图评分高
            else if (distance < minAttackRange)
            {
                float distanceDeficit = minAttackRange - distance;
                score = 100f + distanceDeficit * 50f;
                if (_behaviorConfig != null)
                {
                    score += _behaviorConfig.difficultyProfile.defensiveness * 20f;
                }
            }
            // 距离在攻击范围内但不在最佳位置时，调整距离意图评分高
            else
            {
                float distanceError = Mathf.Abs(distance - targetAttackRange);
                if (distanceError > 0.1f)
                {
                    score = 50f - distanceError * 50f;
                }
            }
            
            return score;
        }
        
        /// <summary>
        /// 计算待机意图评分
        /// </summary>
        private float CalculateIdleScore(AIBlackboard bb)
        {
            if (bb == null) return 0f;
            
            float score = 0f;
            float stamina = bb.stamina;
            
            // 体力低时，待机意图评分高（需要恢复体力）
            if (stamina < 0.3f)
            {
                score = 100f - stamina * 200f; // 体力越低，待机评分越高
            }
            
            return score;
        }
        
        /// <summary>
        /// 计算防御意图评分
        /// 【新增】将防御意图加入到常规评分流程中
        /// </summary>
        private float CalculateDefenseScore(AIBlackboard bb)
        {
            if (bb == null) return 0f;
            
            float score = 0f;
            float threatLevel = bb.threatLevel;
            
            // 威胁等级越高，防御意图评分越高
            score = threatLevel * 100f;
            
            // 考虑防御倾向
            if (_behaviorConfig != null)
            {
                score += _behaviorConfig.difficultyProfile.defensiveness * 40f;
            }
            
            // 距离太近时，防御意图评分更高
            float distance = bb.enemyDistance;
            float minAttackRange = _behaviorConfig != null ? _behaviorConfig.minAttackRange : 0.7f;
            if (distance < minAttackRange)
            {
                score += (minAttackRange - distance) * 50f; // 距离越近，防御评分越高
            }
            
            return score;
        }

        /// <summary>
        /// 计算意图评分
        /// </summary>
        private float CalculateIntentScore(ActionIntent intent)
        {
            if (_blackboard == null)
            {
                return 0f;
            }

            float score = 0f;
            float distance = _blackboard.enemyDistance;
            float stamina = _blackboard.stamina;

            // 从配置读取距离参数
            float minAttackRange = _behaviorConfig != null ? _behaviorConfig.minAttackRange : 0.7f;
            float maxAttackRange = _behaviorConfig != null ? _behaviorConfig.maxAttackRange : 1.0f;
            float targetAttackRange = _behaviorConfig != null ? _behaviorConfig.targetAttackRange : 0.85f;

            switch (intent)
            {
                case ActionIntent.CloseGap:
                    // 距离太远时，靠近意图评分高
                    if (distance > maxAttackRange)
                    {
                        float distanceExcess = distance - maxAttackRange;
                        score = 100f + distanceExcess * 50f; // 距离越远，评分越高
                    }
                    // 考虑攻击欲望
                    if (_behaviorConfig != null)
                    {
                        score += _behaviorConfig.difficultyProfile.aggressiveness * 30f;
                    }
                    break;

                case ActionIntent.KeepDistance:
                    // 距离太近时，保持距离意图评分高
                    if (distance < minAttackRange)
                    {
                        float distanceDeficit = minAttackRange - distance;
                        score = 100f + distanceDeficit * 50f; // 距离越近，评分越高
                    }
                    // 考虑防御倾向
                    if (_behaviorConfig != null)
                    {
                        score += _behaviorConfig.difficultyProfile.defensiveness * 20f;
                    }
                    break;

                case ActionIntent.AttackIntent:
                    // 距离合适时，攻击意图评分高
                    if (distance >= minAttackRange && distance <= maxAttackRange)
                    {
                        // 距离越接近目标距离，评分越高
                        float distanceError = Mathf.Abs(distance - targetAttackRange);
                        score = 100f - distanceError * 100f; // 距离越接近，评分越高
                        
                        // 考虑攻击欲望
                        if (_behaviorConfig != null)
                        {
                            score += _behaviorConfig.difficultyProfile.aggressiveness * 50f;
                        }
                    }
                    // 体力充足时，攻击意图评分更高
                    if (stamina > 0.5f)
                    {
                        score += stamina * 30f;
                    }
                    break;

                case ActionIntent.AdjustRange:
                    // 距离在攻击范围内但不在最佳位置时，调整距离意图评分高
                    if (distance >= minAttackRange && distance <= maxAttackRange)
                    {
                        float distanceError = Mathf.Abs(distance - targetAttackRange);
                        if (distanceError > 0.1f) // 需要微调
                        {
                            score = 50f - distanceError * 50f; // 误差越小，评分越高
                        }
                    }
                    break;

                case ActionIntent.DefendIntent:
                    // 威胁等级高时，防御意图评分高
                    score = _blackboard.threatLevel * 100f;
                    if (_behaviorConfig != null)
                    {
                        score += _behaviorConfig.difficultyProfile.defensiveness * 40f;
                    }
                    break;

                case ActionIntent.Retreat:
                    // 恐慌状态时，撤退意图评分高（已在PlanIntent中处理）
                    score = 0f;
                    break;
            }

            return score;
        }
    }
}


