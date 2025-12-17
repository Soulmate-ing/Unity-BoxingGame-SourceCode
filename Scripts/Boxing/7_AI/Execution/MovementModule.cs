using UnityEngine;
using Boxing.Character;
using Boxing.Commands;
using Boxing.AI.CommandCreation;
using Boxing.AI.Positioning;
using Boxing.Sensors;

namespace Boxing.AI.Execution
{
    /// <summary>
    /// 移动执行模块
    /// 
    /// 职责：
    /// - 移动行为原子化
    /// - 封装常用的移动执行模式
    /// - 提供统一的移动执行接口
    /// - 与CommandFactoryAdapter和TargetPositionCalculator协作
    /// </summary>
    public class MovementModule
    {
        private TargetPositionCalculator _targetPositionCalculator;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="targetPositionCalculator">目标位置计算器（可选）</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public MovementModule(TargetPositionCalculator targetPositionCalculator = null, bool enableDebugLog = true)
        {
            _targetPositionCalculator = targetPositionCalculator;
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 移动到目标距离
        /// 计算目标位置并创建移动命令
        /// </summary>
        /// <param name="targetDistance">目标距离（米）</param>
        /// <param name="self">自身角色</param>
        /// <param name="opponent">对手角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <returns>移动命令，如果创建失败则返回null</returns>
        public ICommand MoveToDistance(float targetDistance, CharacterBase self, CharacterBase opponent, ICommandFactory commandFactory)
        {
            if (self == null || opponent == null || commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MovementModule] ⚠️ MoveToDistance: 参数为null");
                }
                return null;
            }

            // 计算目标位置
            Vector3? targetPos = null;

            // 优先使用TargetPositionCalculator（如果可用）
            if (_targetPositionCalculator != null && self.Sensor != null)
            {
                float currentDist = Vector3.Distance(self.transform.position, opponent.transform.position);
                targetPos = _targetPositionCalculator.CalculateTargetPosition(currentDist, targetDistance, self.Sensor);
            }
            else
            {
                // 简单计算：在对手周围，距离为targetDistance
                Vector3 selfPos = self.transform.position;
                Vector3 enemyPos = opponent.transform.position;
                Vector3 toEnemy = (enemyPos - selfPos).normalized;
                toEnemy.y = 0; // 忽略垂直方向

                if (toEnemy.sqrMagnitude > 0.01f)
                {
                    Vector3 calculatedPos = enemyPos - toEnemy * targetDistance;
                    calculatedPos.y = selfPos.y; // 保持相同高度
                    targetPos = calculatedPos;
                }
            }

            if (!targetPos.HasValue)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MovementModule] ⚠️ MoveToDistance: 无法计算目标位置");
                }
                return null;
            }

            // 创建移动命令（传入opponent用于路径检测）
            return MoveToPosition(targetPos.Value, self, commandFactory, opponent);
        }

        /// <summary>
        /// 移动到指定位置
        /// 封装CommandFactoryAdapter.CreateMoveCommandToTarget()
        /// 如果路径上有敌人，自动环绕绕过
        /// </summary>
        /// <param name="targetPosition">目标位置（世界坐标）</param>
        /// <param name="self">自身角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <param name="opponent">对手角色（可选，用于路径检测）</param>
        /// <returns>移动命令，如果创建失败则返回null</returns>
        public ICommand MoveToPosition(Vector3 targetPosition, CharacterBase self, ICommandFactory commandFactory, CharacterBase opponent = null)
        {
            if (self == null || commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MovementModule] ⚠️ MoveToPosition: 参数为null");
                }
                return null;
            }

            Vector3 finalTargetPosition = targetPosition;

            // 如果提供了对手，检测路径上是否有敌人
            if (opponent != null && self.transform != null && opponent.transform != null)
            {
                Vector3? bypassPosition = CheckPathAndCalculateBypass(self.transform.position, targetPosition, opponent, self);
                if (bypassPosition.HasValue)
                {
                    finalTargetPosition = bypassPosition.Value;
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[MovementModule] 🔄 检测到路径上有敌人，使用环绕路径绕过");
                    }
                }
            }

            // 使用CommandFactoryAdapter创建移动命令
            if (commandFactory is CommandFactoryAdapter adapter)
            {
                ICommand moveCommand = adapter.CreateMoveCommandToTarget(finalTargetPosition);
                if (moveCommand != null)
                {
                    if (_enableDebugLog)
                    {
                        float distance = Vector3.Distance(self.transform.position, finalTargetPosition);
                        Debug.Log($"[MovementModule] 📍 移动到位置: 距离 {distance:F2}m");
                    }
                    return moveCommand;
                }
            }

            if (_enableDebugLog)
            {
                Debug.LogWarning("[MovementModule] ⚠️ MoveToPosition: 无法创建移动命令（CommandFactory不是CommandFactoryAdapter）");
            }
            return null;
        }

        /// <summary>
        /// 侧移
        /// 创建侧移命令
        /// </summary>
        /// <param name="direction">侧移方向（世界坐标）</param>
        /// <param name="self">自身角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <param name="distance">移动距离（米），默认0.4m</param>
        /// <returns>移动命令，如果创建失败则返回null</returns>
        public ICommand Strafe(Vector3 direction, CharacterBase self, ICommandFactory commandFactory, float distance = 0.4f)
        {
            if (self == null || commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MovementModule] ⚠️ Strafe: 参数为null");
                }
                return null;
            }

            // 检查墙壁（如果Sensor可用）
            if (self.Sensor != null)
            {
                Vector3 localDir = self.transform.InverseTransformDirection(direction);
                bool isLeftMove = localDir.x < -0.5f;
                bool isRightMove = localDir.x > 0.5f;

                if ((isLeftMove && self.Sensor.IsWallLeft) || (isRightMove && self.Sensor.IsWallRight))
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log("[MovementModule] ⚠️ Strafe: 检测到墙壁，取消侧移");
                    }
                    return null;
                }
            }

            // 创建侧移命令（使用方向+距离的方式）
            // 注意：这里需要找到对应的移动动作配置，或者使用MoveCommand的方向+距离构造函数
            // 简化处理：使用CommandFactoryAdapter的CreateMoveCommand方法需要ActionConfigSO
            // 这里暂时返回null，实际使用时需要传入对应的移动动作配置
            if (_enableDebugLog)
            {
                Debug.LogWarning("[MovementModule] ⚠️ Strafe: 需要ActionConfigSO，当前实现不支持纯方向侧移");
            }
            return null;
        }

        /// <summary>
        /// 持续维持目标距离
        /// 帧级检查距离偏差，自动调整位置
        /// </summary>
        /// <param name="targetRange">目标距离（米）</param>
        /// <param name="self">自身角色</param>
        /// <param name="opponent">对手角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <param name="tolerance">距离容差（米），默认0.2m</param>
        /// <returns>如果需要调整距离，返回移动命令；否则返回null</returns>
        public ICommand MaintainRange(float targetRange, CharacterBase self, CharacterBase opponent, ICommandFactory commandFactory, float tolerance = 0.2f)
        {
            if (self == null || opponent == null || commandFactory == null)
            {
                return null;
            }

            // 计算当前距离
            float currentDist = Vector3.Distance(self.transform.position, opponent.transform.position);
            float distanceError = Mathf.Abs(currentDist - targetRange);

            // 如果距离偏差在容差范围内，不需要调整
            if (distanceError <= tolerance)
            {
                return null;
            }

            // 距离偏差过大，需要调整
            if (_enableDebugLog)
            {
                Debug.Log($"[MovementModule] 📏 维持距离: 当前 {currentDist:F2}m, 目标 {targetRange:F2}m, 偏差 {distanceError:F2}m");
            }

            return MoveToDistance(targetRange, self, opponent, commandFactory);
        }

        /// <summary>
        /// 检测路径上是否有敌人，并计算环绕路径
        /// </summary>
        /// <param name="startPos">起始位置</param>
        /// <param name="targetPos">目标位置</param>
        /// <param name="opponent">对手角色</param>
        /// <param name="self">自身角色</param>
        /// <param name="pathWidth">路径宽度（米），默认0.5m</param>
        /// <param name="bypassDistance">环绕距离（米），默认0.6m</param>
        /// <returns>如果需要环绕，返回环绕后的目标位置；否则返回null</returns>
        private Vector3? CheckPathAndCalculateBypass(Vector3 startPos, Vector3 targetPos, CharacterBase opponent, CharacterBase self, float pathWidth = 0.5f, float bypassDistance = 0.6f)
        {
            if (opponent == null || opponent.transform == null || self == null || self.transform == null)
            {
                return null;
            }

            Vector3 enemyPos = opponent.transform.position;
            enemyPos.y = startPos.y; // 保持相同高度

            // 计算移动路径的方向和长度
            Vector3 pathDir = targetPos - startPos;
            pathDir.y = 0; // 忽略垂直方向
            float pathLength = pathDir.magnitude;

            if (pathLength < 0.1f)
            {
                return null; // 路径太短，不需要检测
            }

            Vector3 pathDirNormalized = pathDir.normalized;

            // 计算敌人到路径的最短距离
            Vector3 toEnemy = enemyPos - startPos;
            toEnemy.y = 0;
            float projection = Vector3.Dot(toEnemy, pathDirNormalized);
            
            // 如果投影在路径范围内（0到pathLength之间），说明敌人可能在路径上
            if (projection >= 0 && projection <= pathLength)
            {
                // 计算路径上距离敌人最近的点
                Vector3 closestPointOnPath = startPos + pathDirNormalized * projection;
                
                // 计算敌人到路径的垂直距离
                Vector3 toClosestPoint = enemyPos - closestPointOnPath;
                toClosestPoint.y = 0;
                float distanceToPath = toClosestPoint.magnitude;

                // 考虑敌人的碰撞半径（假设为0.5m）和路径宽度
                float enemyRadius = 0.5f;
                float totalRadius = pathWidth * 0.5f + enemyRadius;

                // 如果敌人距离路径太近，需要环绕
                if (distanceToPath < totalRadius)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[MovementModule] ⚠️ 检测到路径上有敌人: 距离路径 {distanceToPath:F2}m < 阈值 {totalRadius:F2}m");
                    }

                    // 计算环绕路径
                    return CalculateBypassPath(startPos, targetPos, enemyPos, self, bypassDistance);
                }
            }

            return null; // 路径上没有敌人，不需要环绕
        }

        /// <summary>
        /// 计算环绕路径
        /// 通过侧移绕过敌人
        /// </summary>
        /// <param name="startPos">起始位置</param>
        /// <param name="targetPos">原始目标位置</param>
        /// <param name="enemyPos">敌人位置</param>
        /// <param name="self">自身角色</param>
        /// <param name="bypassDistance">环绕距离（米）</param>
        /// <returns>环绕后的目标位置</returns>
        private Vector3 CalculateBypassPath(Vector3 startPos, Vector3 targetPos, Vector3 enemyPos, CharacterBase self, float bypassDistance)
        {
            // 计算从起始位置到目标位置的方向
            Vector3 toTarget = targetPos - startPos;
            toTarget.y = 0;
            Vector3 toTargetDir = toTarget.normalized;

            // 计算从敌人到起始位置的方向
            Vector3 toEnemy = enemyPos - startPos;
            toEnemy.y = 0;
            Vector3 toEnemyDir = toEnemy.normalized;

            // 计算侧向方向（垂直于路径方向）
            Vector3 rightDir = Vector3.Cross(Vector3.up, toTargetDir).normalized;

            // 判断应该从左侧还是右侧绕过
            // 计算敌人在路径的哪一侧
            Vector3 toEnemyFromStart = enemyPos - startPos;
            toEnemyFromStart.y = 0;
            float side = Vector3.Dot(Vector3.Cross(toTargetDir, toEnemyFromStart.normalized), Vector3.up);

            // 如果side > 0，敌人在右侧，应该从左侧绕过
            // 如果side < 0，敌人在左侧，应该从右侧绕过
            Vector3 bypassDir = side > 0 ? -rightDir : rightDir;

            // 计算环绕点：在敌人周围，距离为bypassDistance
            Vector3 bypassPoint = enemyPos + bypassDir * bypassDistance;
            bypassPoint.y = startPos.y; // 保持相同高度

            // 检查墙壁（如果Sensor可用）
            if (self.Sensor != null)
            {
                Vector3 localBypassDir = self.transform.InverseTransformDirection(bypassDir);
                bool isLeftBypass = localBypassDir.x < -0.5f;
                bool isRightBypass = localBypassDir.x > 0.5f;

                if ((isLeftBypass && self.Sensor.IsWallLeft) || (isRightBypass && self.Sensor.IsWallRight))
                {
                    // 有墙，尝试从另一侧绕过
                    bypassDir = -bypassDir;
                    bypassPoint = enemyPos + bypassDir * bypassDistance;
                    bypassPoint.y = startPos.y;

                    if (_enableDebugLog)
                    {
                        Debug.Log("[MovementModule] 🔄 检测到墙壁，从另一侧绕过");
                    }
                }
            }

            // 计算最终目标位置：绕过敌人后，继续朝向原始目标位置
            // 策略：使用环绕点作为中间目标，但确保绕过敌人后能够继续朝向原始目标
            Vector3 finalTarget = bypassPoint;

            // 计算绕过点到原始目标的方向
            Vector3 fromBypassToTarget = targetPos - bypassPoint;
            fromBypassToTarget.y = 0;
            float remainingDist = fromBypassToTarget.magnitude;

            // 如果绕过后距离目标还比较远，计算一个更远的位置，确保绕过敌人
            if (remainingDist > bypassDistance * 0.5f)
            {
                // 计算一个中间位置：绕过点 + 朝向目标的方向 * 一段距离
                // 这样可以让角色绕过敌人后继续朝向目标移动
                Vector3 fromBypassToTargetDir = fromBypassToTarget.normalized;
                float extendDistance = Mathf.Min(remainingDist * 0.5f, bypassDistance);
                finalTarget = bypassPoint + fromBypassToTargetDir * extendDistance;
                finalTarget.y = startPos.y; // 保持相同高度
            }

            if (_enableDebugLog)
            {
                float bypassDist = Vector3.Distance(startPos, finalTarget);
                Debug.Log($"[MovementModule] 🔄 计算环绕路径: 绕过距离 {bypassDistance:F2}m, 总距离 {bypassDist:F2}m");
            }

            return finalTarget;
        }
    }
}


