using UnityEngine;
using Boxing.Character;
using Boxing.States;
using Boxing.Data;

namespace Boxing.Commands
{
    /// <summary>
    /// 打招呼命令
    /// 
    /// HelloCommand 是一个简单的交互命令，用于测试和演示。
    /// 它不进入攻击状态，只是执行一个简单的打招呼动作。
    /// 可以用于测试语音输入系统或作为非战斗交互命令的示例。
    /// </summary>
    public class HelloCommand : ICommand
    {
        // =======================================================
        // A. 依赖的数据模型/变量 (内部引用)
        // =======================================================
        
        /// <summary>
        /// 动作的所有配置数据（可选，如果有则播放动画，否则只打印日志）
        /// </summary>
        private readonly ActionConfigSO _actionConfig;
        
        // =======================================================
        // B. 核心属性 (ICommand 接口实现)
        // =======================================================
        
        /// <summary>
        /// 命令的唯一标识符
        /// </summary>
        public string Id { get; }
        
        /// <summary>
        /// 命令的优先级（用于冲突仲裁）
        /// 打招呼命令优先级较低，可以被攻击命令打断
        /// </summary>
        public int Priority { get; }
        
        /// <summary>
        /// 执行所需的体力成本
        /// 打招呼不需要消耗体力
        /// </summary>
        public float StaminaCost { get; }
        
        /// <summary>
        /// 执行后的冷却时长
        /// 打招呼不需要冷却时间
        /// </summary>
        public float Cooldown { get; }
        
        // =======================================================
        // C. 构造函数
        // =======================================================
        
        /// <summary>
        /// 初始化打招呼命令
        /// </summary>
        public HelloCommand(ActionConfigSO actionConfig = null)
        {
            _actionConfig = actionConfig;
            
            Id = "Hello";
            Priority = _actionConfig?.InterruptPriority ?? 1;
            StaminaCost = _actionConfig?.StaminaCost ?? 0f;
            Cooldown = _actionConfig?.CooldownDuration ?? 0f;
        }
        
        // =======================================================
        // D. 核心方法 (ICommand 接口实现)
        // =======================================================
        
        /// <summary>
        /// 检查角色状态（如是否 Stun/KO）
        /// 
        /// 【职责划分】CanExecute() 只检查状态机状态，不检查资源（体力、冷却）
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
            
            // 只检查状态机状态，资源检查由 CommandProcessor 负责
            if (!CheckCharacterState(source))
            {
                return false;
            }
            
            return true;
        }
        
        /// <summary>
        /// 执行打招呼命令
        /// 不进入攻击状态，只是执行一个简单的交互动作
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        public void Execute(CharacterBase source)
        {
            if (source == null)
            {
                Debug.LogError("[HelloCommand] 执行命令失败：角色为空");
                return;
            }
            
            // 如果有 ActionConfigSO，进入 AttackState 播放动画
            if (_actionConfig != null)
            {
                // 委托状态机切换到 AttackState（与 LeftHookCommand 一致）
                ChangeToAttackState(source);
                Debug.Log($"[HelloCommand] ✅ 执行打招呼命令 - 配置: {_actionConfig.name}");
            }
            else
            {
                // 如果没有配置，只打印日志（向后兼容）
                Debug.Log($"[HelloCommand] �� {source.Name} 说：你好！");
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
                Debug.LogError("[HelloCommand] ❌ StateMachine 未找到，无法检查角色状态");
                return false;
            }
            
            // 获取当前状态
            IState currentState = source.StateMachine.GetCurrentState();
            
            // 如果当前在 KO 状态，不允许执行命令
            if (currentState is KOState)
            {
                Debug.LogWarning("[HelloCommand] ⚠️ 角色处于 KO 状态，无法执行命令");
                return false;
            }
            
            // 打招呼命令可以在 Stun 状态执行（作为特殊交互）
            // 但为了安全起见，暂时不允许在 Stun 状态执行
            if (currentState is StunState)
            {
                Debug.LogWarning("[HelloCommand] ⚠️ 角色处于硬直状态，无法执行命令");
                return false;
            }
            
            // 其他状态（Idle、Attack）允许执行命令
            return true;
        }
        
        // 添加 ChangeToAttackState 方法（参考 LeftHookCommand）
        private void ChangeToAttackState(CharacterBase source)
        {
            if (source.StateMachine == null)
            {
                Debug.LogError("[HelloCommand] ❌ 状态机引用为空，无法切换到攻击状态");
                return;
            }
            
            AttackState attackState = new AttackState(source, _actionConfig, source.StateMachine);
            bool changed = source.StateMachine.ChangeState(attackState);
            
            if (!changed)
            {
                Debug.LogWarning("[HelloCommand] ⚠️ 状态切换失败，可能当前状态不允许转换");
            }
        }
        
        #endregion
    }
}

