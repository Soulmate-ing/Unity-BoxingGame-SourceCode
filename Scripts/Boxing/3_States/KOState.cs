using UnityEngine;
using Boxing.Commands;
using Boxing.Character;
using Boxing.Combat;
using Boxing.Events;
using FIMSpace.FProceduralAnimation;

namespace Boxing.States
{
    /// <summary>
    /// 击倒（KO）状态
    ///
    /// 职责：处理 KO 逻辑。作为最终状态，负责触发角色的死亡演出，并广播游戏结束事件，阻止角色后续所有行为。
    ///
    /// KOState 是状态机中的**"终端状态"，是战斗的终点。它的职责高度内聚**：
    /// 彻底停止角色的所有行为，切换到全布娃娃状态，并广播 KO 事件。
    /// 在 Enter() 时，它会立即停止所有逻辑动作，启用全布娃娃物理，施加最后一击冲量，并广播事件。
    /// 作为终端状态，Update() 和 Exit() 通常为空，除非游戏重置。
    /// </summary>
    public class KOState : IState
    {
        #region Private Fields

        /// <summary>
        /// 缓存所属角色的引用
        /// </summary>
        private CharacterBase _owner;

        /// <summary>
        /// 最后一击的命中结果（可选，用于施加冲量）
        /// </summary>
        private HitResult _finalHitResult;

        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;

        #endregion

        #region Constructor

        /// <summary>
        /// 初始化 KO 状态
        /// </summary>
        /// <param name="finalHitResult">最后一击的命中结果（可选）</param>
        public KOState(HitResult finalHitResult = null)
        {
            _finalHitResult = finalHitResult;
        }

        #endregion

        #region IState Implementation

        /// <summary>
        /// 状态被切换进来时执行，进行初始化和资源启动
        /// </summary>
        public void Enter()
        {
            // 注意：IState.Enter() 接口不接收参数，所以我们通过构造函数传递 finalHitResult
            // 从 HitResult 中获取角色引用
            _owner = _finalHitResult?.Target;

            if (_enableDebugLog)
            {
                string targetName = _owner != null ? _owner.Name : "Unknown";
                Debug.Log($"[KOState] 💀 进入 KO 状态 - {targetName} 被击倒！");
            }

            if (_owner == null)
            {
                Debug.LogError("[KOState] Enter 失败：角色引用为空");
                return;
            }

            // Week 2: 通过事件系统通知 PlayerCharacterController 执行 Ragdoll 操作
            // 发布 KOStateEnterEvent，PlayerCharacterController 会订阅并执行相应的操作
            KOStateEnterEvent koEvent = new KOStateEnterEvent(_owner, _finalHitResult);
            EventBus.Publish(koEvent);

            // 4. 广播 KOEvent（用于 UI 和其他系统）
            KOEvent gameEvent = new KOEvent(_owner, _finalHitResult?.Attacker);
            EventBus.Publish(gameEvent);

            if (_enableDebugLog)
            {
                Debug.Log($"[KOState] 📢 已发布 KO 状态进入事件和 KO 游戏事件");
            }
        }

        /// <summary>
        /// 状态被切换出去时执行，进行清理和资源释放
        /// </summary>
        /// <remarks>
        /// 终端状态通常不退出，除非重置游戏。
        /// 这里主要用于处理游戏重置时的清理逻辑。
        /// </remarks>
        public void Exit()
        {
            if (_owner == null)
            {
                return;
            }

            if (_enableDebugLog)
            {
                Debug.Log($"[KOState] 🔄 退出 KO 状态 - {_owner.Name} (通常只在游戏重置时发生)");
            }

            // TODO: 当需要支持游戏重置时，实现从全布娃娃状态恢复的逻辑
            // if (_owner.HybridController != null)
            // {
            //     _owner.HybridController.DisableFullRagdoll();
            //     _owner.HybridController.StartRecovery();
            // }
        }

        /// <summary>
        /// 每帧持续执行的逻辑，用于计时、检测和状态退出
        /// </summary>
        /// <remarks>
        /// 终端状态不执行任何 Update 逻辑，除非有特殊需求（如倒计时复活）。
        /// KO 状态会持续到游戏重置或角色复活。
        /// </remarks>
        public void Update()
        {
            // 终端状态不执行任何 Update 逻辑
            // 如果需要倒计时复活等功能，可以在这里实现
        }

        /// <summary>
        /// 接收 ICommand，用于处理状态中途被打断或执行新命令的逻辑
        /// </summary>
        /// <param name="command">接收到的命令</param>
        /// <remarks>
        /// 在 KO 状态下，角色已经失去控制，通常不响应任何命令。
        /// 这里主要用于处理特殊情况，如管理员命令或游戏重置。
        /// </remarks>
        public void OnCommand(ICommand command)
        {
            if (command == null)
            {
                return;
            }

            if (_enableDebugLog)
            {
                Debug.Log($"[KOState] 📨 在 KO 状态下接收到命令 - {command.Id} (通常会被忽略)");
            }

            // 在 KO 状态下，命令通常被完全忽略
            // TODO: 根据需要实现特殊命令处理逻辑（如复活命令）
        }

        #endregion
    }
}
