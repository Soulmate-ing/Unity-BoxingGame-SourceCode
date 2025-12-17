using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;
using Boxing.AI.Blackboard;
using Boxing.AI.Config;
using Boxing.AI.Positioning;
using Boxing.Sensors;
using Boxing.Character;

namespace Boxing.AI.Decision
{
    /// <summary>
    /// 移动子策略
    /// 
    /// 职责：
    /// - 根据攻击动作自动规划移动
    /// - 自动判断需要前进/后退/侧移
    /// - 环绕行为检查：距离合适时，有一定概率选择侧移动作
    /// - 与TargetPositionCalculator协作
    /// </summary>
    public class MovementStrategy
    {
        private AIBlackboard _blackboard;
        private AIBehaviorConfigSO _behaviorConfig;
        private CharacterBase _self;
        private SpatialSensor _sensor;
        private TargetPositionCalculator _targetPositionCalculator;
        private List<ActionConfigSO> _availableActions;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        public MovementStrategy(AIBlackboard blackboard, AIBehaviorConfigSO behaviorConfig,
            CharacterBase self, SpatialSensor sensor, TargetPositionCalculator targetPositionCalculator,
            List<ActionConfigSO> availableActions = null, bool enableDebugLog = true)
        {
            _blackboard = blackboard;
            _behaviorConfig = behaviorConfig;
            _self = self;
            _sensor = sensor;
            _targetPositionCalculator = targetPositionCalculator;
            _availableActions = availableActions ?? new List<ActionConfigSO>();
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 根据即将执行的攻击动作计算目标位置
        /// </summary>
        /// <param name="attackAction">即将执行的攻击动作</param>
        /// <returns>目标位置，如果不需要移动则返回null</returns>
        public Vector3? CalculateMovementTarget(ActionConfigSO attackAction)
        {
            if (attackAction == null || _blackboard == null || _targetPositionCalculator == null)
            {
                return null;
            }

            // 如果攻击动作为null，使用默认最佳攻击距离
            float targetRange = _behaviorConfig != null ? _behaviorConfig.targetAttackRange : 0.85f;
            
            // 如果攻击动作有IdealRange，使用攻击动作的理想距离
            if (attackAction.IdealRange > 0)
            {
                targetRange = attackAction.IdealRange;
            }

            float currentDist = _blackboard.enemyDistance;

            // 使用TargetPositionCalculator计算目标位置
            Vector3? targetPos = _targetPositionCalculator.CalculateTargetPosition(
                currentDist, targetRange, _sensor);

            if (targetPos.HasValue && _enableDebugLog)
            {
                float targetDist = Vector3.Distance(_self.transform.position, targetPos.Value);
                Debug.Log($"[MovementStrategy] 📍 计算移动目标: 当前距离 {currentDist:F2}m, 目标距离 {targetRange:F2}m, 移动距离 {targetDist:F2}m");
            }

            return targetPos;
        }

        /// <summary>
        /// 根据意图计算移动目标
        /// </summary>
        /// <param name="intent">策略意图</param>
        /// <returns>目标位置，如果不需要移动则返回null</returns>
        public Vector3? CalculateMovementTargetForIntent(ActionIntent intent)
        {
            if (_blackboard == null || _targetPositionCalculator == null)
            {
                return null;
            }

            float targetRange = 0.85f; // 默认目标距离
            float currentDist = _blackboard.enemyDistance;

            // 从配置读取距离参数
            float minAttackRange = _behaviorConfig != null ? _behaviorConfig.minAttackRange : 0.7f;
            float maxAttackRange = _behaviorConfig != null ? _behaviorConfig.maxAttackRange : 1.0f;
            float defaultTargetRange = _behaviorConfig != null ? _behaviorConfig.targetAttackRange : 0.85f;

            switch (intent)
            {
                case ActionIntent.CloseGap:
                    // 靠近目标：目标距离设为最大攻击距离（进入攻击范围）
                    targetRange = maxAttackRange;
                    break;

                case ActionIntent.KeepDistance:
                    // 保持距离：目标距离设为最小攻击距离（稍微远离）
                    targetRange = minAttackRange + 0.1f; // 稍微远离最小距离
                    break;

                case ActionIntent.AdjustRange:
                    // 距离修正：使用默认目标距离
                    targetRange = defaultTargetRange;
                    break;

                case ActionIntent.Retreat:
                    // 撤退：目标距离设为最大攻击距离 + 0.5m（远离敌人）
                    targetRange = maxAttackRange + 0.5f;
                    break;

                default:
                    // 其他意图：使用默认目标距离
                    targetRange = defaultTargetRange;
                    break;
            }

            // 【新增】检查：如果意图是远离敌人（Retreat 或 KeepDistance），且后面有墙，改为环绕
            // 注意：这个检查在 UtilityAIStrategy.ExecuteCurrentIntent 中处理，这里只计算目标位置

            // 如果当前距离已经在目标范围内，不需要移动
            float distanceError = Mathf.Abs(currentDist - targetRange);
            if (distanceError < 0.1f)
            {
                return null; // 距离合适，不需要移动
            }

            // 使用TargetPositionCalculator计算目标位置
            Vector3? targetPos = _targetPositionCalculator.CalculateTargetPosition(
                currentDist, targetRange, _sensor);

            if (targetPos.HasValue && _enableDebugLog)
            {
                Debug.Log($"[MovementStrategy] 📍 根据意图 {intent} 计算移动目标: 当前距离 {currentDist:F2}m, 目标距离 {targetRange:F2}m");
            }

            return targetPos;
        }

        /// <summary>
        /// 检查是否应该执行环绕行为，并计算侧向方向
        /// 当距离合适时，有一定概率选择环绕移动（侧移）来寻找更好的攻击角度
        /// </summary>
        /// <param name="currentDist">当前距离</param>
        /// <param name="staminaPercentage">体力百分比</param>
        /// <param name="self">自身角色</param>
        /// <param name="opponent">对手角色</param>
        /// <param name="strafeDirection">输出：侧向移动方向（世界坐标，归一化）</param>
        /// <param name="strafeDistance">输出：侧向移动距离（米）</param>
        /// <returns>如果应该环绕，返回true；否则返回false</returns>
        public bool CheckCirclingBehavior(float currentDist, float staminaPercentage, 
            CharacterBase self, CharacterBase opponent, 
            out Vector3 strafeDirection, out float strafeDistance)
        {
            strafeDirection = Vector3.zero;
            strafeDistance = 0f;
            
            if (self == null || opponent == null || self.transform == null || opponent.transform == null)
            {
                return false;
            }
            
            // 【优化】使用环绕专用范围，而非攻击范围
            float minCirclingRange = _behaviorConfig != null ? _behaviorConfig.minCirclingRange : 0.6f;
            float maxCirclingRange = _behaviorConfig != null ? _behaviorConfig.maxCirclingRange : 1.2f;
            
            if (currentDist < minCirclingRange || currentDist > maxCirclingRange)
            {
                return false; // 距离不在环绕范围内，不环绕
            }

            // 【优化】体力不足时大幅降低概率，而非完全不环绕
            float baseCirclingProbability = 0.3f;
            float lowStaminaThreshold = 0.3f;
            float lowStaminaMultiplier = 0.1f;
            
            if (_behaviorConfig != null)
            {
                baseCirclingProbability = _behaviorConfig.circlingProbability;
                lowStaminaThreshold = _behaviorConfig.circlingLowStaminaThreshold;
                lowStaminaMultiplier = _behaviorConfig.circlingLowStaminaProbabilityMultiplier;
            }
            
            // 根据体力调整环绕概率
            float finalCirclingProbability = baseCirclingProbability;
            if (staminaPercentage < lowStaminaThreshold)
            {
                // 体力不足时，大幅降低环绕概率
                finalCirclingProbability = baseCirclingProbability * lowStaminaMultiplier;
                
                if (_enableDebugLog)
                {
                    Debug.Log($"[MovementStrategy] ⚠️ 体力不足（{staminaPercentage * 100f:F1}% < {lowStaminaThreshold * 100f:F1}%），环绕概率降低：{baseCirclingProbability * 100f:F1}% → {finalCirclingProbability * 100f:F1}%");
                }
            }

            // 概率检查（使用调整后的概率）
            if (UnityEngine.Random.Range(0f, 1f) > finalCirclingProbability)
            {
                return false;
            }

            // 计算侧向方向（基于"角色本身到对方的坐标系"）
            Vector3 selfPos = self.transform.position;
            Vector3 enemyPos = opponent.transform.position;
            Vector3 toEnemy = enemyPos - selfPos;
            toEnemy.y = 0; // 忽略垂直方向
            
            if (toEnemy.sqrMagnitude < 0.01f)
            {
                return false; // 距离太近，无法计算方向
            }
            
            Vector3 toEnemyDir = toEnemy.normalized;
            Vector3 rightDir = Vector3.Cross(Vector3.up, toEnemyDir).normalized; // 右方向（相对于敌人）
            
            // 随机选择左侧或右侧
            float sideSign = UnityEngine.Random.Range(0f, 1f) > 0.5f ? 1f : -1f;
            Vector3 sideDir = rightDir * sideSign; // 侧向方向（世界坐标）
            
            // 检查墙壁
            if (_sensor != null)
            {
                // 将世界方向转换为本地方向
                Vector3 localDir = self.transform.InverseTransformDirection(sideDir);
                bool isLeftMove = localDir.x < -0.5f;
                bool isRightMove = localDir.x > 0.5f;
                
                if ((isLeftMove && _sensor.IsWallLeft) || (isRightMove && _sensor.IsWallRight))
                {
                    // 有墙，尝试另一侧
                    sideSign = -sideSign;
                    sideDir = rightDir * sideSign;
                    localDir = self.transform.InverseTransformDirection(sideDir);
                    isLeftMove = localDir.x < -0.5f;
                    isRightMove = localDir.x > 0.5f;
                    
                    // 如果另一侧也有墙，无法环绕
                    if ((isLeftMove && _sensor.IsWallLeft) || (isRightMove && _sensor.IsWallRight))
                    {
                        return false;
                    }
                }
            }
            
            // 设置输出参数
            strafeDirection = sideDir;
            // 【优化】从配置读取环绕距离，默认1.0米（之前0.4米太短，导致一顿一顿）
            strafeDistance = _behaviorConfig != null ? _behaviorConfig.circlingDistance : 1.0f;
            
            if (_enableDebugLog)
            {
                string sideName = sideSign > 0 ? "右侧" : "左侧";
                Debug.Log($"[MovementStrategy] 🔄 选择环绕行为：当前距离 {currentDist:F2}m，体力 {staminaPercentage * 100f:F1}%，向{sideName}侧移 {strafeDistance:F2}m");
            }
            
            return true;
        }
        
    }
}


