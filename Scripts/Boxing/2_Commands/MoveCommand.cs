using UnityEngine;
using Boxing.Character;
using Boxing.States;
using Boxing.Sensors;

namespace Boxing.Commands
{
    /// <summary>
    /// 移动命令 (v1.0 Foundation)
    /// 
    /// 职责：
    /// - 检查环境（墙壁、距离）和角色状态
    /// - 消耗资源（体力、冷却）
    /// - 执行参数化物理驱动移动（通过 MoveState 和 HybridAnimationPhysicsController）
    /// 
    /// 这是新的参数化移动系统，接收纯粹的数学参数（方向、距离），
    /// 通过 MoveState 和 HybridAnimationPhysicsController 实现物理驱动的移动。
    /// </summary>
    public class MoveCommand : ICommand
    {
        // =======================================================
        // A. 依赖的数据模型/变量 (内部引用)
        // =======================================================
        
        /// <summary>
        /// 世界坐标下的移动方向（归一化）
        /// </summary>
        private readonly Vector3 _direction;
        
        /// <summary>
        /// 移动距离（米）
        /// </summary>
        private float _distance;

        /// <summary>
        /// 目标位置（在可攻击范围内，可选）
        /// 如果设置了目标位置，移动会朝向该位置，到达后决策下一步
        /// </summary>
        private Vector3? _targetPosition;
        
        /// <summary>
        /// 是否为环绕移动（Strafe）
        /// 环绕移动使用方向+距离，不使用目标位置，不调用 TargetPositionCalculator
        /// </summary>
        private bool _isStrafe;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;

        #region Constants

        /// <summary>
        /// 最小分离距离常量（用于防止移动后与对手距离过近）
        /// </summary>
        private const float c_OverrideMinSeparationDistance = 0.5f;

        #endregion
        
        // =======================================================
        // B. 核心属性 (ICommand 接口实现)
        // =======================================================
        
        /// <summary>
        /// 命令的唯一标识符
        /// </summary>
        public string Id { get; }
        
        /// <summary>
        /// 命令的优先级（用于冲突仲裁）
        /// 移动命令优先级：10（比 Idle(0) 高，比 Attack(20) 低，防止打断出拳）
        /// </summary>
        public int Priority { get; }
        
        /// <summary>
        /// 执行所需的体力成本（动态计算，基于距离）
        /// </summary>
        public float StaminaCost { get; private set; }
        
        /// <summary>
        /// 执行后的冷却时长
        /// </summary>
        public float Cooldown { get; }
        
        // =======================================================
        // C. 构造函数
        // =======================================================
        
        /// <summary>
        /// 初始化移动命令（参数化版本 - v1.0 Foundation）
        /// 
        /// 接收纯粹的数学参数（方向、距离），实现参数化物理驱动移动
        /// </summary>
        /// <param name="direction">世界坐标下的移动方向（归一化）</param>
        /// <param name="distance">移动距离（米）</param>
        /// <param name="isStrafe">是否为环绕移动（Strafe），默认false</param>
        public MoveCommand(Vector3 direction, float distance, bool isStrafe = false)
        {
            _direction = direction.normalized;
            _distance = distance;
            _targetPosition = null; // 默认不设置目标位置
            _isStrafe = isStrafe; // 标记是否为环绕移动
            
            // 参数化移动的固定属性
            Id = isStrafe ? "Move_Strafe" : "Move_Parametric";
            Priority = 10; // 移动命令固定优先级
            Cooldown = 0.1f; // 极短冷却防止连发
            // StaminaCost 将在 Execute 时动态计算
        }

        /// <summary>
        /// 初始化移动命令（带目标位置版本）
        /// 
        /// 移动到可攻击范围内的目标位置，到达后决策下一步
        /// </summary>
        /// <param name="targetPosition">目标位置（世界坐标）</param>
        public MoveCommand(Vector3 targetPosition)
        {
            _targetPosition = targetPosition;
            _direction = Vector3.zero; // 将在 Execute 时计算
            _distance = 0f; // 将在 Execute 时计算
            
            // 参数化移动的固定属性
            Id = "Move_ToTarget";
            Priority = 10;
            Cooldown = 0.1f;
        }
        
        // =======================================================
        // D. 核心方法 (ICommand 接口实现)
        // =======================================================
        
        /// <summary>
        /// 检查角色状态和环境（墙壁、距离）
        /// 
        /// 【职责划分】CanExecute() 只检查状态机状态和环境，不检查资源（体力、冷却）
        /// 资源检查由 CommandProcessor 统一负责，避免重复检查
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        /// <returns>是否可以执行</returns>
        public bool CanExecute(CharacterBase source)
        {
            if (source == null)
            {
                return false;
            }
            
            // 检查体力（使用固定值，因为持续移动没有固定时间）
            float cost = 5.0f; // 固定体力消耗
            if (!source.StaminaSystem.CanConsume(cost))
            {
                return false;
            }
            
            // 1. 检查角色状态（Stun/KO）
            if (!CheckCharacterState(source))
            {
                return false;
            }
            
            // 2. 检查环境（墙壁、距离）
            if (!CheckEnvironment(source))
            {
                return false;
            }
            
            return true;
        }
        
        /// <summary>
        /// 消耗资源并执行移动
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        public void Execute(CharacterBase source)
        {
            if (source == null)
            {
                Debug.LogError("[MoveCommand] 执行命令失败：角色为空");
                return;
            }
            
            ExecuteParametricMovement(source);
        }
        
        /// <summary>
        /// 执行参数化移动（v1.0 Foundation）
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        private void ExecuteParametricMovement(CharacterBase source)
        {
            // 1. 获取移动速度（从配置读取）
            float speed = source.Stats.MoveSpeed;
            if (speed <= 0.1f)
            {
                speed = 2.5f; // 安全校验：如果速度无效，使用默认值
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[MoveCommand] ⚠️ 移动速度无效，使用默认值: {speed}米/秒");
                }
            }

            // 2. 如果设置了目标位置，计算方向和距离
            Vector3 moveDirection = _direction;
            Vector3? targetPos = _targetPosition;
            
            if (_targetPosition.HasValue && source.transform != null)
            {
                // 计算到目标位置的方向和距离
                Vector3 toTarget = _targetPosition.Value - source.transform.position;
                toTarget.y = 0; // 忽略垂直方向
                
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    moveDirection = toTarget.normalized;
                    _distance = toTarget.magnitude;
                    
                    // 【修复】验证并调整移动方向，确保在角色前方
                    Vector3 characterForward = source.Forward; // 使用 CharacterBase.Forward 属性
                    float angleToMove = Vector3.Angle(characterForward, moveDirection);
                    
                    if (angleToMove > 90f)
                    {
                        // 移动方向在角色后方，需要调整目标位置
                        if (_enableDebugLog)
                        {
                            Debug.LogWarning($"[MoveCommand] ⚠️ 检测到移动方向在角色后方（角度: {angleToMove:F1}度），正在调整目标位置");
                        }
                        
                        // 调整目标位置到角色前方
                        Vector3 selfPos = source.transform.position;
                        Vector3 selfRightDir = Vector3.Cross(Vector3.up, characterForward).normalized;
                        
                        // 计算目标位置相对于角色的本地坐标
                        Vector3 localToTarget = source.transform.InverseTransformPoint(_targetPosition.Value);
                        
                        // 如果目标在后方（z < 0），将其投影到前方
                        if (localToTarget.z < 0)
                        {
                            // 保持与敌人的距离（如果有敌人），但调整到前方
                            float optimalRange = 0.85f; // 默认最佳攻击距离
                            
                            // 尝试从传感器获取敌人位置，计算合适的距离
                            if (source.Sensor?.Opponent != null)
                            {
                                Vector3 enemyPos = source.Sensor.Opponent.position;
                                float currentDist = Vector3.Distance(selfPos, enemyPos);
                                optimalRange = Mathf.Clamp(currentDist, 0.7f, 1.0f); // 限制在合理范围内
                            }
                            
                            // 计算一个在角色前方、且保持侧向偏移的位置
                            Vector3 forwardOffset = characterForward * optimalRange * 0.5f; // 向前移动
                            Vector3 lateralOffset = selfRightDir * localToTarget.x * 0.5f; // 保持侧向
                            
                            Vector3 adjustedTargetPos = selfPos + forwardOffset + lateralOffset;
                            adjustedTargetPos.y = selfPos.y;
                            
                            // 更新目标位置和移动方向
                            _targetPosition = adjustedTargetPos;
                            Vector3 toAdjustedTarget = adjustedTargetPos - selfPos;
                            toAdjustedTarget.y = 0;
                            
                            if (toAdjustedTarget.sqrMagnitude > 0.01f)
                            {
                                moveDirection = toAdjustedTarget.normalized;
                                _distance = toAdjustedTarget.magnitude;
                                
                                if (_enableDebugLog)
                                {
                                    float newAngle = Vector3.Angle(characterForward, moveDirection);
                                    Debug.Log($"[MoveCommand] ✅ 目标位置已调整到角色前方，新角度: {newAngle:F1}度");
                                }
                            }
                        }
                    }
                }
                else
                {
                    // 已经在目标位置，直接返回待机状态
                    if (_enableDebugLog)
                    {
                        Debug.Log("[MoveCommand] ✅ 已在目标位置，切换到待机状态");
                    }
                    return;
                }
            }

            // 3. 扣除体力（改为固定值，因为持续移动没有固定时间）
            // 使用一个基础值，后续可以改为按时间消耗
            float cost = 5.0f; // 固定体力消耗
            if (!source.StaminaSystem.CanConsume(cost))
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MoveCommand] ⚠️ 体力不足，无法移动");
                }
                return;
            }
            source.StaminaSystem.Consume(cost);

            // 4. 启动移动状态（持续移动，无时间限制）
            float rotationSpeed = source.Stats.RotationSpeed;
            if (rotationSpeed <= 0.1f)
            {
                rotationSpeed = 360f; // 安全校验：如果旋转速度无效，使用默认值
            }

            // 【优化】如果是环绕移动，不传递目标位置，避免 TargetPositionCalculator 重新计算
            // 环绕移动使用方向+距离，由 MoveState 直接执行，不进行目标位置调整
            Vector3? finalTargetPos = _isStrafe ? null : targetPos;
            float strafeDistance = _isStrafe ? _distance : 0f;
            
            MoveState moveState = new MoveState(source, moveDirection, speed, rotationSpeed, finalTargetPos, _isStrafe, strafeDistance);
            source.StateMachine.ChangeState(moveState);

            if (_enableDebugLog)
            {
                if (targetPos.HasValue)
                {
                    Debug.Log($"[MoveCommand] ✅ 执行移动到目标位置 - 目标: {targetPos.Value}, 方向: {moveDirection}, 速度: {speed:F2}米/秒, 距离: {_distance:F2}米");
                }
                else
                {
                    Debug.Log($"[MoveCommand] ✅ 执行持续移动 - 方向: {moveDirection}, 速度: {speed:F2}米/秒, 体力消耗: {cost:F1}");
                }
            }
        }

        #region Private Helper Methods
        
        /// <summary>
        /// 检查角色状态（如是否 Stun/KO）
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        /// <returns>如果角色状态允许执行命令返回 true</returns>
        private bool CheckCharacterState(CharacterBase source)
        {
            if (source == null)
            {
                return false;
            }
            
            // 检查状态机是否存在
            if (source.StateMachine == null)
            {
                Debug.LogError("[MoveCommand] ❌ StateMachine 未找到，无法检查角色状态");
                return false;
            }
            
            // 获取当前状态
            IState currentState = source.StateMachine.GetCurrentState();
            
            // 如果当前在 KO 状态，不允许移动
            if (currentState is KOState)
            {
                Debug.LogWarning("[MoveCommand] ⚠️ 角色处于 KO 状态，无法移动");
                return false;
            }
            
            // 如果当前在 Stun 状态，不允许移动
            if (currentState is StunState)
            {
                Debug.LogWarning("[MoveCommand] ⚠️ 角色处于硬直状态，无法移动");
                return false;
            }
            
            // 其他状态（Idle、Attack、Block）允许移动
            return true;
        }
        
        /// <summary>
        /// 检查环境（墙壁、距离、路径可达性）
        /// 
        /// 增强功能：
        /// - 对于目标位置移动：使用射线检测验证路径可达性和目标位置有效性
        /// - 对于方向移动：保留快速方向检查，并增加路径检测
        /// - 统一检查标准：使用与 TargetPositionCalculator 相同的射线检测方法
        /// </summary>
        private bool CheckEnvironment(CharacterBase source)
        {
            if (source == null || source.Sensor == null)
            {
                return true; // 如果没有传感器，允许移动（向后兼容）
            }

            SpatialSensor sensor = source.Sensor;
            Vector3 currentPos = source.transform.position;

            // ========== 目标位置移动的完整验证 ==========
            if (_targetPosition.HasValue)
            {
                Vector3 targetPos = _targetPosition.Value;
                targetPos.y = currentPos.y; // 确保高度一致

                // 1. 快速检查：方向性墙壁检查（保留作为快速过滤）
                Vector3 toTarget = targetPos - currentPos;
                toTarget.y = 0;
                
                if (toTarget.sqrMagnitude < 0.01f)
                {
                    // 目标位置太近，不需要移动
                    return false;
                }

                Vector3 toTargetDir = toTarget.normalized;
                Vector3 localDir = source.transform.InverseTransformDirection(toTargetDir);
                
                // 快速方向检查
                if ((localDir.z > 0.1f && sensor.IsWallFwd) ||
                    (localDir.z < -0.1f && sensor.IsWallBack) ||
                    (localDir.x < -0.1f && sensor.IsWallLeft) ||
                    (localDir.x > 0.1f && sensor.IsWallRight))
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning("[MoveCommand] ⚠️ 目标位置方向有墙壁，禁止移动");
                    }
                    return false;
                }

                // 2. 路径可达性检查（使用射线检测，与 TargetPositionCalculator 统一标准）
                if (!CheckPathReachability(currentPos, targetPos, sensor))
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning("[MoveCommand] ⚠️ 路径不可达，禁止移动到目标位置");
                    }
                    return false;
                }

                // 3. 目标位置验证（检查目标位置是否在障碍物内）
                if (!ValidateTargetPosition(targetPos, sensor))
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning("[MoveCommand] ⚠️ 目标位置在障碍物内，禁止移动");
                    }
                    return false;
                }

                return true;
            }

            // ========== 方向移动的检查（保留原有逻辑并增强）==========
            Vector3 targetPosForDirection = currentPos + _direction * _distance;
            
            // 检查墙壁碰撞（使用简单的方向检查）
            // 将世界方向转换为本地方向进行墙壁检查
            Vector3 localDirForDirection = source.transform.InverseTransformDirection(_direction);
            
            // 前方移动检查
            if (localDirForDirection.z > 0.1f && sensor.IsWallFwd)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MoveCommand] ⚠️ 前方有墙壁，禁止移动");
                }
                return false;
            }
            
            // 后方移动检查
            if (localDirForDirection.z < -0.1f && sensor.IsWallBack)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MoveCommand] ⚠️ 后方有墙壁，禁止移动");
                }
                return false;
            }
            
            // 左侧移动检查
            if (localDirForDirection.x < -0.1f && sensor.IsWallLeft)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MoveCommand] ⚠️ 左侧有墙壁，禁止移动");
                }
                return false;
            }
            
            // 右侧移动检查
            if (localDirForDirection.x > 0.1f && sensor.IsWallRight)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[MoveCommand] ⚠️ 右侧有墙壁，禁止移动");
                }
                return false;
            }

            // 增强：对于方向移动，也进行路径检测（如果距离较远）
            if (_distance > 0.5f)
            {
                if (!CheckPathReachability(currentPos, targetPosForDirection, sensor))
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning("[MoveCommand] ⚠️ 方向移动路径不可达，禁止移动");
                    }
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 检查路径可达性（使用射线检测，与 TargetPositionCalculator 统一标准）
        /// </summary>
        /// <param name="startPos">起点位置</param>
        /// <param name="targetPos">目标位置</param>
        /// <param name="sensor">空间感知器</param>
        /// <returns>如果路径可达返回 true，否则返回 false</returns>
        private bool CheckPathReachability(Vector3 startPos, Vector3 targetPos, SpatialSensor sensor)
        {
            if (sensor == null)
            {
                return true; // 如果没有传感器，假设路径可达
            }

            Vector3 toTarget = targetPos - startPos;
            toTarget.y = 0;
            
            if (toTarget.sqrMagnitude < 0.01f)
            {
                return true; // 距离太近，认为可达
            }

            float pathDistance = toTarget.magnitude;
            Vector3 toTargetDir = toTarget.normalized;

            // 获取障碍物检测层（与 TargetPositionCalculator 统一）
            LayerMask obstacleLayer = sensor.WallLayer;
            
            // 使用与 TargetPositionCalculator 相同的检测方法
            // 检测起点：角色位置 + 向上偏移（与 TargetPositionCalculator 一致：Vector3.up = 1米高度）
            Vector3 checkOrigin = startPos + Vector3.up;
            
            // 使用射线检测路径（检测整个路径长度）
            RaycastHit hit;
            bool hasObstacle = UnityEngine.Physics.Raycast(checkOrigin, toTargetDir, out hit, pathDistance, obstacleLayer);
            
            if (hasObstacle)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[MoveCommand] ⚠️ 路径检测到障碍物：距离 {hit.distance:F2}m，障碍物: {hit.collider.name}");
                }
                return false;
            }

            // 分段检测（可选，提高精度）：每0.5米检测一次
            float segmentLength = 0.5f;
            int segmentCount = Mathf.CeilToInt(pathDistance / segmentLength);
            
            for (int i = 1; i < segmentCount; i++)
            {
                float checkDistance = i * segmentLength;
                if (checkDistance >= pathDistance)
                {
                    break;
                }
                
                Vector3 checkPoint = startPos + toTargetDir * checkDistance;
                checkPoint.y = checkOrigin.y;
                
                // 在路径点进行射线检测（向下检测，检查是否有障碍物）
                if (UnityEngine.Physics.Raycast(checkPoint, Vector3.down, 2.0f, obstacleLayer))
                {
                    // 检测到障碍物，但可能是地面，继续检查
                }
                
                // 在路径点周围进行球体检测（检查是否有障碍物阻挡）
                float checkRadius = 0.3f; // 角色半径
                Collider[] colliders = UnityEngine.Physics.OverlapSphere(checkPoint, checkRadius, obstacleLayer);
                if (colliders.Length > 0)
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[MoveCommand] ⚠️ 路径分段检测到障碍物：距离 {checkDistance:F2}m，障碍物: {colliders[0].name}");
                    }
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 验证目标位置（检查目标位置是否在障碍物内或与障碍物重叠）
        /// </summary>
        /// <param name="targetPos">目标位置</param>
        /// <param name="sensor">空间感知器</param>
        /// <returns>如果目标位置有效返回 true，否则返回 false</returns>
        private bool ValidateTargetPosition(Vector3 targetPos, SpatialSensor sensor)
        {
            if (sensor == null)
            {
                return true; // 如果没有传感器，假设目标位置有效
            }

            LayerMask obstacleLayer = sensor.WallLayer;
            
            // 方法1：在目标位置进行球体检测（检查是否有障碍物重叠）
            float characterRadius = 0.3f; // 角色半径（与路径检测一致）
            Vector3 checkPos = targetPos + Vector3.up * 0.5f; // 在角色高度检测
            
            Collider[] colliders = UnityEngine.Physics.OverlapSphere(checkPos, characterRadius, obstacleLayer);
            if (colliders.Length > 0)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[MoveCommand] ⚠️ 目标位置与障碍物重叠：障碍物 {colliders[0].name}");
                }
                return false;
            }

            // 方法2：从目标位置向上发射射线，检查是否有障碍物（天花板检测）
            RaycastHit hit;
            if (UnityEngine.Physics.Raycast(targetPos + Vector3.up * 0.5f, Vector3.up, out hit, 2.0f, obstacleLayer))
            {
                if (hit.distance < 1.5f) // 如果天花板太低（小于1.5米），认为不可达
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[MoveCommand] ⚠️ 目标位置上方有障碍物（天花板太低）：距离 {hit.distance:F2}m");
                    }
                    return false;
                }
            }

            // 方法3：从目标位置向下发射射线，检查是否有地面（确保目标位置在地面上）
            // 【增加Y轴容差】从更高的位置开始检测，增加检测距离，允许更大的Y轴偏差
            float groundCheckStartHeight = 2.0f; // 从目标位置上方2米开始检测（原来1米）
            float groundCheckDistance = 5.0f; // 向下检测5米（原来2米），允许更大的Y轴容差
            Vector3 groundCheckOrigin = targetPos + Vector3.up * groundCheckStartHeight;
            
            if (!UnityEngine.Physics.Raycast(groundCheckOrigin, Vector3.down, out hit, groundCheckDistance, ~obstacleLayer))
            {
                // 没有检测到地面，目标位置可能在空中
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[MoveCommand] ⚠️ 目标位置没有检测到地面，可能在空中（检测起点高度: {groundCheckStartHeight}m, 检测距离: {groundCheckDistance}m）");
                }
                // 不直接返回false，因为可能是正常情况（如跳跃）
            }
            else
            {
                // 检测到地面，可以记录地面高度用于调试
                if (_enableDebugLog)
                {
                    float groundHeight = hit.point.y;
                    float targetHeight = targetPos.y;
                    float heightDifference = Mathf.Abs(targetHeight - groundHeight);
                    
                    // 如果目标位置与地面高度差异较大，记录警告但不拒绝（允许Y轴容差）
                    if (heightDifference > 0.5f)
                    {
                        Debug.Log($"[MoveCommand] ℹ️ 目标位置与地面高度差异: {heightDifference:F2}m（目标: {targetHeight:F2}m, 地面: {groundHeight:F2}m），允许Y轴容差");
                    }
                }
            }

            return true;
        }
        
        #endregion
    }
}
