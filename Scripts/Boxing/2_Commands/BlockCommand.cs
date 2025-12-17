using UnityEngine;
using Boxing.Data;
using Boxing.States;
using Boxing.Character;
using Boxing.Events;

namespace Boxing.Commands
{
    /// <summary>
    /// 防御命令
    /// 
    /// BlockCommand 是一个高度内聚的数据传输对象（DTO）。
    /// 它的职责不是执行防御（那是 AttackState 的任务），而是封装所有关于"防御"的执行数据
    /// （如 ActionConfigSO、Cost、Priority），并提供统一的接口 (ICommand)。
    /// 它将用户的输入意图与角色本身解耦，确保输入层和核心战斗系统的低耦合通信。
    /// </summary>
    public class BlockCommand : ICommand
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
        /// 初始化防御命令
        /// </summary>
        /// <param name="actionConfig">动作配置数据（必须提供）</param>
        public BlockCommand(ActionConfigSO actionConfig)
        {
            if (actionConfig == null)
            {
                throw new System.ArgumentNullException(nameof(actionConfig), "ActionConfigSO 不能为空");
            }
            
            _actionConfig = actionConfig;
            
            // 从 ActionConfigSO 读取数据填充属性
            Id = "Block";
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
        /// 消耗资源并委托给状态机启动 BlockState
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        public void Execute(CharacterBase source)
        {
            if (source == null)
            {
                Debug.LogError("[BlockCommand] 执行命令失败：角色为空");
                return;
            }
            
            // 1. 消耗体力（初始消耗）
            ConsumeStamina(source);
            
            // 2. 启动冷却
            StartCooldown(source);
            
            // 3. 委托状态机切换到 BlockState（防御状态）
            ChangeToBlockState(source);
            
            Debug.Log($"[BlockCommand] ✅ 执行防御命令 - 配置: {_actionConfig.name}, 体力消耗: {StaminaCost}, 冷却: {Cooldown}秒");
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
                Debug.LogError("[BlockCommand] ❌ StateMachine 未找到，无法检查角色状态");
                return false;
            }
            
            // 获取当前状态
            IState currentState = source.StateMachine.GetCurrentState();
            
            // 如果当前在 KO 状态，不允许执行命令
            if (currentState is KOState)
            {
                Debug.LogWarning("[BlockCommand] ⚠️ 角色处于 KO 状态，无法执行命令");
                return false;
            }
            
            // 如果当前在 Stun 状态，不允许执行命令
            if (currentState is StunState)
            {
                Debug.LogWarning("[BlockCommand] ⚠️ 角色处于硬直状态，无法执行命令");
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
                Debug.LogWarning("[BlockCommand] ⚠️ StaminaSystem 未找到，无法消耗体力");
                return;
            }
            
            bool consumed = source.StaminaSystem.Consume(StaminaCost);
            if (!consumed)
            {
                Debug.LogWarning($"[BlockCommand] ⚠️ 体力不足，无法消耗 {StaminaCost} 点体力");
            }
            else
            {
                Debug.Log($"[BlockCommand] 💪 消耗体力: {StaminaCost}, 剩余: {source.StaminaSystem.GetCurrentStamina():F1}");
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
                Debug.LogWarning("[BlockCommand] ⚠️ CooldownSystem 未找到，无法启动冷却");
                return;
            }
            
            source.CooldownSystem.StartCooldown(Id, Cooldown);
            Debug.Log($"[BlockCommand] ⏱️ 启动冷却: {Id}, 持续时间: {Cooldown}秒");
        }
        
        /// <summary>
        /// 切换到防御状态
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        private void ChangeToBlockState(CharacterBase source)
        {
            // 直接访问 StateMachine 属性
            if (source.StateMachine == null)
            {
                Debug.LogError("[BlockCommand] ❌ 状态机引用为空，无法切换到防御状态");
                return;
            }
            
            // 创建 BlockState 并切换
            // 使用 -1 作为持续时间，表示持续防御直到命令结束或被其他命令打断
            // 伤害减免 50%，移动速度 30%，每秒消耗 5 点体力
            BlockState blockState = new BlockState(
                source, 
                _actionConfig, 
                source.StateMachine, 
                duration: -1f, 
                damageReduction: 0.5f, 
                staminaConsumptionPerSecond: 5.0f, 
                movementSpeedMultiplier: 0.3f
            );
            bool changed = source.StateMachine.ChangeState(blockState);
            
            if (!changed)
            {
                Debug.LogWarning("[BlockCommand] ⚠️ 状态切换失败，可能当前状态不允许转换");
            }
        }
        
        #endregion
    }
}

