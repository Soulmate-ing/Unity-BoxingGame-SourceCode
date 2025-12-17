using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;
using Boxing.Commands;
using Boxing.AI.Blackboard;
using Boxing.AI.Config;
using Boxing.AI.Scoring;
using Boxing.AI.CommandCreation;
using Boxing.AI.Execution;
using Boxing.Sensors;
using Boxing.Character;

namespace Boxing.AI.Decision
{
    /// <summary>
    /// 攻击执行结果
    /// 【第三阶段重构】用于告诉协调器"我做完了"还是"我正在忙"
    /// </summary>
    public struct AttackResult
    {
        /// <summary>
        /// 要执行的命令
        /// </summary>
        public ICommand Command;
        
        /// <summary>
        /// 是否处于持续状态（如正在调整距离）
        /// </summary>
        public bool IsPending;
        
        /// <summary>
        /// 选中的动作（如果正在调整距离，这是目标动作）
        /// </summary>
        public ActionConfigSO Action;
        
        /// <summary>
        /// 是否成功（如果为 false，表示无法执行）
        /// </summary>
        public bool Success;
    }
    
    /// <summary>
    /// 攻击子策略
    /// 
    /// 【第三阶段重构】职责扩展：
    /// - 选择攻击动作（微观决策）
    /// - 自动距离校正
    /// - 状态管理（维护当前正在尝试执行的动作）
    /// - 使用ActionConfigSO的IdealRange和RangeTolerance计算最佳距离范围
    /// - 帧级持续检查，适应敌人移动
    /// </summary>
    public class AttackStrategy
    {
        private AIBlackboard _blackboard;
        private AIBehaviorConfigSO _behaviorConfig;
        private List<ActionConfigSO> _availableActions;
        private CharacterBase _self;
        private CharacterBase _opponent;
        private SpatialSensor _sensor;
        private bool _enableDebugLog;

        // 评分器组件
        private DistanceScorer _distanceScorer;
        private StateScorer _stateScorer;
        private PersonalityScorer _personalityScorer;
        private FacingScorer _facingScorer;
        private RepetitionPenaltyScorer _repetitionPenaltyScorer;
        private PlayerBiasScorer _playerBiasScorer;
        private PatienceScorer _patienceScorer;

        // 【第三阶段重构】状态管理：当前正在尝试执行的动作
        private ActionConfigSO _pendingAction;
        private float _targetRangeMin;
        private float _targetRangeMax;
        private float _rangeAdjustmentStartTime;
        private const float MAX_RANGE_ADJUSTMENT_DURATION = 3.0f; // 最大距离调整持续时间（秒）

        // 执行层模块（可选）
        private MovementModule _movementModule;
        private CombatModule _combatModule;

        /// <summary>
        /// 构造函数
        /// </summary>
        public AttackStrategy(AIBlackboard blackboard, AIBehaviorConfigSO behaviorConfig,
            List<ActionConfigSO> availableActions, CharacterBase self, CharacterBase opponent,
            SpatialSensor sensor, bool enableDebugLog = true, MovementModule movementModule = null, CombatModule combatModule = null)
        {
            _blackboard = blackboard;
            _behaviorConfig = behaviorConfig;
            _availableActions = availableActions ?? new List<ActionConfigSO>();
            _self = self;
            _opponent = opponent;
            _sensor = sensor;
            _enableDebugLog = enableDebugLog;

            // 初始化评分器
            _distanceScorer = new DistanceScorer(behaviorConfig);
            
            float staminaConservationThreshold = 0.3f;
            if (behaviorConfig != null)
            {
                staminaConservationThreshold = behaviorConfig.difficultyProfile.staminaConservation;
            }
            _stateScorer = new StateScorer(staminaConservationThreshold);
            
            if (behaviorConfig != null && _blackboard != null)
            {
                _personalityScorer = new PersonalityScorer(
                    behaviorConfig.difficultyProfile, false, _blackboard.lastActions);
            }
            
            // 【第二阶段重构】FacingScorer 不再需要 CharacterBase 引用
            _facingScorer = new FacingScorer();
            _repetitionPenaltyScorer = new RepetitionPenaltyScorer(20f, 5, enableDebugLog);
            _playerBiasScorer = new PlayerBiasScorer();
            _patienceScorer = new PatienceScorer(5.0f);

            // 保存执行层模块（可选）
            _movementModule = movementModule;
            _combatModule = combatModule;
        }

        /// <summary>
        /// 【第三阶段重构】执行攻击策略
        /// 这是 AttackStrategy 的主入口，负责状态管理和命令生成
        /// </summary>
        /// <param name="blackboard">AI黑板</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <param name="patience">当前耐心值</param>
        /// <returns>攻击执行结果</returns>
        public AttackResult Execute(AIBlackboard blackboard, ICommandFactory commandFactory, float patience = 0f)
        {
            if (blackboard == null || commandFactory == null)
            {
                return new AttackResult { Command = null, IsPending = false, Action = null, Success = false };
            }
            
            // A. 如果有正在进行的动作（距离调整中），继续处理它
            if (_pendingAction != null)
            {
                // 检查超时
                if (Time.time - _rangeAdjustmentStartTime > MAX_RANGE_ADJUSTMENT_DURATION)
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[AttackStrategy] ⚠️ 距离调整超时（{MAX_RANGE_ADJUSTMENT_DURATION}秒），放弃动作: {_pendingAction.name}");
                    }
                    _pendingAction = null;
                    return new AttackResult { Command = null, IsPending = false, Action = null, Success = false };
                }
                
                // 检查是否被打断
                if (blackboard.interrupted || blackboard.isStunned || blackboard.isKO)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log("[AttackStrategy] ⚠️ 距离调整被打断，清除挂起状态");
                    }
                    _pendingAction = null;
                    return new AttackResult { Command = null, IsPending = false, Action = null, Success = false };
                }
                
                // 调用 AdjustRangeForAction 继续调整距离
                var adjustCmd = AdjustRangeForAction(_pendingAction, commandFactory, blackboard);
                
                if (adjustCmd != null)
                {
                    // 仍在调整距离，保持挂起状态
                    return new AttackResult { Command = adjustCmd, IsPending = true, Action = _pendingAction, Success = true };
                }
                
                // 距离调整完毕，准备出招
                var finalCmd = commandFactory.CreateCommand(_pendingAction);
                if (finalCmd != null)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[AttackStrategy] ✅ 距离调整完毕，执行攻击: {_pendingAction.name}");
                    }
                    var completedAction = _pendingAction;
                    _pendingAction = null; // 清除挂起状态
                    return new AttackResult { Command = finalCmd, IsPending = false, Action = completedAction, Success = true };
                }
                else
                {
                    // 无法创建命令，清除挂起状态
                    _pendingAction = null;
                    return new AttackResult { Command = null, IsPending = false, Action = null, Success = false };
                }
            }
            
            // B. 如果没有挂起动作，选择一个新的最佳动作
            var bestAction = SelectBestAttackAction(blackboard, patience);
            
            if (bestAction != null)
            {
                // 检查距离是否直接合适
                if (IsDistanceGood(bestAction, blackboard))
                {
                    // 距离合适，直接执行攻击
                    var cmd = commandFactory.CreateCommand(bestAction);
                    if (cmd != null)
                    {
                        if (_enableDebugLog)
                        {
                            Debug.Log($"[AttackStrategy] ✅ 距离合适，直接执行攻击: {bestAction.name}");
                        }
                        return new AttackResult { Command = cmd, IsPending = false, Action = bestAction, Success = true };
                    }
                }
                else
                {
                    // 距离不合适，进入挂起状态，发起移动
                    _pendingAction = bestAction;
                    _rangeAdjustmentStartTime = Time.time;
                    var moveCmd = AdjustRangeForAction(bestAction, commandFactory, blackboard);
                    if (moveCmd != null)
                    {
                        if (_enableDebugLog)
                        {
                            Debug.Log($"[AttackStrategy] 📏 距离不合适，开始调整距离以执行: {bestAction.name}");
                        }
                        return new AttackResult { Command = moveCmd, IsPending = true, Action = bestAction, Success = true };
                    }
                    else
                    {
                        // 无法创建移动命令，清除挂起状态
                        _pendingAction = null;
                        return new AttackResult { Command = null, IsPending = false, Action = null, Success = false };
                    }
                }
            }
            
            return new AttackResult { Command = null, IsPending = false, Action = null, Success = false };
        }
        
        /// <summary>
        /// 选择最佳攻击动作（内部方法）
        /// 【第三阶段重构】从原 SelectAttackAction 重命名，迁移自 UtilityAIStrategy 的评分循环
        /// </summary>
        /// <param name="blackboard">AI黑板</param>
        /// <param name="patience">当前耐心值</param>
        /// <returns>最佳攻击动作，如果没有合适的动作则返回null</returns>
        private ActionConfigSO SelectBestAttackAction(AIBlackboard blackboard, float patience = 0f)
        {
            if (blackboard == null || _availableActions == null || _availableActions.Count == 0)
            {
                return null;
            }

            // 更新耐心值评分器
            _patienceScorer.UpdatePatience(patience);

            // 更新动作历史
            if (blackboard.lastActions != null)
            {
                _repetitionPenaltyScorer.UpdateActionHistory(blackboard.lastActions);
            }

            // 只考虑攻击动作（非移动动作）
            ActionConfigSO bestAction = null;
            float bestScore = float.MinValue;
            float currentDist = _blackboard.enemyDistance;
            float stamina = _blackboard.stamina;

            foreach (var action in _availableActions)
            {
                if (action == null || action.IsMovement)
                {
                    continue; // 跳过移动动作
                }

                // 【新增】特殊行为处理：检查是否为特殊动作（如跳舞、庆祝等）
                if (action.IsSpecialAction)
                {
                    // 特殊动作：在特定条件下（如对手血量很低、自己血量很高）有概率选择
                    float opponentHealth = _opponent != null && _opponent.HealthSystem != null 
                        ? _opponent.HealthSystem.GetHealthPercentage() 
                        : 1.0f;
                    float selfHealth = blackboard.healthPercentage;
                    
                    // 如果对手血量很低（< 20%）或自己血量很高（> 80%），考虑触发特殊行为
                    bool shouldConsiderSpecial = opponentHealth < 0.2f || selfHealth > 0.8f;
                    
                    if (shouldConsiderSpecial)
                    {
                        // 使用配置的触发概率（默认0.05，即5%）
                        float triggerProbability = action.SpecialActionTriggerProbability;
                        if (Random.Range(0f, 1f) < triggerProbability)
                        {
                            if (_enableDebugLog)
                            {
                                Debug.Log($"[AttackStrategy] 🎉 选择特殊行为: {action.name} | 触发概率: {triggerProbability * 100f:F1}% | 对手血量: {opponentHealth * 100f:F1}%, 自己血量: {selfHealth * 100f:F1}%");
                            }
                            return action; // 直接返回，跳过评分
                        }
                    }
                    // 否则跳过特殊动作，继续评分其他动作
                    continue;
                }

                // 计算各项分数
                // 【第二阶段重构】所有 Scorer 现在只接收 Blackboard
                float distanceScore = _distanceScorer.CalculateScore(action, blackboard);
                float stateScore = _stateScorer.CalculateScore(action, blackboard);
                float patienceScore = _patienceScorer.CalculateScore(action);
                float biasScore = _playerBiasScorer.CalculateScore(action);
                float repetitionPenalty = _repetitionPenaltyScorer.CalculateScore(action);
                float personalityScore = _personalityScorer.CalculateScore(action);
                float facingScore = _facingScorer.CalculateScore(action, blackboard);

                // 计算最终分数
                float finalScore = action.BaseScore + distanceScore + stateScore + patienceScore + 
                                 biasScore + repetitionPenalty + personalityScore + facingScore;

                // 体力硬性门槛：如果体力不足，直接扣分
                if (action.StaminaCost > 0 && stamina * 100f < action.StaminaCost)
                {
                    finalScore = -9999f;
                }

                if (finalScore > bestScore)
                {
                    bestScore = finalScore;
                    bestAction = action;
                }
            }

            if (bestAction != null && bestScore > 0 && _enableDebugLog)
            {
                Debug.Log($"[AttackStrategy] 🥊 选择攻击动作: {bestAction.name} | 总分: {bestScore:F1}");
            }

            return bestAction;
        }

        /// <summary>
        /// 尝试执行攻击
        /// 攻击前进行距离检查和校正
        /// </summary>
        /// <param name="action">要执行的攻击动作</param>
        /// <param name="commandFactory">命令工厂（用于创建移动命令）</param>
        /// <returns>如果距离合适可以直接攻击，返回true；如果需要调整距离，返回false并创建移动命令</returns>
        public bool TryExecuteAttack(ActionConfigSO action, out ICommand moveCommand, ICommandFactory commandFactory)
        {
            moveCommand = null;

            if (action == null || _blackboard == null)
            {
                return false;
            }

            // 检查是否被打断
            if (_blackboard.interrupted)
            {
                _blackboard.interrupted = false; // 重置标志
                _pendingAction = null; // 【第三阶段重构】使用 _pendingAction
                if (_enableDebugLog)
                {
                    Debug.Log("[AttackStrategy] ⚠️ 攻击被打断，取消距离调整");
                }
                return false;
            }

            // 计算最佳距离范围
            float idealRange = action.IdealRange;
            float rangeTolerance = action.RangeTolerance;
            float bestRangeMin = idealRange - rangeTolerance;
            float bestRangeMax = idealRange + rangeTolerance;

            float currentDist = _blackboard.enemyDistance;

            // 检查距离是否在最佳范围内
            if (currentDist >= bestRangeMin && currentDist <= bestRangeMax)
            {
                // 距离合适，可以执行攻击
                _pendingAction = null;
                if (_enableDebugLog)
                {
                    Debug.Log($"[AttackStrategy] ✅ 距离合适 ({currentDist:F2}m 在 {bestRangeMin:F2}m-{bestRangeMax:F2}m 范围内)，可以执行攻击: {action.name}");
                }
                return true;
            }

            // 距离不合适，需要调整
            if (_enableDebugLog)
            {
                Debug.Log($"[AttackStrategy] 📏 距离不合适 ({currentDist:F2}m 不在 {bestRangeMin:F2}m-{bestRangeMax:F2}m 范围内)，需要调整距离");
            }

            // 执行距离调整
            moveCommand = AdjustRangeForAction(action, commandFactory, _blackboard);
            return false;
        }

        /// <summary>
        /// 检查距离是否合适
        /// </summary>
        private bool IsDistanceGood(ActionConfigSO action, AIBlackboard blackboard)
        {
            if (action == null || blackboard == null)
            {
                return false;
            }
            
            float idealRange = action.IdealRange;
            float rangeTolerance = action.RangeTolerance;
            float bestRangeMin = idealRange - rangeTolerance;
            float bestRangeMax = idealRange + rangeTolerance;
            float currentDist = blackboard.enemyDistance;
            
            return currentDist >= bestRangeMin && currentDist <= bestRangeMax;
        }
        
        /// <summary>
        /// 自动移动到动作的最佳距离区间
        /// 【第三阶段重构】修改为接收 Blackboard 参数，支持状态管理
        /// 帧级持续检查，适应敌人移动
        /// </summary>
        /// <param name="action">要执行的攻击动作</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <param name="blackboard">AI黑板</param>
        /// <returns>移动命令，如果距离已合适或无法创建则返回null</returns>
        private ICommand AdjustRangeForAction(ActionConfigSO action, ICommandFactory commandFactory, AIBlackboard blackboard)
        {
            if (action == null || blackboard == null || _self == null || _opponent == null || commandFactory == null)
            {
                return null;
            }

            // 检查是否被打断
            if (blackboard.interrupted || blackboard.isStunned || blackboard.isKO)
            {
                _pendingAction = null;
                return null;
            }

            // 计算最佳距离范围
            float idealRange = action.IdealRange;
            float rangeTolerance = action.RangeTolerance;
            float bestRangeMin = idealRange - rangeTolerance;
            float bestRangeMax = idealRange + rangeTolerance;

            // 更新当前距离（从Blackboard读取）
            float currentDist = blackboard.enemyDistance;

            // 如果已经在最佳范围内，不需要移动
            if (currentDist >= bestRangeMin && currentDist <= bestRangeMax)
            {
                _pendingAction = null; // 距离已合适，清除挂起状态
                return null;
            }

            // 记录当前正在调整的动作（用于持续检查）
            _targetRangeMin = bestRangeMin;
            _targetRangeMax = bestRangeMax;

            // 优先使用MovementModule（如果可用）
            if (_movementModule != null)
            {
                float targetDist = (bestRangeMin + bestRangeMax) / 2f; // 目标距离设为范围中点
                ICommand moveCommand = _movementModule.MoveToDistance(targetDist, _self, _opponent, commandFactory);
                if (moveCommand != null)
                {
                    if (_enableDebugLog)
                    {
                        if (currentDist < bestRangeMin)
                        {
                            Debug.Log($"[AttackStrategy] 🔙 距离太近 ({currentDist:F2}m < {bestRangeMin:F2}m)，后退到 {targetDist:F2}m");
                        }
                        else
                        {
                            Debug.Log($"[AttackStrategy] 🔜 距离太远 ({currentDist:F2}m > {bestRangeMax:F2}m)，前进到 {targetDist:F2}m");
                        }
                    }
                    return moveCommand;
                }
            }

            // 降级方案：使用原有逻辑
            // 计算目标位置
            Vector3 selfPos = _self.transform.position;
            Vector3 enemyPos = _opponent.transform.position;
            Vector3 toEnemy = (enemyPos - selfPos).normalized;
            toEnemy.y = 0; // 忽略垂直方向

            Vector3 targetPos;
            if (currentDist < bestRangeMin)
            {
                // 距离太近，需要后退
                float targetDist = (bestRangeMin + bestRangeMax) / 2f; // 目标距离设为范围中点
                targetPos = enemyPos - toEnemy * targetDist;
                targetPos.y = selfPos.y; // 保持相同高度
                
                if (_enableDebugLog)
                {
                    Debug.Log($"[AttackStrategy] 🔙 距离太近 ({currentDist:F2}m < {bestRangeMin:F2}m)，后退到 {targetDist:F2}m");
                }
            }
            else // currentDist > bestRangeMax
            {
                // 距离太远，需要前进
                float targetDist = (bestRangeMin + bestRangeMax) / 2f; // 目标距离设为范围中点
                targetPos = enemyPos - toEnemy * targetDist;
                targetPos.y = selfPos.y; // 保持相同高度
                
                if (_enableDebugLog)
                {
                    Debug.Log($"[AttackStrategy] 🔜 距离太远 ({currentDist:F2}m > {bestRangeMax:F2}m)，前进到 {targetDist:F2}m");
                }
            }

            // 【第一阶段重构】降级方案：使用 MovementModule 创建移动命令
            // 即使 MovementModule 之前返回 null，这里也再次尝试使用它
            if (_movementModule != null)
            {
                ICommand moveCommand = _movementModule.MoveToPosition(targetPos, _self, commandFactory, _opponent);
                if (moveCommand != null)
                {
                    return moveCommand;
                }
            }
            
            // 最终降级方案：直接使用 CommandFactoryAdapter（不推荐，但保留作为最后手段）
            if (commandFactory is CommandFactoryAdapter adapter)
            {
                ICommand moveCommand = adapter.CreateMoveCommandToTarget(targetPos);
                if (moveCommand != null)
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning("[AttackStrategy] ⚠️ 使用降级方案直接创建移动命令（应优先使用 MovementModule）");
                    }
                    return moveCommand;
                }
            }

            // 降级方案：从可用动作中选择移动动作
            ActionConfigSO moveAction = FindBestMovementAction(currentDist, bestRangeMin, bestRangeMax);
            if (moveAction != null)
            {
                return commandFactory.CreateCommand(moveAction);
            }

            return null;
        }

        /// <summary>
        /// 查找最佳移动动作
        /// </summary>
        private ActionConfigSO FindBestMovementAction(float currentDist, float targetMin, float targetMax)
        {
            ActionConfigSO bestMove = null;
            float bestScore = float.MinValue;
            float targetDist = (targetMin + targetMax) / 2f;

            foreach (var action in _availableActions)
            {
                if (action == null || !action.IsMovement)
                {
                    continue;
                }

                // 计算移动后的预期距离
                Vector3 moveDir = _self.transform.TransformDirection(action.MoveDirectionVector);
                float moveDist = action.MoveDistance;
                Vector3 expectedPos = _self.transform.position + moveDir * moveDist;
                float expectedDist = Vector3.Distance(expectedPos, _opponent.transform.position);

                // 计算评分：移动后距离越接近目标距离，评分越高
                float distanceError = Mathf.Abs(expectedDist - targetDist);
                float score = 100f - distanceError * 100f;

                // 检查墙壁
                if (_sensor != null)
                {
                    Vector3 localDir = action.MoveDirectionVector;
                    bool isLeftMove = localDir.x < -0.5f;
                    bool isRightMove = localDir.x > 0.5f;
                    bool isForwardMove = localDir.z > 0.5f;
                    bool isBackwardMove = localDir.z < -0.5f;

                    if ((isLeftMove && _sensor.IsWallLeft) || 
                        (isRightMove && _sensor.IsWallRight) ||
                        (isForwardMove && _sensor.IsWallFwd) ||
                        (isBackwardMove && _sensor.IsWallBack))
                    {
                        score = -9999f; // 有墙，跳过
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = action;
                }
            }

            return bestMove;
        }

        /// <summary>
        /// 重置策略状态
        /// 【第三阶段重构】清除所有挂起状态，用于意图切换或被打断时
        /// </summary>
        public void Reset()
        {
            _pendingAction = null;
            _targetRangeMin = 0f;
            _targetRangeMax = 0f;
            _rangeAdjustmentStartTime = 0f;
            
            if (_enableDebugLog)
            {
                Debug.Log("[AttackStrategy] 🔄 策略状态已重置");
            }
        }

    }
}


