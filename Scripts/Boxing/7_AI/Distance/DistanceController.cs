using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;
using Boxing.Sensors;
using Boxing.AI.Config;

namespace Boxing.AI.Distance
{
    /// <summary>
    /// 距离控制器
    /// 
    /// 职责：
    /// - 检查当前距离是否合适
    /// - 如果距离不合适，选择最合适的移动动作
    /// - 计算最佳战斗距离
    /// 
    /// 从 UtilityAIStrategy 中拆分出的组件
    /// </summary>
    public class DistanceController
    {
        private List<ActionConfigSO> _availableActions;
        private AIBehaviorConfigSO _behaviorConfig;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="availableActions">可用动作列表</param>
        /// <param name="behaviorConfig">行为配置</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public DistanceController(List<ActionConfigSO> availableActions, AIBehaviorConfigSO behaviorConfig = null, bool enableDebugLog = true)
        {
            _availableActions = availableActions ?? new List<ActionConfigSO>();
            _behaviorConfig = behaviorConfig;
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 检查当前距离是否合适，如果不合适则选择最合适的移动动作
        /// </summary>
        /// <param name="currentDist">当前距离</param>
        /// <param name="sensor">空间感知器</param>
        /// <returns>如果距离不合适，返回最合适的移动动作；否则返回 null</returns>
        public ActionConfigSO CheckDistanceAndSelectMovement(float currentDist, SpatialSensor sensor)
        {
            // 计算最佳攻击距离
            float optimalRange = CalculateOptimalCombatRange();
            
            // 使用配置的距离参数
            float minAttackRange = _behaviorConfig != null ? _behaviorConfig.minAttackRange : 0.7f;
            float maxAttackRange = _behaviorConfig != null ? _behaviorConfig.maxAttackRange : 1.0f;
            float minSeparationDistance = _behaviorConfig != null ? _behaviorConfig.minSeparationDistance : 0.6f;
            
            // 如果未配置距离配置，输出警告
            if (_behaviorConfig == null && _enableDebugLog)
            {
                Debug.LogWarning($"[DistanceController] ⚠️ 未配置 AIBehaviorConfig，使用默认值 - 攻击范围: {minAttackRange:F2}m-{maxAttackRange:F2}m, 最小分离: {minSeparationDistance:F2}m");
            }
            
            // 计算距离偏差
            float distanceError = Mathf.Abs(currentDist - optimalRange);
            
            if (_enableDebugLog)
            {
                Debug.Log($"[DistanceController] 📏 距离检查 - 当前: {currentDist:F2}m, 目标: {optimalRange:F2}m, 偏差: {distanceError:F2}m, " +
                         $"攻击范围: {minAttackRange:F2}m-{maxAttackRange:F2}m, 最小分离: {minSeparationDistance:F2}m, " +
                         $"容差: 0.40m, 在范围内: {currentDist >= minAttackRange && currentDist <= maxAttackRange}");
            }
            
            // 距离容差：如果距离偏差在容差范围内，认为距离合适
            float distanceTolerance = 0.4f; // 40cm 容差
            
            // 如果距离偏差在容差范围内，认为距离合适，不需要移动
            if (distanceError <= distanceTolerance)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[DistanceController] ✅ 距离合适（当前: {currentDist:F2}m, 目标: {optimalRange:F2}m, 偏差: {distanceError:F2}m <= 容差: {distanceTolerance:F2}m），允许攻击");
                }
                return null; // 距离合适，不需要移动
            }
            
            // 如果距离太近（小于最小分离距离），且无法通过移动改善，也允许攻击
            if (currentDist < minSeparationDistance)
            {
                // 检查是否有有效的后撤动作
                bool hasValidBackwardMove = false;
                foreach (var action in _availableActions)
                {
                    if (action != null && action.IsMovement)
                    {
                        Vector3 moveDir = action.MoveDirectionVector;
                        bool isMovingBackward = moveDir.z < -0.1f;
                        if (isMovingBackward)
                        {
                            float moveDistance = action.MoveDistance;
                            float predictedDist = currentDist + moveDistance;
                            if (predictedDist >= minSeparationDistance)
                            {
                                hasValidBackwardMove = true;
                                break;
                            }
                        }
                    }
                }
                // 如果没有有效的后撤动作，允许攻击（避免死循环）
                if (!hasValidBackwardMove)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[DistanceController] ✅ 距离太近（{currentDist:F2}m < {minSeparationDistance:F2}m）且无法后撤，允许攻击");
                    }
                    return null; // 无法移动，允许攻击
                }
            }
            
            // 如果当前距离在攻击范围内，即使偏差稍大也允许攻击
            if (currentDist >= minAttackRange && currentDist <= maxAttackRange)
            {
                if (distanceError <= distanceTolerance * 1.5f)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[DistanceController] ✅ 距离在攻击范围内（{currentDist:F2}m 在 {minAttackRange:F2}m-{maxAttackRange:F2}m 之间），允许攻击");
                    }
                    return null; // 距离在攻击范围内，允许攻击
                }
            }
            
            // 距离不合适，需要移动调整
            // 选择最合适的移动动作
            ActionConfigSO bestMoveAction = null;
            float bestMoveScore = float.MinValue;
            
            foreach (var action in _availableActions)
            {
                if (action == null || !action.IsMovement)
                {
                    continue; // 跳过非移动动作
                }
                
                // 检查墙壁
                Vector3 moveDir = action.MoveDirectionVector;
                if (sensor != null)
                {
                    if ((moveDir.z > 0.1f && sensor.IsWallFwd) ||
                        (moveDir.z < -0.1f && sensor.IsWallBack) ||
                        (moveDir.x < -0.1f && sensor.IsWallLeft) ||
                        (moveDir.x > 0.1f && sensor.IsWallRight))
                    {
                        continue; // 有墙，跳过此移动动作
                    }
                }
                
                // 计算移动后的预测距离
                bool isMovingForward = moveDir.z > 0.1f;
                bool isMovingBackward = moveDir.z < -0.1f;
                float moveDistance = action.MoveDistance;
                float predictedDist = isMovingForward ? (currentDist - moveDistance) : 
                                    isMovingBackward ? (currentDist + moveDistance) : currentDist;
                predictedDist = Mathf.Max(0.1f, predictedDist);
                
                // 检查移动后是否会违反最小分离距离
                if (predictedDist < minSeparationDistance)
                {
                    continue; // 移动后会距离过近，跳过此移动动作
                }
                
                // 计算移动后的距离评分
                float predictedError = Mathf.Abs(predictedDist - optimalRange);
                float currentError = distanceError;
                
                // 如果移动后更接近最佳距离，加分
                float improvement = currentError - predictedError;
                
                // 特殊情况：距离太近（小于最小分离距离），优先后撤
                if (currentDist < minSeparationDistance && isMovingBackward)
                {
                    float moveScore = 1000f + improvement * 100f; // 大幅加分
                    if (moveScore > bestMoveScore)
                    {
                        bestMoveScore = moveScore;
                        bestMoveAction = action;
                    }
                }
                // 特殊情况：距离太远（超过最大攻击距离），优先前进
                else if (currentDist > maxAttackRange && isMovingForward)
                {
                    float moveScore = 800f + improvement * 100f; // 大幅加分
                    if (moveScore > bestMoveScore)
                    {
                        bestMoveScore = moveScore;
                        bestMoveAction = action;
                    }
                }
                // 一般情况：移动后更接近最佳距离
                else if (improvement > 0.1f) // 至少改善 10cm
                {
                    float moveScore = improvement * 50f; // 改善程度越大，分数越高
                    if (moveScore > bestMoveScore)
                    {
                        bestMoveScore = moveScore;
                        bestMoveAction = action;
                    }
                }
            }
            
            // 如果没有找到合适的移动动作，返回null
            if (bestMoveAction == null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[DistanceController] ✅ 所有移动动作都会被禁止或无效，返回null，允许进入攻击决策阶段（当前距离: {currentDist:F2}m, 目标: {optimalRange:F2}m）");
                }
                return null;
            }
            
            if (_enableDebugLog)
            {
                float predictedDistAfterMove = bestMoveAction.MoveDirectionVector.z > 0.1f 
                    ? (currentDist - bestMoveAction.MoveDistance) 
                    : (currentDist + bestMoveAction.MoveDistance);
                Debug.Log($"[DistanceController] 📏 选择了移动动作: {bestMoveAction.name}, 移动后预测距离: {predictedDistAfterMove:F2}m");
            }
            
            return bestMoveAction;
        }

        /// <summary>
        /// 计算最佳战斗距离（基于所有可用攻击动作的 IdealRange 加权平均）
        /// </summary>
        /// <returns>最佳战斗距离（米）</returns>
        public float CalculateOptimalCombatRange()
        {
            if (_availableActions == null || _availableActions.Count == 0)
            {
                // 如果没有可用动作，使用默认值
                return _behaviorConfig != null ? _behaviorConfig.targetAttackRange : 0.85f;
            }
            
            float totalIdealRange = 0f;
            int attackActionCount = 0;
            
            // 遍历所有攻击动作，计算平均 IdealRange
            foreach (var action in _availableActions)
            {
                if (action != null && !action.IsMovement)
                {
                    totalIdealRange += action.IdealRange;
                    attackActionCount++;
                }
            }
            
            // 如果有攻击动作，返回平均值；否则使用配置的默认值
            if (attackActionCount > 0)
            {
                return totalIdealRange / attackActionCount;
            }
            else
            {
                return _behaviorConfig != null ? _behaviorConfig.targetAttackRange : 0.85f;
            }
        }
    }
}
