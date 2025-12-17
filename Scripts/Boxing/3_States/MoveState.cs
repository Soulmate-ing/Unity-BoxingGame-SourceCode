using UnityEngine;
using Boxing.Character;
using Boxing.Physics;
using Boxing.Commands;
using Boxing.Data;
using Boxing.AI;
using System.Reflection;

namespace Boxing.States
{
    /// <summary>
    /// 移动状态
    /// 
    /// 职责：处理移动逻辑。负责维持移动的过程，持续调用驱动层实现物理移动和动画混合。
    /// 
    /// MoveState 是状态机中的"执行"状态，负责移动的完整生命周期管理。
    /// 它的职责是高度内聚的：维持移动过程，确保移动的准确性和健壮性。
    /// 在 Enter() 时，它初始化移动参数；
    /// 在 Update() 中，它持续调用驱动层实现物理移动和动画混合；
    /// 在 Exit() 时，它强制停止移动，确保物理状态的重置。
    /// </summary>
    public class MoveState : IState
    {
        #region Private Fields

        /// <summary>
        /// 缓存所属角色的引用
        /// </summary>
        private readonly CharacterBase _owner;

        /// <summary>
        /// 世界坐标下的移动方向（归一化，可动态更新）
        /// </summary>
        private Vector3 _targetDir;

        /// <summary>
        /// 初始移动方向（用于判断移动类型：前进/后退/侧移/环绕）
        /// </summary>
        private Vector3 _initialDir;

        /// <summary>
        /// 目标位置（可选，如果设置了则移动到该位置）
        /// </summary>
        private Vector3? _targetPosition;

        /// <summary>
        /// 获取目标位置（用于可视化）
        /// </summary>
        public Vector3? TargetPosition => _targetPosition;

        /// <summary>
        /// 到达目标位置的容差（米）
        /// </summary>
        private const float c_ArrivalTolerance = 0.3f;
        
        /// <summary>
        /// 最小移动距离（米）。如果目标位置距离当前位置小于此值，认为不需要移动
        /// 【修复】防止目标位置调整后立即触发到达检测
        /// </summary>
        private const float c_MinMoveDistance = 0.2f;

        /// <summary>
        /// 是否已到达目标位置（用于防止重复检测和状态切换期间的继续移动）
        /// </summary>
        private bool _hasArrived = false;
        
        // 【第一阶段重构】已删除 _targetPositionManuallyAdjusted 字段
        // 避让逻辑已迁移到 TargetPositionCalculator，MoveState 不再需要此标志

        /// <summary>
        /// 移动速度（米/秒）
        /// </summary>
        private readonly float _speed;

        /// <summary>
        /// 旋转速度（度/秒）
        /// </summary>
        private readonly float _rotationSpeed;

        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;

        /// <summary>
        /// HybridController 引用（通过 Controller 获取）
        /// </summary>
        private HybridAnimationPhysicsController _hybridController;
        
        /// <summary>
        /// 是否为环绕移动（Strafe）
        /// 环绕移动使用方向+距离，不调用 TargetPositionCalculator，不进行目标位置调整
        /// </summary>
        private bool _isStrafe;
        
        /// <summary>
        /// 环绕移动的初始位置（用于计算已移动距离）
        /// </summary>
        private Vector3? _strafeStartPosition;
        
        /// <summary>
        /// 环绕移动的目标距离（米）
        /// </summary>
        private float _strafeDistance;

        #endregion

        #region Constructor

        /// <summary>
        /// 初始化移动状态
        /// </summary>
        /// <param name="owner">所属角色</param>
        /// <param name="moveDir">世界坐标下的移动方向（归一化）</param>
        /// <param name="speed">移动速度（米/秒）</param>
        /// <param name="rotationSpeed">旋转速度（度/秒）</param>
        /// <param name="targetPosition">目标位置（可选，如果设置了则移动到该位置）</param>
        /// <param name="isStrafe">是否为环绕移动（Strafe），默认false</param>
        /// <param name="strafeDistance">环绕移动的目标距离（米），仅在isStrafe为true时有效</param>
        public MoveState(CharacterBase owner, Vector3 moveDir, float speed, float rotationSpeed, Vector3? targetPosition = null, bool isStrafe = false, float strafeDistance = 0f)
        {
            _owner = owner ?? throw new System.ArgumentNullException(nameof(owner));
            _targetDir = moveDir.normalized;
            _initialDir = moveDir.normalized; // 保存初始方向
            _speed = speed;
            _rotationSpeed = rotationSpeed;
            _targetPosition = targetPosition;
            _hasArrived = false; // 初始化时未到达
            _isStrafe = isStrafe; // 标记是否为环绕移动
            _strafeDistance = strafeDistance; // 环绕移动的目标距离
            
            // 如果是环绕移动，记录初始位置
            if (_isStrafe && _owner.transform != null)
            {
                _strafeStartPosition = _owner.transform.position;
            }
        }

        #endregion

        #region IState Implementation

        /// <summary>
        /// 状态被切换进来时执行，进行初始化和资源启动
        /// </summary>
        public void Enter()
        {
            // 【第一阶段重构】重置到达标志（已删除 _targetPositionManuallyAdjusted）
            _hasArrived = false;

            // 获取 HybridController 引用
            // 注意：CharacterBase 是纯逻辑层，不能直接访问 MonoBehaviour
            // 需要通过 GameObject 查找对应的 Controller
            _hybridController = GetHybridController();

            if (_hybridController == null)
            {
                Debug.LogError("[MoveState] ❌ 无法获取 HybridController，移动功能将不可用");
                return;
            }

            // 设置目标敌人（用于面向敌人逻辑）
            // 【核心原则】所有移动行为都要面向敌人，角度偏差控制在 ±10 度以内
            // 无论移动方向如何（前进、后退、侧移、环绕），角色都必须面向敌人
            // 这是通过 HybridController.DriveMovement() 中的旋转逻辑实现的
            if (_owner?.Sensor?.Opponent != null)
            {
                _hybridController.SetTargetOpponent(_owner.Sensor.Opponent);
                
                // 【核心原则】移动开始前必须面向敌人
                // 如果角度偏差 > 10度，先旋转到面向敌人
                Vector3 lookDir = (_owner.Sensor.Opponent.position - _owner.transform.position);
                lookDir.y = 0;
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    lookDir.Normalize();
                    float angle = Vector3.Angle(_owner.transform.forward, lookDir);
                    
                    // 如果角度偏差 > 10度，立即旋转到面向敌人
                    if (angle > 10f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(lookDir);
                        // 立即旋转（移动开始前必须完成）
                        _owner.transform.rotation = targetRot;
                        
                        if (_enableDebugLog)
                        {
                            Debug.Log($"[MoveState] 🔄 移动开始前调整朝向面向敌人 - 角度偏差: {angle:F1}度");
                        }
                    }
                }
            }

            // 【第一阶段重构】已删除所有避让逻辑
            // 避让逻辑已迁移到 TargetPositionCalculator.CalculateTargetPosition()
            // MoveState 现在只忠实执行传入的目标位置，不再自作主张

            if (_enableDebugLog)
            {
                Debug.Log($"[MoveState] ▶️ 进入移动状态 - 方向: {_targetDir}, 速度: {_speed:F2}米/秒, 目标位置: {_targetPosition}");
            }
        }

        /// <summary>
        /// 每帧持续执行的逻辑，用于驱动移动
        /// </summary>
        public void Update()
        {
            if (_owner == null || _hybridController == null)
            {
                return;
            }

            // 如果已到达目标位置，不再继续移动
            if (_hasArrived)
            {
                return;
            }

            // 【优化】如果是环绕移动，不进行目标位置调整，直接使用方向移动
            // 环绕移动由决策层（CheckCirclingBehavior）计算方向和距离，执行层不进行二次调整
            if (_isStrafe)
            {
                // 环绕移动：使用方向+距离，不调用 TargetPositionCalculator
                // 【重要】环绕移动时，方向保持不变，不调用 UpdateDirectionToTarget()，确保环绕连贯
                // 检查是否移动了足够的距离（基于初始方向和距离）
                if (CheckStrafeArrived())
                {
                    _hasArrived = true;
                    if (_hybridController != null)
                    {
                        _hybridController.StopMovement();
                    }
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[MoveState] 🎯 环绕移动完成，停止移动");
                    }
                    DecideNextStateAfterArrival();
                    return;
                }
                // 【重要】环绕移动时，方向保持不变，直接使用初始方向，不进行动态更新
                // 这样确保环绕是一个连贯的侧向移动，而不是不断调整方向
            }
            else if (_targetPosition.HasValue && _owner.transform != null)
            {
                // 位置移动：使用目标位置，调用 TargetPositionCalculator 进行避让和调整
                UpdateDirectionToTargetPosition();
                
                // 检查是否到达目标位置
                if (CheckArrivedAtTarget())
                {
                    // 标记为已到达，防止重复检测和继续移动
                    _hasArrived = true;
                    
                    // 立即停止移动
                    if (_hybridController != null)
                    {
                        _hybridController.StopMovement();
                    }
                    
                    // 清除目标位置，防止重复检测
                    Vector3 arrivedTarget = _targetPosition.Value;
                    _targetPosition = null;
                    
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[MoveState] 🎯 到达目标位置，停止移动并切换状态 - 目标: {arrivedTarget}, 当前位置: {_owner.transform.position}");
                    }
                    
                    // 到达目标位置，决策下一步状态
                    DecideNextStateAfterArrival();
                    return;
                }
            }
            else
            {
                // 没有目标位置，使用原来的逻辑（跟踪敌人位置）
                UpdateDirectionToTarget();
            }

            // 环境检查：如果撞墙则自动停止移动
            if (!CheckEnvironment())
            {
                if (_enableDebugLog)
                {
                    Debug.Log("[MoveState] 🛑 检测到墙壁，自动停止移动");
                }
                
                // 停止移动并切换到待机状态
                _hybridController.StopMovement();
                IdleState idleState = new IdleState(_owner);
                _owner.StateMachine.ChangeState(idleState);
                return;
            }

            // 调用驱动层实现物理移动和动画混合
            // 注意：物理操作最好在 FixedUpdate，但这里我们在 State 的 Update 中调用 Driver
            // Driver 内部使用了 Time.fixedDeltaTime 进行插值，这是可接受的
            _hybridController.DriveMovement(_targetDir, _speed, _rotationSpeed);
        }

        /// <summary>
        /// 状态被切换出去时执行，进行清理和资源释放
        /// </summary>
        public void Exit()
        {
            if (_hybridController != null)
            {
                // 【核心原则】移动结束时优先判断是否面向目标角色
                // 如果未面向敌人，先强制面向敌人，再停止移动
                if (_owner?.Sensor?.Opponent != null)
                {
                    FaceOpponentBeforeExit();
                }
                
                // 退出时强制停止移动，确保物理状态的重置
                _hybridController.StopMovement();
                
                // 保持目标敌人设置，让后续状态（如IdleState）可以继续使用旋转逻辑
                // IdleState 会在 Enter() 和 Update() 中持续面向敌人
            }

            if (_enableDebugLog)
            {
                Debug.Log("[MoveState] 🔄 退出移动状态");
            }
        }
        
        /// <summary>
        /// 移动结束前强制面向敌人
        /// </summary>
        private void FaceOpponentBeforeExit()
        {
            if (_owner?.Sensor?.Opponent == null || _owner.transform == null || _hybridController == null)
            {
                return;
            }
            
            Vector3 lookDir = (_owner.Sensor.Opponent.position - _owner.transform.position);
            lookDir.y = 0;
            
            if (lookDir.sqrMagnitude < 0.01f)
            {
                return; // 距离太近，不调整
            }
            
            lookDir.Normalize();
            
            // 计算当前朝向与敌人方向的夹角
            float angle = Vector3.Angle(_owner.transform.forward, lookDir);
            
            // 如果角度偏差 > 5度，强制立即面向敌人（移动结束时必须面向敌人）
            if (angle > 5f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                
                // 立即旋转到面向敌人（不使用平滑，确保移动结束时已经面向敌人）
                if (_owner.transform.GetComponent<Rigidbody>() != null)
                {
                    var rb = _owner.transform.GetComponent<Rigidbody>();
                    if (rb.isKinematic)
                    {
                        _owner.transform.rotation = targetRot;
                    }
                    else
                    {
                        rb.MoveRotation(targetRot);
                    }
                }
                else
                {
                    _owner.transform.rotation = targetRot;
                }
                
                if (_enableDebugLog)
                {
                    Debug.Log($"[MoveState] 🔄 移动结束前强制面向敌人 - 角度偏差: {angle:F1}度");
                }
            }
        }

        /// <summary>
        /// 接收 ICommand，用于处理状态中途被打断或执行新命令的逻辑
        /// </summary>
        /// <param name="command">接收到的命令</param>
        /// <remarks>
        /// 在移动状态下，可以根据命令优先级决定是否中断移动
        /// </remarks>
        public void OnCommand(ICommand command)
        {
            if (command == null)
            {
                return;
            }

            if (_enableDebugLog)
            {
                Debug.Log($"[MoveState] 📨 在移动状态下接收到命令 - {command.Id} (优先级: {command.Priority})");
            }

            // 如果新命令优先级更高，可以中断移动
            // 当前实现：移动状态可以被更高优先级的命令打断
            // 具体打断逻辑由 StateMachine 的优先级系统处理
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 获取 HybridController 引用
        /// 通过 CharacterBase 的 Transform 查找对应的 Controller
        /// </summary>
        private HybridAnimationPhysicsController GetHybridController()
        {
            if (_owner == null || _owner.transform == null)
            {
                return null;
            }

            // 通过 Transform 查找 PlayerCharacterController 或 AICharacterController
            var playerController = _owner.transform.GetComponent<PlayerCharacterController>();
            if (playerController != null)
            {
                return playerController.HybridController;
            }

            var aiController = _owner.transform.GetComponent<AICharacterController>();
            if (aiController != null)
            {
                return aiController.HybridController;
            }

            return null;
        }

        /// <summary>
        /// 检查环境（墙壁检测）
        /// </summary>
        /// <returns>如果环境允许移动返回 true，否则返回 false</returns>
        private bool CheckEnvironment()
        {
            if (_owner?.Sensor == null)
            {
                return true; // 如果没有传感器，允许移动（向后兼容）
            }

            // 将世界方向转换为本地方向进行墙壁检查
            if (_owner.transform == null)
            {
                return true;
            }

            Vector3 localDir = _owner.transform.InverseTransformDirection(_targetDir);
            
            // 检查四个方向的墙壁
            if (localDir.z > 0.1f && _owner.Sensor.IsWallFwd)
            {
                return false;
            }
            
            if (localDir.z < -0.1f && _owner.Sensor.IsWallBack)
            {
                return false;
            }
            
            if (localDir.x < -0.1f && _owner.Sensor.IsWallLeft)
            {
                return false;
            }
            
            if (localDir.x > 0.1f && _owner.Sensor.IsWallRight)
            {
                return false;
            }
            
            return true;
        }

        /// <summary>
        /// 更新移动方向（支持动态更新）
        /// </summary>
        /// <param name="newDir">新的移动方向（世界坐标）</param>
        public void UpdateDirection(Vector3 newDir)
        {
            if (newDir.sqrMagnitude > 0.0001f)
            {
                _targetDir = newDir.normalized;
            }
        }

        /// <summary>
        /// 时刻跟踪敌人位置，动态更新移动方向
        /// 根据初始移动方向类型（前进/后退/侧移/环绕）和敌人位置，动态计算新的移动方向
        /// 
        /// 注意：移动方向（_targetDir）和角色朝向（transform.forward）是两个独立的概念：
        /// - 移动方向决定角色往哪里移动（例如：侧移时，移动方向是侧向）
        /// - 角色朝向决定角色面向哪里（必须始终面向敌人，通过 DriveMovement 中的旋转逻辑保证）
        /// 
        /// 【核心原则】所有移动行为都要面向敌人，角度偏差控制在 ±10 度以内
        /// </summary>
        private void UpdateDirectionToTarget()
        {
            if (_owner?.Sensor?.Opponent == null || _owner.transform == null)
            {
                return; // 没有敌人，保持原方向
            }

            // 计算到敌人的方向
            Vector3 toEnemy = (_owner.Sensor.Opponent.position - _owner.transform.position);
            toEnemy.y = 0;
            
            if (toEnemy.sqrMagnitude < 0.01f)
            {
                return; // 距离太近，保持原方向
            }

            // 将初始方向转换为本地方向，判断移动类型
            Vector3 localInitialDir = _owner.transform.InverseTransformDirection(_initialDir);
            
            // 判断移动类型（基于初始方向）
            bool isForward = localInitialDir.z > 0.5f;
            bool isBackward = localInitialDir.z < -0.5f;
            bool isLeft = localInitialDir.x < -0.5f;
            bool isRight = localInitialDir.x > 0.5f;
            
            Vector3 newWorldDir;
            
            if (isForward)
            {
                // 前进：朝向敌人方向
                newWorldDir = toEnemy.normalized;
            }
            else if (isBackward)
            {
                // 后退：远离敌人方向
                newWorldDir = -toEnemy.normalized;
            }
            else if (isLeft)
            {
                // 左侧移动：垂直于敌人方向（左侧）
                Vector3 right = Vector3.Cross(Vector3.up, toEnemy.normalized);
                newWorldDir = -right.normalized;
            }
            else if (isRight)
            {
                // 右侧移动：垂直于敌人方向（右侧）
                Vector3 right = Vector3.Cross(Vector3.up, toEnemy.normalized);
                newWorldDir = right.normalized;
            }
            else
            {
                // 其他情况：保持原方向
                return;
            }
            
            // 更新移动方向
            _targetDir = newWorldDir;
        }

        /// <summary>
        /// 朝向目标位置移动（如果设置了目标位置）
        /// 动态更新目标位置，根据最新的敌人位置和角色面朝方向
        /// </summary>
        private void UpdateDirectionToTargetPosition()
        {
            if (!_targetPosition.HasValue || _owner.transform == null || _owner.Sensor?.Opponent == null)
            {
                return;
            }
            
            // 【第一阶段重构】已删除 _targetPositionManuallyAdjusted 检查
            // 现在 MoveState 只负责根据目标位置更新移动方向，不再修改目标位置

            // 【动态更新】根据最新的敌人位置和角色面朝方向重新计算目标位置
            Vector3 selfPos = _owner.transform.position;
            Vector3 enemyPos = _owner.Sensor.Opponent.position;
            Vector3 toEnemy = enemyPos - selfPos;
            toEnemy.y = 0; // 忽略垂直方向

            if (toEnemy.sqrMagnitude < 0.01f)
            {
                return; // 距离太近，保持原目标位置
            }

            // 获取最佳攻击距离
            float optimalRange = CalculateOptimalAttackRange();
            Vector3 toEnemyDir = toEnemy.normalized;
            Vector3 selfForward = _owner.Forward; // 使用最新的面朝方向

            // 计算基础目标位置：在敌人周围，距离为最佳攻击距离
            Vector3 baseTargetPos = enemyPos - toEnemyDir * optimalRange;
            baseTargetPos.y = selfPos.y; // 保持相同高度

            // 【考虑角色面朝方向】确保目标位置在角色前方
            Vector3 toTarget = baseTargetPos - selfPos;
            toTarget.y = 0;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                Vector3 toTargetDir = toTarget.normalized;
                float angleToTarget = Vector3.Angle(selfForward, toTargetDir);

                // 如果目标在角色后方（> 90度），调整到前方
                if (angleToTarget > 90f)
                {
                    // 将目标位置投影到角色前方的半圆内
                    Vector3 selfRightDir = Vector3.Cross(Vector3.up, selfForward).normalized;
                    Vector3 localToTarget = _owner.transform.InverseTransformPoint(baseTargetPos);

                    if (localToTarget.z < 0)
                    {
                        // 目标在后方，调整到前方
                        // 【修复】使用更大的前向偏移，确保调整后的目标位置不会太近
                        // 使用 optimalRange 的 0.8 倍而不是 0.5 倍，确保有足够的移动距离
                        Vector3 forwardOffset = selfForward * optimalRange * 0.8f;
                        Vector3 lateralOffset = selfRightDir * localToTarget.x * 0.5f;
                        baseTargetPos = selfPos + forwardOffset + lateralOffset;
                        baseTargetPos.y = selfPos.y;
                        
                        // 【修复】检查调整后的目标位置是否太近
                        Vector3 toAdjustedTarget = baseTargetPos - selfPos;
                        toAdjustedTarget.y = 0;
                        float adjustedDistance = toAdjustedTarget.magnitude;
                        
                        if (adjustedDistance < c_MinMoveDistance)
                        {
                            // 调整后的目标位置太近，使用更远的距离
                            // 使用 optimalRange 的完整值，确保有足够的移动距离
                            forwardOffset = selfForward * optimalRange;
                            baseTargetPos = selfPos + forwardOffset + lateralOffset;
                            baseTargetPos.y = selfPos.y;
                            
                            if (_enableDebugLog)
                            {
                                Debug.Log($"[MoveState] 🔄 目标位置调整后太近（{adjustedDistance:F3}m < {c_MinMoveDistance:F3}m），使用更远的距离重新调整");
                            }
                        }
                    }
                }
            }

            // 【新功能：检查目标位置是否在对手的圆形区域内】
            if (_owner.transform != null && _owner.Sensor?.Opponent != null)
            {
                // 尝试从AI策略获取角色位置半径配置
                float opponentRadius = 0.3f; // 默认值
                if (_owner.transform != null)
                {
                    var aiController = _owner.transform.GetComponent<AICharacterController>();
                    if (aiController != null && aiController.AIStrategy != null)
                    {
                        // 通过反射获取 behaviorConfig（如果可用）
                        var behaviorConfigField = aiController.AIStrategy.GetType().GetField("_behaviorConfig", 
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (behaviorConfigField != null)
                        {
                            var behaviorConfig = behaviorConfigField.GetValue(aiController.AIStrategy) as Boxing.AI.Config.AIBehaviorConfigSO;
                            if (behaviorConfig != null)
                            {
                                opponentRadius = behaviorConfig.characterPositionRadius;
                            }
                        }
                    }
                }
                
                Vector3 opponentPos = _owner.Sensor.Opponent.position;
                Vector3 toOpponent = baseTargetPos - opponentPos;
                toOpponent.y = 0;
                float distanceToOpponent = toOpponent.magnitude;
                
                if (distanceToOpponent < opponentRadius)
                {
                    // 目标位置在对手的圆形区域内，需要调整
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[MoveState] ⚠️ 动态更新的目标位置在对手的圆形区域内（距离: {distanceToOpponent:F3}m < 半径: {opponentRadius:F3}m），正在调整");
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
                    baseTargetPos = opponentPos + awayFromOpponent * (opponentRadius + 0.1f); // 0.1f 是额外安全边距
                    baseTargetPos.y = selfPos.y;
                }
            }

            // 更新目标位置
            _targetPosition = baseTargetPos;

            // 更新移动方向
            Vector3 toNewTarget = _targetPosition.Value - selfPos;
            toNewTarget.y = 0;

            if (toNewTarget.sqrMagnitude > 0.01f)
            {
                _targetDir = toNewTarget.normalized;
            }
        }

        /// <summary>
        /// 检查目标位置是否与对手过近（紧急停止检查）
        /// </summary>
        /// <returns>如果目标位置与对手过近返回 true</returns>

        /// <summary>
        /// 检查环绕移动是否完成（基于移动距离）
        /// 【优化】环绕移动使用方向+距离，不依赖目标位置
        /// </summary>
        /// <returns>如果环绕移动完成返回 true</returns>
        private bool CheckStrafeArrived()
        {
            if (_owner?.transform == null || !_strafeStartPosition.HasValue)
            {
                return false;
            }
            
            // 计算从初始位置到当前位置的距离
            Vector3 currentPos = _owner.transform.position;
            Vector3 startPos = _strafeStartPosition.Value;
            Vector3 movedDelta = currentPos - startPos;
            movedDelta.y = 0; // 忽略垂直方向
            
            float movedDistance = movedDelta.magnitude;
            
            // 如果已移动距离达到或超过目标距离，认为环绕移动完成
            if (movedDistance >= _strafeDistance)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[MoveState] ✅ 环绕移动完成 - 已移动: {movedDistance:F3}m, 目标距离: {_strafeDistance:F3}m");
                }
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// 检查是否到达目标位置
        /// </summary>
        /// <returns>如果到达目标位置返回 true</returns>
        private bool CheckArrivedAtTarget()
        {
            if (!_targetPosition.HasValue || _owner.transform == null)
            {
                return false;
            }

            Vector3 toTarget = _targetPosition.Value - _owner.transform.position;
            toTarget.y = 0; // 忽略垂直方向

            float distanceToTarget = toTarget.magnitude;
            
            // 【修复】如果目标位置太近（小于最小移动距离），且距离小于容差，认为已到达
            // 但如果目标位置太近但大于容差，说明目标位置调整有问题，应该拒绝移动
            if (distanceToTarget < c_MinMoveDistance && distanceToTarget > c_ArrivalTolerance)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[MoveState] ⚠️ 目标位置太近但未到达（{distanceToTarget:F3}m），可能是目标位置调整导致的问题，拒绝移动并切换到待机状态");
                }
                // 目标位置调整有问题，切换到待机状态，让AI重新决策
                _hasArrived = true;
                _targetPosition = null;
                if (_hybridController != null)
                {
                    _hybridController.StopMovement();
                }
                IdleState idleState = new IdleState(_owner);
                _owner.StateMachine.ChangeState(idleState);
                return true;
            }
            
            bool hasArrived = distanceToTarget <= c_ArrivalTolerance;
            
            if (_enableDebugLog && hasArrived)
            {
                Debug.Log($"[MoveState] ✅ 检测到到达目标位置 - 距离: {distanceToTarget:F3}m, 容差: {c_ArrivalTolerance:F3}m");
            }
            
            return hasArrived;
        }

        /// <summary>
        /// 到达目标位置后决策下一步状态
        /// 根据当前情况决定是 IdleState、AttackState 还是继续移动
        /// </summary>
        private void DecideNextStateAfterArrival()
        {
            if (_hybridController != null)
            {
                _hybridController.StopMovement();
            }

            if (_owner?.Sensor == null)
            {
                // 没有传感器，切换到待机状态
                IdleState idleState = new IdleState(_owner);
                _owner.StateMachine.ChangeState(idleState);
                return;
            }

            float currentDist = _owner.Sensor.DistToOpponent;
            
            // 计算可攻击范围（通过尝试获取AI策略的配置，或使用默认值）
            float minAttackRange = 0.7f; // 默认值
            float maxAttackRange = 1.0f; // 默认值
            float optimalRange = 0.85f; // 默认最佳攻击距离
            
            // 尝试从AI策略获取距离配置（通过AICharacterController）
            if (_owner.transform != null)
            {
                var aiController = _owner.transform.GetComponent<AICharacterController>();
                if (aiController != null && aiController.AIStrategy is UtilityAIStrategy utilityAI)
                {
                    // 通过反射或公共方法获取距离配置（如果可用）
                    // 这里使用默认值，因为UtilityAIStrategy的距离配置是私有的
                    // 可以通过计算所有攻击动作的IdealRange来获取
                    optimalRange = CalculateOptimalAttackRange();
                    minAttackRange = optimalRange - 0.15f; // 最佳距离 ± 15cm
                    maxAttackRange = optimalRange + 0.15f;
                }
            }
            
            // 决策逻辑：
            // 1. 如果在攻击范围内，切换到待机状态（让AI决策是否攻击）
            // 2. 如果距离太近，切换到待机状态
            // 3. 如果距离太远，继续移动（但这种情况理论上不应该发生，因为目标位置应该在攻击范围内）
            
            if (currentDist >= minAttackRange && currentDist <= maxAttackRange)
            {
                // 在攻击范围内，切换到待机状态，让AI决策是否攻击
                if (_enableDebugLog)
                {
                    Debug.Log($"[MoveState] ✅ 到达目标位置，距离合适（{currentDist:F2}m 在 {minAttackRange:F2}m-{maxAttackRange:F2}m 范围内），切换到待机状态等待AI决策");
                }
                IdleState idleState = new IdleState(_owner);
                _owner.StateMachine.ChangeState(idleState);
            }
            else if (currentDist < minAttackRange)
            {
                // 距离太近，切换到待机状态
                if (_enableDebugLog)
                {
                    Debug.Log($"[MoveState] ⚠️ 到达目标位置，但距离太近（{currentDist:F2}m < {minAttackRange:F2}m），切换到待机状态");
                }
                IdleState idleState = new IdleState(_owner);
                _owner.StateMachine.ChangeState(idleState);
            }
            else
            {
                // 距离太远，理论上不应该发生，但为了安全，切换到待机状态
                // AI会在下次决策时重新计算目标位置
                if (_enableDebugLog)
                {
                    Debug.Log($"[MoveState] ⚠️ 到达目标位置，但距离太远（{currentDist:F2}m > {maxAttackRange:F2}m），切换到待机状态，等待AI重新决策");
                }
                IdleState idleState = new IdleState(_owner);
                _owner.StateMachine.ChangeState(idleState);
            }
        }

        /// <summary>
        /// 计算最佳攻击距离（通过获取可用动作的IdealRange）
        /// </summary>
        /// <returns>最佳攻击距离（米）</returns>
        private float CalculateOptimalAttackRange()
        {
            // 尝试从AICharacterController获取可用动作列表
            if (_owner.transform != null)
            {
                var aiController = _owner.transform.GetComponent<AICharacterController>();
                if (aiController != null)
                {
                    // 通过反射获取m_AvailableActions（私有字段）
                    var field = typeof(AICharacterController).GetField("m_AvailableActions", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (field != null)
                    {
                        var availableActions = field.GetValue(aiController) as System.Collections.Generic.List<Boxing.Data.ActionConfigSO>;
                        if (availableActions != null && availableActions.Count > 0)
                        {
                            float totalIdealRange = 0f;
                            int attackActionCount = 0;
                            
                            foreach (var action in availableActions)
                            {
                                if (action != null && !action.IsMovement)
                                {
                                    totalIdealRange += action.IdealRange;
                                    attackActionCount++;
                                }
                            }
                            
                            if (attackActionCount > 0)
                            {
                                return totalIdealRange / attackActionCount;
                            }
                        }
                    }
                }
            }
            
            // 默认值
            return 0.85f;
        }


        #endregion
    }
}

