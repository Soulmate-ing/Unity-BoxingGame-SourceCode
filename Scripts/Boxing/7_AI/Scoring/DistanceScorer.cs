using UnityEngine;
using Boxing.Data;
using Boxing.Sensors;
using Boxing.AI.Config;
using Boxing.AI.Blackboard;

namespace Boxing.AI.Scoring
{
    /// <summary>
    /// 距离评分器
    /// 
    /// 职责：
    /// - 计算基于距离的动作分数
    /// - 使用 IdealRange 和 RangeTolerance 计算分数曲线（高斯曲线）
    /// - 处理移动动作和攻击动作的不同评分逻辑
    /// 
    /// MVP版本：从 UtilityAIStrategy 中拆分出的核心评分组件
    /// </summary>
    public class DistanceScorer
    {
        /// <summary>
        /// 行为配置（可选，如果为 null 则使用默认值）
        /// </summary>
        private AIBehaviorConfigSO _behaviorConfig;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="behaviorConfig">行为配置（可选）</param>
        public DistanceScorer(AIBehaviorConfigSO behaviorConfig = null)
        {
            _behaviorConfig = behaviorConfig;
        }
        /// <summary>
        /// 计算距离评分
        /// 【第二阶段重构】接口变更：不再接收 currentDist 和 sensor，只接收 Blackboard
        /// 核心逻辑：距离越接近 IdealRange，分数越高
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <param name="blackboard">AI黑板（包含所有感知数据）</param>
        /// <returns>距离评分</returns>
        public float CalculateScore(ActionConfigSO action, AIBlackboard blackboard)
        {
            if (action == null || blackboard == null)
            {
                return 0f;
            }

            // 从 Blackboard 获取数据
            float currentDist = blackboard.enemyDistance;

            if (action.IsMovement)
            {
                return CalculateMovementDistanceScore(action, currentDist, blackboard);
            }
            else
            {
                return CalculateAttackDistanceScore(action, currentDist);
            }
        }

        /// <summary>
        /// 计算攻击动作的距离评分
        /// 使用 IdealRange 和 RangeTolerance 计算分数曲线（基于重构框架的设计）
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <param name="currentDist">当前距离</param>
        /// <returns>距离评分</returns>
        private float CalculateAttackDistanceScore(ActionConfigSO action, float currentDist)
        {
            float idealRange = action.IdealRange;
            float tolerance = action.RangeTolerance;
            
            // 计算距离偏差
            float distanceError = Mathf.Abs(currentDist - idealRange);
            
            // 使用高斯曲线（或分段线性）计算分数
            // 分数在 IdealRange ± Tolerance 范围内最高，超出后快速衰减
            
            if (distanceError <= tolerance)
            {
                // 完美区间：使用高斯曲线，中心满分
                float normalizedError = distanceError / tolerance; // 0-1
                float gaussianScore = Mathf.Exp(-0.5f * Mathf.Pow(normalizedError * 3f, 2f)); // 3σ 范围
                return gaussianScore * 100f; // 最高 100 分
            }
            else if (distanceError <= tolerance * 2f)
            {
                // 可接受区间：线性衰减
                float excess = distanceError - tolerance;
                float maxExcess = tolerance; // tolerance * 2 - tolerance
                float linearFactor = 1f - (excess / maxExcess);
                return linearFactor * 100f; // 100 分线性衰减到 0
            }
            else
            {
                // 超出范围：指数衰减
                float excess = distanceError - tolerance * 2f;
                float decayFactor = Mathf.Exp(-excess * 2f); // 每超出 0.5 米衰减一半
                return decayFactor * 50f; // 最高 50 分，快速衰减
            }
        }

        /// <summary>
        /// 计算移动动作的距离评分
        /// 【第二阶段重构】使用 Blackboard 中的墙壁数据，不再直接访问 sensor
        /// 移动动作的评分逻辑：预测移动后的距离，评估是否更接近目标攻击距离
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <param name="currentDist">当前距离</param>
        /// <param name="blackboard">AI黑板（包含墙壁检测数据）</param>
        /// <returns>距离评分</returns>
        private float CalculateMovementDistanceScore(ActionConfigSO action, float currentDist, AIBlackboard blackboard)
        {
            // 检查移动方向是否有墙壁，如果有墙则直接排除
            // 使用 Blackboard 中的墙壁数据
            Vector3 moveDir = action.MoveDirectionVector;
            
            // 检查前方墙壁
            if (moveDir.z > 0.1f && blackboard.hasWallFwd)
            {
                return -9999f; // 前方有墙，直接排除
            }
            
            // 检查后方墙壁
            if (moveDir.z < -0.1f && blackboard.hasWallBack)
            {
                return -9999f; // 后方有墙，直接排除
            }
            
            // 检查左侧墙壁
            if (moveDir.x < -0.1f && blackboard.hasWallLeft)
            {
                return -9999f; // 左侧有墙，直接排除
            }
            
            // 检查右侧墙壁
            if (moveDir.x > 0.1f && blackboard.hasWallRight)
            {
                return -9999f; // 右侧有墙，直接排除
            }
            
            // 优化移动动作评分逻辑，提高移动动作优先级
            bool isMovingForward = action.MoveDirectionVector.z > 0.1f;
            bool isMovingBackward = action.MoveDirectionVector.z < -0.1f;
            bool isMovingSideways = Mathf.Abs(action.MoveDirectionVector.x) > 0.1f;
            
            // 使用配置的距离参数，如果没有配置则使用默认值
            float targetAttackRange = _behaviorConfig != null ? _behaviorConfig.targetAttackRange : 0.85f;
            float minAttackRange = _behaviorConfig != null ? _behaviorConfig.minAttackRange : 0.7f;
            float maxAttackRange = _behaviorConfig != null ? _behaviorConfig.maxAttackRange : 1.0f;
            float minSeparationDistance = _behaviorConfig != null ? _behaviorConfig.minSeparationDistance : 0.6f;
            
            float moveDistance = action.MoveDistance;
            float predictedDist = isMovingForward ? (currentDist - moveDistance) : 
                                isMovingBackward ? (currentDist + moveDistance) : currentDist;
            predictedDist = Mathf.Max(0.1f, predictedDist); // 防止负数
            
            // 如果当前距离在攻击范围内，但不在最佳位置，移动动作应该加分（微调位置）
            if (currentDist >= minAttackRange && currentDist <= maxAttackRange)
            {
                // 计算移动后是否更接近最佳攻击距离
                float distFromOptimal = Mathf.Abs(currentDist - targetAttackRange);
                float predictedDistFromOptimal = Mathf.Abs(predictedDist - targetAttackRange);
                
                // 如果移动后更接近最佳距离，加分
                if (predictedDistFromOptimal < distFromOptimal)
                {
                    float improvement = distFromOptimal - predictedDistFromOptimal;
                    float baseScore = _behaviorConfig != null ? _behaviorConfig.fineTuneBaseScore : 30f;
                    float coefficient = _behaviorConfig != null ? _behaviorConfig.fineTuneCoefficient : 100f;
                    return baseScore + (improvement * coefficient); // 微调位置加分
                }
                // 如果已经在最佳位置，不需要移动，扣分
                else if (distFromOptimal < 0.05f)
                {
                    return -100f; // 已经在最佳位置，不需要移动
                }
                // 如果移动后偏离最佳位置，扣分
                else
                {
                    return -50f;
                }
            }
            
            // 如果当前距离太远（超过最大攻击距离），向前移动大幅加分
            if (currentDist > maxAttackRange && isMovingForward)
            {
                float excessDist = currentDist - maxAttackRange;
                float baseScore = _behaviorConfig != null ? _behaviorConfig.forwardMoveBaseScore : 200f;
                float coefficient = _behaviorConfig != null ? _behaviorConfig.forwardMoveCoefficient : 400f;
                // 提高基础分数，确保移动动作能够被选中
                return baseScore + (excessDist * coefficient);
            }
            
            // 如果当前距离太近（小于最小分离距离），向后移动大幅加分
            if (currentDist < minSeparationDistance && isMovingBackward)
            {
                float excessDist = minSeparationDistance - currentDist;
                float baseScore = _behaviorConfig != null ? _behaviorConfig.backwardMoveBaseScore : 150f;
                float coefficient = _behaviorConfig != null ? _behaviorConfig.backwardMoveCoefficient : 300f;
                return baseScore + (excessDist * coefficient);
            }
            
            // 侧移动作：如果距离合适但需要调整角度，侧移加分
            if (isMovingSideways && currentDist >= minAttackRange && currentDist <= maxAttackRange)
            {
                float sideScore = _behaviorConfig != null ? _behaviorConfig.sideMoveBaseScore : 40f;
                return sideScore; // 侧移微调位置
            }
            
            // 其他情况：移动后距离不在攻击范围内，扣分
            float distFromTarget = Mathf.Min(Mathf.Abs(predictedDist - minAttackRange), 
                                            Mathf.Abs(predictedDist - maxAttackRange));
            return -30f - (distFromTarget * 30f); // 降低扣分幅度
        }
    }
}
