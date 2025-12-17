using UnityEngine;
using Boxing.Commands;
using Boxing.Character;
using Boxing.Data;
using Boxing.Combat;
using Boxing.Events;
using Boxing.Sensors; // 【修复问题3】添加Sensors命名空间，用于访问SpatialSensor

namespace Boxing.States
{
    /// <summary>
    /// 攻击状态
    /// 
    /// 职责：处理攻击逻辑。负责启动并管理一个攻击动作（如左勾拳）的完整生命周期。
    /// 
    /// AttackState 是状态机的"执行"状态。
    /// 它的职责是高度内聚的：将 ICommand 的意图转化为物理世界中的实际动作。
    /// 它通过构造函数接收 ActionConfigSO，实现了"一个状态驱动多种动作"的低耦合设计。
    /// 在 Enter() 时，它必须启动动画和物理驱动；
    /// 在 Update() 中，它依赖 ActionConfig.Duration 来计时，并在动作结束后将状态机切换回 IdleState。
    /// </summary>
    public class AttackState : IState
    {
        #region Private Fields
        
        /// <summary>
        /// 缓存所属角色的引用
        /// </summary>
        private CharacterBase _owner;
        
        /// <summary>
        /// 本次攻击的配置数据（由 Command 传入）
        /// </summary>
        private ActionConfigSO _config;
        
        /// <summary>
        /// 跟踪动作流逝的时间
        /// </summary>
        private float _elapsedTime;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;
        
        /// <summary>
        /// 状态机引用（用于切换回 IdleState）
        /// </summary>
        private StateMachine _stateMachine;
        
        // =======================================================
        // 注意：物理碰撞检测已由 RagdollCollisionReceiver 接管
        // RagdollCollisionReceiver 通过 Ragdoll Animator 2 插件的碰撞事件系统接收碰撞
        // 不再需要模拟命中检测（Week 1 验证代码已移除）
        // =======================================================
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 初始化攻击状态
        /// </summary>
        /// <param name="owner">所属角色</param>
        /// <param name="config">动作配置数据（必须提供）</param>
        /// <param name="stateMachine">状态机引用（用于切换状态）</param>
        public AttackState(CharacterBase owner, ActionConfigSO config, StateMachine stateMachine)
        {
            if (config == null)
            {
                Debug.LogError("[AttackState] ActionConfigSO 不能为空");
            }
            
            _owner = owner;
            _config = config;
            _stateMachine = stateMachine;
            _elapsedTime = 0f;
        }
        
        #endregion
        
        #region IState Implementation
        
        /// <summary>
        /// 状态被切换进来时执行，进行初始化和资源启动
        /// </summary>
        public void Enter()
        {
            if (_config == null)
            {
                Debug.LogError("[AttackState] 进入攻击状态失败：ActionConfigSO 为空");
                return;
            }
            
            // 重置计时器
            _elapsedTime = 0f;
            
            if (_enableDebugLog)
            {
                Debug.Log($"[AttackState] ▶️ 进入攻击状态 - 动作: {_config.name}, 持续时间: {_config.ActionDuration}秒");
            }
            
            // 【修复问题3】攻击前调整朝向，面向对手（确保攻击时角度正确）
            AdjustFacingToOpponent();
            
            // 【核心功能】发布动作执行事件，让 PlayerCharacterController 调用 HybridController.ExecuteAction()
            // 这样设计的原因：AttackState 是纯逻辑层，不能直接访问 MonoBehaviour（HybridController）
            // 通过事件系统解耦，保持架构的清晰性
            ActionExecuteEvent actionEvent = new ActionExecuteEvent(_owner, _config);
            EventBus.Publish(actionEvent);
            
            if (_enableDebugLog)
            {
                Debug.Log($"[AttackState] 🎬 已发布动作执行事件 - 动画: {_config.AnimationName}, 伤害倍率: {_config.DamageMultiplier}");
            }
        }
        
        /// <summary>
        /// 状态被切换出去时执行，进行清理和资源释放
        /// </summary>
        public void Exit()
        {
            if (_enableDebugLog)
            {
                Debug.Log($"[AttackState] 🔄 退出攻击状态 - 已执行时间: {_elapsedTime:F2}秒");
            }
            
            // 【修复】在退出时通知命令完成（双重保险，确保命令状态正确清理）
            // 注意：ReturnToIdle() 中也会调用，但这里作为保险，防止状态被强制切换时也能正确清理
            NotifyCommandCompleted();
            
            // 【修复】停止动画/物理驱动，确保动作被正确中断
            // 通过事件系统发布停止事件，让 PlayerCharacterController 调用 HybridController.StopAction()
            // 这样设计的原因：AttackState 是纯逻辑层，不能直接访问 MonoBehaviour（HybridController）
            // 通过事件系统解耦，保持架构的清晰性
            if (_owner != null)
            {
                // 发布动作停止事件
                ActionStopEvent stopEvent = new ActionStopEvent(_owner);
                EventBus.Publish(stopEvent);
                
                if (_enableDebugLog)
                {
                    Debug.Log($"[AttackState] 🛑 已发布动作停止事件 - {_config?.name}");
                }
            }
            
            if (_enableDebugLog)
            {
                Debug.Log("[AttackState] 🛑 停止攻击动作");
            }
        }
        
        /// <summary>
        /// 每帧持续执行的逻辑，用于计时、检测和状态退出
        /// </summary>
        public void Update()
        {
            if (_config == null)
            {
                Debug.LogError("[AttackState] Update 失败：ActionConfigSO 为空");
                return;
            }
            
            // 更新计时器
            _elapsedTime += Time.deltaTime;
            
            // 【注意】物理碰撞检测已由 RagdollCollisionReceiver 接管
            // RagdollCollisionReceiver 通过 Ragdoll Animator 2 插件的碰撞事件系统自动检测碰撞
            
            // 检查动作是否完成
            if (_elapsedTime >= _config.ActionDuration)
            {
                // 动作完成，切换回待机状态
                if (_enableDebugLog)
                {
                    Debug.Log($"[AttackState] ✅ 攻击动作完成，切换回待机状态");
                }
                
                // 切换回 IdleState
                ReturnToIdle();
            }
            
            // 注意：物理权重更新由 HybridController.Update() 中的 TimelineManager 自动处理
            // 碰撞检测由 RagdollCollisionReceiver 通过 Ragdoll Animator 2 插件的事件系统自动进行
        }
        
        /// <summary>
        /// 接收 ICommand，用于处理状态中途被打断或执行新命令的逻辑
        /// </summary>
        /// <param name="command">接收到的命令</param>
        /// <remarks>
        /// 在攻击状态下，如果接收到更高优先级的命令，可能会被打断。
        /// 实际打断逻辑由 CommandProcessor 和 StateMachine 处理。
        /// </remarks>
        public void OnCommand(ICommand command)
        {
            if (command == null)
            {
                return;
            }
            
            if (_enableDebugLog)
            {
                Debug.Log($"[AttackState] 📨 在攻击状态下接收到命令 - {command.Id} (优先级: {command.Priority})");
            }
            
            // 在攻击状态下，命令的打断逻辑由 CommandProcessor 和 StateMachine 处理
            // 这里主要用于调试和日志记录
            // 如果新命令优先级更高，StateMachine 会调用 Exit() 然后切换到新状态
        }
        
        #endregion
        
        #region Private Methods
        
        /// <summary>
        /// 切换回待机状态
        /// </summary>
        private void ReturnToIdle()
        {
            if (_stateMachine == null)
            {
                Debug.LogError("[AttackState] 无法切换回待机状态：状态机引用为空");
                return;
            }
            
            if (_owner == null)
            {
                Debug.LogError("[AttackState] 无法切换回待机状态：角色引用为空");
                return;
            }
            
            // 创建新的 IdleState 并切换
            IdleState idleState = new IdleState(_owner);
            _stateMachine.ChangeState(idleState);
            
            // 通知 CommandProcessor 命令已完成
            NotifyCommandCompleted();
        }
        
        /// <summary>
        /// 通知 CommandProcessor 命令已完成
        /// </summary>
        private void NotifyCommandCompleted()
        {
            _owner?.CommandProcessor?.NotifyCommandCompleted();
        }
        
        /// <summary>
        /// 【修复问题3】调整朝向，面向对手
        /// 确保攻击时角色面向对手，提高攻击命中率
        /// </summary>
        private void AdjustFacingToOpponent()
        {
            if (_owner == null || _owner.Sensor == null)
            {
                return;
            }
            
            SpatialSensor sensor = _owner.Sensor;
            if (sensor == null || sensor.Opponent == null)
            {
                return;
            }
            
            Transform selfTransform = _owner.transform;
            Transform opponentTransform = sensor.Opponent;
            
            if (selfTransform == null || opponentTransform == null)
            {
                return;
            }
            
            // 计算朝向对手的方向
            Vector3 directionToOpponent = (opponentTransform.position - selfTransform.position).normalized;
            directionToOpponent.y = 0; // 只在水平面旋转
            
            if (directionToOpponent != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToOpponent);
                
                // 计算当前角度差
                float angle = Vector3.Angle(selfTransform.forward, directionToOpponent);
                
                // 如果角度差大于5度，才进行调整（避免微小调整）
                if (angle > 5f)
                {
                    selfTransform.rotation = Quaternion.Slerp(selfTransform.rotation, targetRotation, 1.0f); // 立即旋转
                    
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[AttackState] 🔄 调整朝向面向对手，角度差: {angle:F1}度");
                    }
                }
            }
        }
        
        // =======================================================
        // 注意：模拟命中检测已移除
        // 物理碰撞检测由 RagdollCollisionReceiver 通过 Ragdoll Animator 2 插件的事件系统自动处理
        // =======================================================
        
        #endregion
        
        #region Public Properties
        
        /// <summary>
        /// 获取已流逝的时间
        /// </summary>
        public float ElapsedTime => _elapsedTime;
        
        /// <summary>
        /// 获取动作配置
        /// </summary>
        public ActionConfigSO Config => _config;
        
        /// <summary>
        /// 获取动作进度（0-1）
        /// </summary>
        public float Progress
        {
            get
            {
                if (_config == null || _config.ActionDuration <= 0)
                {
                    return 0f;
                }
                return Mathf.Clamp01(_elapsedTime / _config.ActionDuration);
            }
        }
        
        #endregion
    }
}

