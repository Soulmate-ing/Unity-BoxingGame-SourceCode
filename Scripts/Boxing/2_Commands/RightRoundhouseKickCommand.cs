using UnityEngine;
using Boxing.Data;
using Boxing.States;
using Boxing.Character;

namespace Boxing.Commands
{
    /// <summary>
    /// 右回旋踢命令
    /// 
    /// RightRoundhouseKickCommand 是一个高度内聚的数据传输对象（DTO）。
    /// 它的职责不是执行右回旋踢（那是 AttackState 的任务），而是封装所有关于"右回旋踢"的执行数据
    /// （如 ActionConfigSO、Cost、Priority），并提供统一的接口 (ICommand)。
    /// 它将用户的输入意图与角色本身解耦，确保输入层和核心战斗系统的低耦合通信。
    /// </summary>
    public class RightRoundhouseKickCommand : ICommand
    {
        // =======================================================
        // A. 依赖的数据模型/变量 (内部引用)
        // =======================================================
        
        /// <summary>
        /// 动作的所有配置数据，必须通过构造函数注入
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
        /// </summary>
        public int Priority { get; }
        
        /// <summary>
        /// 执行所需的体力成本
        /// </summary>
        public float StaminaCost { get; }
        
        /// <summary>
        /// 执行后的冷却时长
        /// </summary>
        public float Cooldown { get; }
        
        // =======================================================
        // C. 构造函数
        // =======================================================
        
        /// <summary>
        /// 初始化右回旋踢命令
        /// </summary>
        /// <param name="actionConfig">动作配置数据（必须提供）</param>
        public RightRoundhouseKickCommand(ActionConfigSO actionConfig)
        {
            if (actionConfig == null)
            {
                throw new System.ArgumentNullException(nameof(actionConfig), "ActionConfigSO 不能为空");
            }
            
            _actionConfig = actionConfig;
            
            // 从 ActionConfigSO 读取数据填充属性
            Id = "RightRoundhouseKick";
            Priority = _actionConfig.InterruptPriority;
            StaminaCost = _actionConfig.StaminaCost;
            Cooldown = _actionConfig.CooldownDuration;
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
            
            // 【修复】只检查状态机状态，资源检查由 CommandProcessor 负责
            if (!CheckCharacterState(source))
            {
                return false;
            }
            
            return true;
        }
        
        /// <summary>
        /// 消耗资源并委托给状态机启动 AttackState
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        public void Execute(CharacterBase source)
        {
            if (source == null)
            {
                Debug.LogError("[RightRoundhouseKickCommand] 执行命令失败：角色为空");
                return;
            }
            
            // 1. 消耗体力
            ConsumeStamina(source);
            
            // 2. 启动冷却
            StartCooldown(source);
            
            // 3. 委托状态机切换到 AttackState
            ChangeToAttackState(source);
            
            Debug.Log($"[RightRoundhouseKickCommand] ✅ 执行右回旋踢命令 - 配置: {_actionConfig.name}, 体力消耗: {StaminaCost}, 冷却: {Cooldown}秒");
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
                Debug.LogError("[RightRoundhouseKickCommand] ❌ StateMachine 未找到，无法检查角色状态");
                return false;
            }
            
            // 获取当前状态
            IState currentState = source.StateMachine.GetCurrentState();
            
            // 如果当前在 KO 状态，不允许执行命令
            if (currentState is KOState)
            {
                Debug.LogWarning("[RightRoundhouseKickCommand] ⚠️ 角色处于 KO 状态，无法执行命令");
                return false;
            }
            
            // 如果当前在 Stun 状态，不允许执行命令
            if (currentState is StunState)
            {
                Debug.LogWarning("[RightRoundhouseKickCommand] ⚠️ 角色处于硬直状态，无法执行命令");
                return false;
            }
            
            // 其他状态（Idle、Attack）允许执行命令
            return true;
        }
        
        /// <summary>
        /// 消耗体力
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        private void ConsumeStamina(CharacterBase source)
        {
            if (StaminaCost <= 0)
            {
                return;
            }
            
            // 直接访问 StaminaSystem 属性
            if (source.StaminaSystem == null)
            {
                Debug.LogWarning("[RightRoundhouseKickCommand] ⚠️ StaminaSystem 未找到，无法消耗体力");
                return;
            }
            
            bool consumed = source.StaminaSystem.Consume(StaminaCost);
            if (!consumed)
            {
                Debug.LogWarning($"[RightRoundhouseKickCommand] ⚠️ 体力不足，无法消耗 {StaminaCost} 点体力");
            }
            else
            {
                Debug.Log($"[RightRoundhouseKickCommand] 💪 消耗体力: {StaminaCost}, 剩余: {source.StaminaSystem.GetCurrentStamina():F1}");
            }
        }
        
        /// <summary>
        /// 启动冷却
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        private void StartCooldown(CharacterBase source)
        {
            if (Cooldown <= 0)
            {
                return;
            }
            
            // 直接访问 CooldownSystem 属性
            if (source.CooldownSystem == null)
            {
                Debug.LogWarning("[RightRoundhouseKickCommand] ⚠️ CooldownSystem 未找到，无法启动冷却");
                return;
            }
            
            source.CooldownSystem.StartCooldown(Id, Cooldown);
            Debug.Log($"[RightRoundhouseKickCommand] ⏱️ 启动冷却: {Id}, 持续时间: {Cooldown}秒");
        }
        
        /// <summary>
        /// 切换到攻击状态
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        private void ChangeToAttackState(CharacterBase source)
        {
            // 直接访问 StateMachine 属性
            if (source.StateMachine == null)
            {
                Debug.LogError("[RightRoundhouseKickCommand] ❌ 状态机引用为空，无法切换到攻击状态");
                return;
            }
            
            // 创建 AttackState 并切换
            AttackState attackState = new AttackState(source, _actionConfig, source.StateMachine);
            bool changed = source.StateMachine.ChangeState(attackState);
            
            if (!changed)
            {
                Debug.LogWarning("[RightRoundhouseKickCommand] ⚠️ 状态切换失败，可能当前状态不允许转换");
            }
        }
        
        #endregion
    }
}

