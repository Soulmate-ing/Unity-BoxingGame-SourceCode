using UnityEngine;
using Boxing.Commands;
using Boxing.Character;
using Boxing.Combat;
using Boxing.Physics;

namespace Boxing.States
{
    /// <summary>
    /// 待机状态
    /// 
    /// 职责：处理待机逻辑。作为角色的默认基准状态，允许体力等资源恢复，并等待新命令触发状态切换。
    /// 
    /// IdleState 是 StateMachine 中的基础状态和安全返回点。
    /// 它的职责是高度内聚的：维持角色的被动待机行为。
    /// 它不执行任何主动操作（Update 逻辑极简），其核心价值在于允许资源恢复（如体力），
    /// 并作为所有动作（如 AttackState）执行完毕后的最终过渡目标。
    /// </summary>
    public class IdleState : IState
    {
        #region Private Fields
        
        /// <summary>
        /// 缓存所属角色的引用
        /// </summary>
        private CharacterBase _owner;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 初始化待机状态
        /// </summary>
        /// <param name="owner">所属角色</param>
        public IdleState(CharacterBase owner)
        {
            _owner = owner;
        }
        
        #endregion
        
        #region IState Implementation
        
        /// <summary>
        /// 状态被切换进来时执行，进行初始化和资源启动
        /// </summary>
        public void Enter()
        {
            if (_enableDebugLog) 
            {
                Debug.Log("[IdleState] ▶️ 进入待机状态");
            }
            
            // 【修复动画持续播放问题】重置移动动画参数，确保从移动状态切换过来时动画正确停止
            ResetMovementAnimation();
            
            // 【核心原则】进入idle状态必须面朝敌人
            // 设置目标敌人，让 HybridController 持续面向敌人
            var hybridController = GetHybridController();
            if (hybridController != null && _owner?.Sensor?.Opponent != null)
            {
                hybridController.SetTargetOpponent(_owner.Sensor.Opponent);
            }
            
            // 允许体力系统开始恢复
            // 体力恢复将在 Update() 中持续进行
        }
        
        /// <summary>
        /// 状态被切换出去时执行，进行清理和资源释放
        /// </summary>
        public void Exit()
        {
            if (_enableDebugLog)
            {
                Debug.Log("[IdleState] 🔄 退出待机状态");
            }
            
            // 停止体力恢复（如果需要）
            // 注意：实际上体力恢复是持续的，不需要特别停止
        }
        
        /// <summary>
        /// 每帧持续执行的逻辑，用于计时、检测和状态退出
        /// </summary>
        public void Update()
        {
            // 待机状态下每帧的逻辑：恢复体力
            _owner?.StaminaSystem?.Recover(Time.deltaTime);
            
            // 【核心原则】持续面向敌人，确保角色始终面向敌人（±10度容忍值）
            var hybridController = GetHybridController();
            if (hybridController != null && _owner?.Sensor?.Opponent != null)
            {
                float rotationSpeed = _owner.Stats?.RotationSpeed ?? 360f;
                hybridController.FaceTargetOpponent(rotationSpeed);
            }
        }
        
        /// <summary>
        /// 接收 ICommand，用于处理状态中途被打断或执行新命令的逻辑
        /// </summary>
        /// <param name="command">接收到的命令</param>
        /// <remarks>
        /// 在待机状态下，命令应该由 CommandProcessor 处理，然后通过状态机切换状态。
        /// 这里主要用于处理特殊情况或调试。
        /// </remarks>
        public void OnCommand(ICommand command)
        {
            if (command == null)
            {
                return;
            }
            
            if (_enableDebugLog)
            {
                Debug.Log($"[IdleState] 📨 在待机状态下接收到命令 - {command.Id}");
            }
            
            // 在待机状态下，命令通常由 CommandProcessor 处理
            // 然后通过 StateMachine.ChangeState() 切换到相应的状态（如 AttackState）
            // 这里不需要直接处理，因为状态切换由 CommandProcessor 和 StateMachine 管理
        }
        
        #endregion
        
        #region Private Methods
        
        /// <summary>
        /// 重置移动动画参数
        /// 确保从移动状态切换过来时动画正确停止
        /// </summary>
        private void ResetMovementAnimation()
        {
            if (_owner == null || _owner.transform == null)
            {
                return;
            }
            
            // 获取 HybridController 引用
            var hybridController = GetHybridController();
            
            if (hybridController != null)
            {
                hybridController.StopMovement();
                
                if (_enableDebugLog)
                {
                    Debug.Log("[IdleState] 🔄 已重置移动动画参数");
                }
            }
        }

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
        
        #endregion
    }
}

