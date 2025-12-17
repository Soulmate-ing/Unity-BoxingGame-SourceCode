using UnityEngine;
using Boxing.Commands;
using Boxing.Character;
using Boxing.Combat;
using Boxing.Events;
using FIMSpace.FProceduralAnimation;

namespace Boxing.States
{
    /// <summary>
    /// 硬直状态
    ///
    /// 职责：处理受击硬直逻辑。当角色受到有效伤害时，强制中断当前所有动作，使角色在一定时间内失去控制权，并触发物理受击反馈。
    ///
    /// StunState 是状态机中的**"中断"状态，是实现打击感和战斗节奏的核心。它的职责高度内聚**：
    /// 强制使角色在一段时间内失去控制。它由 DamageHandler 在逻辑判断（伤害/冲量达到阈值）后被动触发。
    /// 在 Enter() 时，它必须立即调用 HybridController.StopAction() 来清理执行层，
    /// 并调用 RagdollReactionSystem.TriggerReaction() 来激活物理反馈；
    /// 在 Update() 中，它仅负责计时，并在时间结束后将状态机安全地切换回 IdleState（或 RecoveryState）。
    /// </summary>
    public class StunState : IState
    {
        #region Private Fields

        /// <summary>
        /// 缓存所属角色的引用
        /// </summary>
        private CharacterBase _owner;

        /// <summary>
        /// 硬直持续时间（由 DamageHandler 计算）
        /// </summary>
        private float _stunDuration;

        /// <summary>
        /// 已流逝的时间
        /// </summary>
        private float _elapsedTime;

        /// <summary>
        /// 触发本次硬直的命中数据
        /// </summary>
        private HitResult _hitResult;

        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;

        #endregion

        #region Constructor

        /// <summary>
        /// 初始化硬直状态
        /// </summary>
        /// <param name="hitResult">触发硬直的命中结果</param>
        public StunState(HitResult hitResult)
        {
            _hitResult = hitResult ?? throw new System.ArgumentNullException(nameof(hitResult));
            _stunDuration = hitResult.StunDuration;
            _elapsedTime = 0f;
        }

        #endregion

        #region IState Implementation

        /// <summary>
        /// 状态被切换进来时执行，进行初始化和资源启动
        /// </summary>
        public void Enter()
        {
            // 缓存角色引用
            _owner = _hitResult?.Target;
            _elapsedTime = 0f;

            if (_owner == null)
            {
                Debug.LogError("[StunState] Enter 失败：角色引用为空");
                return;
            }

            if (_enableDebugLog)
            {
                Debug.Log($"[StunState] ⚡ 进入硬直状态 - {_owner.Name}, 持续时间: {_stunDuration:F2}秒");
            }

            // Week 2: 通过事件系统通知 PlayerCharacterController 执行 Ragdoll 操作
            // 发布 StunStateEnterEvent，PlayerCharacterController 会订阅并执行相应的操作
            StunStateEnterEvent stunEvent = new StunStateEnterEvent(_owner, _hitResult);
            EventBus.Publish(stunEvent);

            if (_enableDebugLog)
            {
                Debug.Log($"[StunState] 🛑 已发布硬直状态进入事件，触发受击反馈");
            }
        }

        /// <summary>
        /// 状态被切换出去时执行，进行清理和资源释放
        /// </summary>
        public void Exit()
        {
            if (_owner == null)
            {
                return;
            }

            if (_enableDebugLog)
            {
                Debug.Log($"[StunState] 🔄 退出硬直状态 - {_owner.Name}");
            }

            // Week 2: 通知 PlayerCharacterController 重置覆盖混合值
            // 发布 StunStateExitEvent，PlayerCharacterController 会调用 User_ResetOverrideBlends
            StunStateExitEvent exitEvent = new StunStateExitEvent(_owner);
            EventBus.Publish(exitEvent);

            if (_enableDebugLog)
            {
                Debug.Log($"[StunState] 🔄 已发布硬直状态退出事件，重置覆盖混合值");
            }
        }

        /// <summary>
        /// 每帧持续执行的逻辑，用于计时、检测和状态退出
        /// </summary>
        public void Update()
        {
            if (_owner == null)
            {
                return;
            }

            // 更新计时器
            _elapsedTime += Time.deltaTime;

            // 检查硬直是否结束
            if (_elapsedTime >= _stunDuration)
            {
                // Week 2: 计时器结束后，通知 PlayerCharacterController 执行恢复操作
                // 发布 StunStateExitEvent，PlayerCharacterController 会调用 User_TransitionToStandingMode(0.8f)
                StunStateExitEvent exitEvent = new StunStateExitEvent(_owner);
                EventBus.Publish(exitEvent);

                // 切换回待机状态（这会触发 Exit()，Exit() 中会调用 User_ResetOverrideBlends）
                IdleState idleState = new IdleState(_owner);
                _owner.StateMachine.ChangeState(idleState);

                if (_enableDebugLog)
                {
                    Debug.Log($"[StunState] ✅ 硬直结束，切换回待机状态 - {_owner.Name}");
                }
            }
        }

        /// <summary>
        /// 接收 ICommand，用于处理状态中途被打断或执行新命令的逻辑
        /// </summary>
        /// <param name="command">接收到的命令</param>
        /// <remarks>
        /// 在硬直状态下，通常不响应新的命令，除非是特殊的中断命令（如 KO）。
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
                Debug.Log($"[StunState] 📨 在硬直状态下接收到命令 - {command.Id} (通常会被忽略)");
            }

            // 在硬直状态下，命令通常被忽略，除非是特殊的中断命令
            // TODO: 根据需要实现特殊命令处理逻辑
        }

        #endregion
    }
}
