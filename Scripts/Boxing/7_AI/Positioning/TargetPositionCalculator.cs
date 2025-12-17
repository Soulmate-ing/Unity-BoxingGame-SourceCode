using UnityEngine;
using Boxing.Character;
using Boxing.Sensors;
using Boxing.AI.Config;
using Boxing.States;

namespace Boxing.AI.Positioning
{
    /// <summary>
    /// 目标位置计算器
    /// 
    /// 职责：
    /// - 计算移动到可攻击范围内的目标位置
    /// - 考虑环境障碍、移动区域碰撞、角色朝向等因素
    /// - 提供智能重规划功能
    /// 
    /// 从 UtilityAIStrategy 中拆分出的组件，减少主类复杂度
    /// </summary>
    public class TargetPositionCalculator
    {
        private CharacterBase _self;
        private AIBehaviorConfigSO _behaviorConfig;
        private MovementRegionCollisionDetector _collisionDetector;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        public TargetPositionCalculator(CharacterBase self, AIBehaviorConfigSO behaviorConfig, 
            MovementRegionCollisionDetector collisionDetector, bool enableDebugLog = true)
        {
            _self = self;
            _behaviorConfig = behaviorConfig;
            _collisionDetector = collisionDetector;
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 计算目标位置（在可攻击范围内）
        /// 基于敌人位置和最佳攻击距离计算目标位置
        /// </summary>
        /// <param name="currentDist">当前距离</param>
        /// <param name="optimalRange">最佳攻击距离</param>
        /// <param name="sensor">空间感知器</param>
        /// <returns>如果距离不合适需要移动，返回目标位置；否则返回 null</returns>
        public Vector3? CalculateTargetPosition(float currentDist, float optimalRange, SpatialSensor sensor)
        {
            if (_self == null || _self.transform == null || sensor?.Opponent == null)
            {
                return null;
            }

            // 使用配置的距离参数
            float minAttackRange = _behaviorConfig != null ? _behaviorConfig.minAttackRange : 0.7f;
            float maxAttackRange = _behaviorConfig != null ? _behaviorConfig.maxAttackRange : 1.0f;
            float distanceTolerance = _behaviorConfig != null ? _behaviorConfig.distanceTolerance : 0.4f; // 从配置读取容差
            float minSeparation = _behaviorConfig != null ? _behaviorConfig.minSeparationDistance : 0.6f; // 最小分离距离
            
            // 提前声明变量，避免作用域冲突
            Vector3 selfPos = _self.transform.position;
            Vector3 enemyPos = sensor.Opponent.position;
            Vector3 toEnemy = enemyPos - selfPos;
            toEnemy.y = 0; // 忽略垂直方向
            
            if (toEnemy.sqrMagnitude < 0.01f)
            {
                // 距离太近且无法计算方向，返回null
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[TargetPositionCalculator] ⚠️ 距离太近且无法计算方向，无法计算目标位置");
                }
                return null;
            }
            
            Vector3 toEnemyDir = toEnemy.normalized;
            Vector3 rightDir = Vector3.Cross(Vector3.up, toEnemyDir).normalized;
            
            // ==================== 【第一阶段重构】贴脸避让检查 ====================
            // 如果距离小于最小分离距离，强制计算撤退或环绕点
            if (currentDist < minSeparation)
            {
                
                // 策略：如果有后墙 -> 侧向环绕；否则 -> 直线后撤
                if (sensor.IsWallBack)
                {
                    // 计算侧向环绕点（向左或向右）
                    // 优先选择无墙的一侧，或者随机
                    float sign = (sensor.IsWallLeft && !sensor.IsWallRight) ? 1f : 
                                 (!sensor.IsWallLeft && sensor.IsWallRight) ? -1f :
                                 (UnityEngine.Random.value > 0.5f ? 1f : -1f);
                    
                    // 目标点：保持一定距离的侧方点
                    Vector3 circlingPos = enemyPos - toEnemyDir * (optimalRange * 0.8f) + rightDir * sign * 1.0f;
                    circlingPos.y = selfPos.y; // 保持相同高度
                    
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[TargetPositionCalculator] 🔄 贴脸避让（有后墙）：当前距离 {currentDist:F2}m < 最小分离 {minSeparation:F2}m，计算环绕点");
                    }
                    
                    // 对环绕点进行障碍物调整
                    return AdjustTargetPositionForObstacles(circlingPos, selfPos, sensor);
                }
                else
                {
                    // 后撤点：目标在最佳距离的 1.2 倍处
                    Vector3 retreatPos = enemyPos - toEnemyDir * (optimalRange * 1.2f);
                    retreatPos.y = selfPos.y; // 保持相同高度
                    
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[TargetPositionCalculator] 🔙 贴脸避让（无后墙）：当前距离 {currentDist:F2}m < 最小分离 {minSeparation:F2}m，计算后撤点");
                    }
                    
                    // 对后撤点进行障碍物调整
                    return AdjustTargetPositionForObstacles(retreatPos, selfPos, sensor);
                }
            }
            // ==================== 贴脸避让检查结束 ====================
            
            // 计算距离偏差
            float distanceError = Mathf.Abs(currentDist - optimalRange);
            
            // 如果距离偏差在容差范围内，认为距离合适，不需要移动
            if (distanceError <= distanceTolerance)
            {
                return null; // 距离合适，不需要移动
            }
            
            // 如果距离在攻击范围内，即使偏差稍大也认为可以
            if (currentDist >= minAttackRange && currentDist <= maxAttackRange)
            {
                if (distanceError <= distanceTolerance * 1.5f)
                {
                    return null; // 距离在攻击范围内，不需要移动
                }
            }
            
            // 距离不合适，计算目标位置
            // 注意：selfPos, enemyPos, toEnemy, toEnemyDir, rightDir 已在方法开始处声明
            
            // 计算基础目标位置：在敌人周围，距离为最佳攻击距离
            Vector3 baseTargetPos = enemyPos - toEnemyDir * optimalRange;
            baseTargetPos.y = selfPos.y; // 保持相同高度
            
            // 【增强1：考虑侧向位置 - 增强版】
            // 注意：rightDir 已在方法开始处声明
            float lateralWeight = _behaviorConfig != null ? _behaviorConfig.lateralPositionWeight : 0.5f; // 从0.3增加到0.5
            
            // 随机选择左侧或右侧
            float lateralSign = Random.Range(0f, 1f) > 0.5f ? 1f : -1f;
            // 增加侧向偏移量：从 0.3f 增加到 0.5f，使环绕效果更明显
            Vector3 lateralOffset = rightDir * lateralSign * lateralWeight * optimalRange * 0.5f;
            
            // 【增强2：添加随机偏移】
            float randomOffsetRange = _behaviorConfig != null ? _behaviorConfig.randomOffsetRange : 0.2f;
            Vector2 randomOffset2D = Random.insideUnitCircle * randomOffsetRange;
            Vector3 randomOffset = new Vector3(randomOffset2D.x, 0f, randomOffset2D.y);
            
            // 组合所有偏移
            Vector3 targetPos = baseTargetPos + lateralOffset + randomOffset;
            targetPos.y = selfPos.y;
            
            // 【新增：检查并修正目标点是否在敌人后方】
            Vector3 toTargetFromEnemy = targetPos - enemyPos;
            toTargetFromEnemy.y = 0;
            if (toTargetFromEnemy.sqrMagnitude > 0.01f)
            {
                Vector3 enemyForward = -toEnemyDir; // 敌人面向AI的方向
                float dotProduct = Vector3.Dot(enemyForward.normalized, toTargetFromEnemy.normalized);
                
                // 如果目标点在敌人后方（角度>110度，即dotProduct < -0.34）
                if (dotProduct < -0.3f)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[TargetPositionCalculator] 🔄 检测到目标点在敌人后方（角度: {Mathf.Acos(dotProduct) * Mathf.Rad2Deg:F1}度），调整为侧前方");
                    }
                    
                    // 调整到敌人侧前方（随机角度在-60到60度之间）
                    float angle = Random.Range(-60f, 60f) * Mathf.Deg2Rad;
                    Vector3 adjustedDir = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.up) * enemyForward;
                    targetPos = enemyPos - adjustedDir * optimalRange;
                    targetPos.y = selfPos.y;
                    
                    // 重新应用侧向偏移（但幅度稍小，避免过度偏移）
                    lateralOffset = rightDir * lateralSign * lateralWeight * optimalRange * 0.3f;
                    targetPos += lateralOffset;
                    targetPos.y = selfPos.y;
                }
            }
            
            // 【增强3：考虑环境障碍】
            targetPos = AdjustTargetPositionForObstacles(targetPos, selfPos, sensor);
            
            // 【新功能：检查目标位置是否在对手的圆形区域内】
            if (sensor?.Opponent != null)
            {
                float opponentRadius = _behaviorConfig != null ? _behaviorConfig.characterPositionRadius : 0.3f;
                Vector3 opponentPos = sensor.Opponent.position;
                Vector3 toOpponent = targetPos - opponentPos;
                toOpponent.y = 0; // 忽略垂直方向
                float distanceToOpponent = toOpponent.magnitude;
                
                if (distanceToOpponent < opponentRadius)
                {
                    // 目标位置在对手的圆形区域内，需要调整
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[TargetPositionCalculator] ⚠️ 目标位置在对手的圆形区域内（距离: {distanceToOpponent:F3}m < 半径: {opponentRadius:F3}m），正在调整");
                    }
                    
                    // 将目标位置调整到对手圆形区域外
                    Vector3 awayFromOpponent = toOpponent.normalized;
                    if (awayFromOpponent.sqrMagnitude < 0.01f)
                    {
                        // 如果目标位置和对手位置重合，使用从敌人到自己的方向
                        Vector3 toSelf = selfPos - opponentPos;
                        toSelf.y = 0;
                        if (toSelf.sqrMagnitude > 0.01f)
                        {
                            awayFromOpponent = toSelf.normalized;
                        }
                        else
                        {
                            // 如果还是无法确定方向，使用默认方向
                            awayFromOpponent = Vector3.forward;
                        }
                    }
                    
                    // 将目标位置调整到对手圆形区域外，保持与敌人的距离
                    targetPos = opponentPos + awayFromOpponent * (opponentRadius + 0.1f); // 0.1f 是额外安全边距
                    targetPos.y = selfPos.y;
                    
                    // 重新检查环境障碍
                    targetPos = AdjustTargetPositionForObstacles(targetPos, selfPos, sensor);
                    
                    if (_enableDebugLog)
                    {
                        float newDistance = Vector3.Distance(targetPos, opponentPos);
                        Debug.Log($"[TargetPositionCalculator] ✅ 目标位置已调整到对手圆形区域外 - 新距离: {newDistance:F3}m");
                    }
                }
            }
            
            // 【新策略：矩形移动区域重叠检测】
            if (_collisionDetector != null && sensor.Opponent != null)
            {
                Vector3 opponentStartPos = sensor.Opponent.position;
                Vector3? opponentTargetPos = GetOpponentTargetPosition(sensor.Opponent);
                
                // 【降低严格程度】默认值已降低：characterWidth从0.5f→0.25f, safetyMargin从0.2f→0.1f
                float characterWidth = _behaviorConfig != null ? _behaviorConfig.characterWidth : 0.25f;
                float safetyMargin = _behaviorConfig != null ? _behaviorConfig.movementRegionSafetyMargin : 0.1f;
                
                // 检查移动区域是否重叠
                bool overlaps = _collisionDetector.CheckMovementRegionOverlap(
                    selfPos, targetPos, opponentStartPos, opponentTargetPos, 
                    characterWidth, safetyMargin);
                
                if (overlaps)
                {
                    // 检测到重叠，尝试重规划
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[TargetPositionCalculator] 🔄 检测到移动区域重叠，尝试重规划目标位置");
                    }
                    
                    Vector3? alternativePos = _collisionDetector.TryFindAlternativeTargetPosition(
                        targetPos, selfPos, enemyPos, sensor,
                        characterWidth, safetyMargin, minAttackRange, maxAttackRange);
                    
                    if (alternativePos.HasValue)
                    {
                        targetPos = alternativePos.Value;
                        targetPos = AdjustTargetPositionForObstacles(targetPos, selfPos, sensor);
                    }
                    else
                    {
                        if (_enableDebugLog)
                        {
                            Debug.LogWarning($"[TargetPositionCalculator] ⚠️ 重规划失败，无法找到不重叠的目标位置，拒绝移动");
                        }
                        return null;
                    }
                }
            }
            
            // 检查目标位置是否在攻击范围内
            float targetDist = Vector3.Distance(targetPos, enemyPos);
            if (targetDist < minAttackRange || targetDist > maxAttackRange)
            {
                // 调整到范围内
                Vector3 adjustedDir = (targetPos - enemyPos).normalized;
                if (adjustedDir.sqrMagnitude < 0.01f)
                {
                    adjustedDir = toEnemyDir;
                }
                
                if (targetDist < minAttackRange)
                {
                    targetPos = enemyPos + adjustedDir * minAttackRange;
                }
                else
                {
                    targetPos = enemyPos + adjustedDir * maxAttackRange;
                }
                targetPos.y = selfPos.y;
                
                targetPos = AdjustTargetPositionForObstacles(targetPos, selfPos, sensor);
            }
            
            // 【新功能：再次检查调整后的目标位置是否在对手的圆形区域内】
            if (sensor?.Opponent != null)
            {
                float opponentRadius = _behaviorConfig != null ? _behaviorConfig.characterPositionRadius : 0.3f;
                Vector3 opponentPos = sensor.Opponent.position;
                Vector3 toOpponent = targetPos - opponentPos;
                toOpponent.y = 0;
                float distanceToOpponent = toOpponent.magnitude;
                
                if (distanceToOpponent < opponentRadius)
                {
                    // 调整后的目标位置仍在对手的圆形区域内，再次调整
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[TargetPositionCalculator] ⚠️ 调整后的目标位置仍在对手的圆形区域内（距离: {distanceToOpponent:F3}m < 半径: {opponentRadius:F3}m），再次调整");
                    }
                    
                    Vector3 awayFromOpponent = toOpponent.normalized;
                    if (awayFromOpponent.sqrMagnitude < 0.01f)
                    {
                        Vector3 toSelf = selfPos - opponentPos;
                        toSelf.y = 0;
                        if (toSelf.sqrMagnitude > 0.01f)
                        {
                            awayFromOpponent = toSelf.normalized;
                        }
                        else
                        {
                            awayFromOpponent = Vector3.forward;
                        }
                    }
                    
                    targetPos = opponentPos + awayFromOpponent * (opponentRadius + 0.1f);
                    targetPos.y = selfPos.y;
                    targetPos = AdjustTargetPositionForObstacles(targetPos, selfPos, sensor);
                }
            }
            
            // 【修复：考虑角色面朝方向】
            targetPos = AdjustTargetPositionForFacing(targetPos, selfPos, enemyPos, optimalRange, minAttackRange, maxAttackRange);
            
            return targetPos;
        }

        /// <summary>
        /// 调整目标位置以避开环境障碍
        /// </summary>
        private Vector3 AdjustTargetPositionForObstacles(Vector3 targetPos, Vector3 selfPos, SpatialSensor sensor)
        {
            if (sensor == null)
            {
                return targetPos;
            }

            float obstacleCheckDist = _behaviorConfig != null ? _behaviorConfig.obstacleCheckDistance : 0.5f;
            
            if (obstacleCheckDist <= 0f)
            {
                return targetPos;
            }
            
            LayerMask obstacleLayer = _behaviorConfig != null && _behaviorConfig.obstacleLayer.value != 0 
                ? _behaviorConfig.obstacleLayer 
                : sensor.WallLayer;

            Vector3 toTarget = targetPos - selfPos;
            toTarget.y = 0;
            
            if (toTarget.sqrMagnitude < 0.01f)
            {
                return targetPos;
            }

            Vector3 toTargetDir = toTarget.normalized;
            Vector3 checkOrigin = selfPos + Vector3.up;
            bool hasObstacle = UnityEngine.Physics.Raycast(checkOrigin, toTargetDir, obstacleCheckDist, obstacleLayer);
            
            if (!hasObstacle)
            {
                return targetPos;
            }

            // 有障碍物，尝试调整位置
            Vector3 rightDir = Vector3.Cross(Vector3.up, toTargetDir).normalized;
            
            // 尝试右侧
            Vector3 rightOffset = rightDir * obstacleCheckDist * 0.5f;
            Vector3 rightPos = targetPos + rightOffset;
            rightPos.y = selfPos.y;
            
            Vector3 toRight = rightPos - selfPos;
            toRight.y = 0;
            if (toRight.sqrMagnitude > 0.01f)
            {
                Vector3 toRightDir = toRight.normalized;
                bool hasRightObstacle = UnityEngine.Physics.Raycast(checkOrigin, toRightDir, obstacleCheckDist, obstacleLayer);
                if (!hasRightObstacle)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[TargetPositionCalculator] 🔄 目标位置有障碍物，调整到右侧位置");
                    }
                    return rightPos;
                }
            }
            
            // 尝试左侧
            Vector3 leftOffset = -rightDir * obstacleCheckDist * 0.5f;
            Vector3 leftPos = targetPos + leftOffset;
            leftPos.y = selfPos.y;
            
            Vector3 toLeft = leftPos - selfPos;
            toLeft.y = 0;
            if (toLeft.sqrMagnitude > 0.01f)
            {
                Vector3 toLeftDir = toLeft.normalized;
                bool hasLeftObstacle = UnityEngine.Physics.Raycast(checkOrigin, toLeftDir, obstacleCheckDist, obstacleLayer);
                if (!hasLeftObstacle)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[TargetPositionCalculator] 🔄 目标位置有障碍物，调整到左侧位置");
                    }
                    return leftPos;
                }
            }
            
            // 左右都有障碍物，尝试后退
            Vector3 backOffset = -toTargetDir * obstacleCheckDist * 0.3f;
            Vector3 backPos = targetPos + backOffset;
            backPos.y = selfPos.y;
            
            if (_enableDebugLog)
            {
                Debug.Log($"[TargetPositionCalculator] ⚠️ 目标位置周围有障碍物，调整到后退位置");
            }
            return backPos;
        }

        /// <summary>
        /// 调整目标位置以确保在角色前方
        /// </summary>
        private Vector3 AdjustTargetPositionForFacing(Vector3 targetPos, Vector3 selfPos, Vector3 enemyPos, 
            float optimalRange, float minAttackRange, float maxAttackRange)
        {
            Vector3 toTarget = targetPos - selfPos;
            toTarget.y = 0;
            if (toTarget.sqrMagnitude < 0.01f)
            {
                return targetPos;
            }
            
            Vector3 toTargetDir = toTarget.normalized;
            Vector3 selfForward = _self.Forward;
            
            float angleToTarget = Vector3.Angle(selfForward, toTargetDir);
            
            // 如果目标在角色后方（> 90度），需要调整
            if (angleToTarget > 90f)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[TargetPositionCalculator] 🔄 检测到目标位置在角色后方（角度: {angleToTarget:F1}度），开始调整");
                }
                
                Vector3 fromTargetToEnemy = enemyPos - targetPos;
                fromTargetToEnemy.y = 0;
                
                if (fromTargetToEnemy.sqrMagnitude > 0.01f)
                {
                    Vector3 fromTargetToEnemyDir = fromTargetToEnemy.normalized;
                    float angleFromTargetToEnemy = Vector3.Angle(selfForward, fromTargetToEnemyDir);
                    
                    if (angleFromTargetToEnemy > 90f)
                    {
                        // 目标位置会导致背对背，需要调整
                        Vector3 selfRightDir = Vector3.Cross(Vector3.up, selfForward).normalized;
                        Vector3 localToTarget = _self.transform.InverseTransformPoint(targetPos);
                        
                        Vector3 forwardOffset = selfForward * optimalRange * 0.5f;
                        Vector3 adjustedLateralOffset = selfRightDir * localToTarget.x * 0.5f;
                        
                        targetPos = selfPos + forwardOffset + adjustedLateralOffset;
                        targetPos.y = selfPos.y;
                        
                        // 验证新位置是否在攻击范围内
                        float newDist = Vector3.Distance(targetPos, enemyPos);
                        if (newDist < minAttackRange || newDist > maxAttackRange)
                        {
                            targetPos = enemyPos - selfForward * optimalRange;
                            targetPos.y = selfPos.y;
                        }
                        
                        // 再次验证调整后的目标位置是否在角色前方
                        Vector3 toNewTarget = targetPos - selfPos;
                        toNewTarget.y = 0;
                        if (toNewTarget.sqrMagnitude > 0.01f)
                        {
                            Vector3 toNewTargetDir = toNewTarget.normalized;
                            float newAngle = Vector3.Angle(selfForward, toNewTargetDir);
                            
                            if (newAngle > 90f)
                            {
                                // 直接使用角色朝向 + 最佳攻击距离
                                targetPos = selfPos + selfForward * optimalRange;
                                targetPos.y = selfPos.y;
                                
                                float distToEnemy = Vector3.Distance(targetPos, enemyPos);
                                if (distToEnemy < minAttackRange || distToEnemy > maxAttackRange)
                                {
                                    Vector3 toEnemyFromNewPos = enemyPos - targetPos;
                                    toEnemyFromNewPos.y = 0;
                                    if (toEnemyFromNewPos.sqrMagnitude > 0.01f)
                                    {
                                        targetPos = enemyPos - toEnemyFromNewPos.normalized * optimalRange;
                                        targetPos.y = selfPos.y;
                                    }
                                }
                            }
                            
                            if (_enableDebugLog)
                            {
                                float finalAngle = Vector3.Angle(selfForward, (targetPos - selfPos).normalized);
                                Debug.Log($"[TargetPositionCalculator] ✅ 目标位置已调整到角色前方，新角度: {finalAngle:F1}度");
                            }
                        }
                    }
                    else
                    {
                        if (_enableDebugLog)
                        {
                            Debug.Log($"[TargetPositionCalculator] ℹ️ 目标位置在后方，但从目标位置面向敌人时角色在前方（角度: {angleFromTargetToEnemy:F1}度），接受此位置");
                        }
                    }
                }
            }
            
            return targetPos;
        }

        /// <summary>
        /// 获取对手的目标位置（如果对手也在移动状态）
        /// </summary>
        private Vector3? GetOpponentTargetPosition(Transform opponent)
        {
            if (opponent == null)
            {
                return null;
            }

            CharacterBase opponentCharacter = null;
            
            var aiController = opponent.GetComponent<AICharacterController>();
            if (aiController != null)
            {
                opponentCharacter = aiController.Character;
            }
            else
            {
                var playerController = opponent.GetComponent<PlayerCharacterController>();
                if (playerController != null)
                {
                    opponentCharacter = playerController.Character;
                }
            }

            if (opponentCharacter == null || opponentCharacter.StateMachine == null)
            {
                return null;
            }

            var opponentState = opponentCharacter.StateMachine.GetCurrentState();
            if (opponentState is MoveState moveState)
            {
                return moveState.TargetPosition;
            }

            return null;
        }
    }
}
