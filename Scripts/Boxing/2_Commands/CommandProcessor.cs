using UnityEngine;
using Boxing.Combat;

namespace Boxing.Commands
{
    /// <summary>
    /// 命令执行裁决器
    /// 
    /// 职责：命令执行裁决。负责接收命令、执行冲突解析、冷却/体力验证，并驱动命令执行流程。
    /// 
    /// 仲裁者 (Arbitrator)：它接收 CommandQueue 中的命令，并严格依照 ICommand.Priority 属性，
    /// 通过 ResolveConflict() 方法来处理同一时间窗口内的命令冲突。
    /// 
    /// 验证者 (Validator)：它在执行前必须调用 CheckStamina() 和 CheckCooldown() 来验证资源是否可用。
    /// 它确保了只有资源充足且符合逻辑规则的命令才能进入执行阶段。
    /// 
    /// 执行者 (Executor)：通过 ProcessCommands() 方法，它最终触发被接受命令的 ICommand.Execute() 方法，
    /// 从而启动角色的状态转移和资源消耗流程。
    /// </summary>
    public class CommandProcessor
    {
        #region Private Fields
        
        /// <summary>
        /// 宿主角色，用于访问其 StaminaSystem, CooldownSystem, StateMachine
        /// </summary>
        private Boxing.Character.CharacterBase _owner;
        
        /// <summary>
        /// 待处理的命令队列
        /// </summary>
        private CommandQueue _commandQueue;
        
        /// <summary>
        /// 当前正在执行的命令（用于冲突检测）
        /// </summary>
        private ICommand _currentAction;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 初始化命令处理器
        /// </summary>
        /// <param name="owner">宿主角色</param>
        public CommandProcessor(Boxing.Character.CharacterBase owner)
        {
            if (owner == null)
            {
                Debug.LogError("[CommandProcessor] 初始化失败：宿主角色不能为空");
            }
            
            _owner = owner;
            _commandQueue = new CommandQueue();
            _currentAction = null;
            
            if (_enableDebugLog)
            {
                Debug.Log($"[CommandProcessor] 初始化完成 - 宿主角色: {(_owner != null ? _owner.Name : "null")}");
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 接收命令，将其加入队列等待处理
        /// </summary>
        /// <param name="command">待处理的命令</param>
        public void Enqueue(ICommand command)
        {
            if (command == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[CommandProcessor] 尝试加入空命令，已忽略");
                }
                return;
            }
            
            _commandQueue.Enqueue(command);
            
            if (_enableDebugLog)
            {
                Debug.Log($"[CommandProcessor] 📥 命令已加入队列 - {command.Id} (优先级: {command.Priority})");
            }
        }
        
        /// <summary>
        /// 驱动命令队列，执行裁决和执行流程
        /// 
        /// 【职责划分】
        /// - CanExecute() 负责检查状态机状态（Stun/KO）
        /// - CommandProcessor 负责检查资源（体力、冷却）
        /// 避免重复检查，职责清晰
        /// </summary>
        public void ProcessCommands()
        {
            // 处理队列中的命令（每次只处理一个，避免在同一帧执行多个命令）
            if (!_commandQueue.IsEmpty)
            {
                ICommand nextCommand = _commandQueue.Dequeue();
                
                if (nextCommand == null)
                {
                    return;
                }
                
                // 【修复】首先使用命令自身的 CanExecute 检查状态（Stun/KO）
                // CanExecute() 现在只检查状态机状态，不再检查资源
                if (!nextCommand.CanExecute(_owner))
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[CommandProcessor] ⚠️ 命令无法执行（CanExecute 返回 false）- {nextCommand.Id}");
                    }
                    return;
                }
                
                // 【修复】资源检查由 CommandProcessor 统一负责
                // 不再与 CanExecute() 重复检查
                if (!CheckStamina(nextCommand))
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[CommandProcessor] ⚠️ 体力不足，跳过命令 - {nextCommand.Id} (需要: {nextCommand.StaminaCost})");
                    }
                    return;
                }
                
                if (!CheckCooldown(nextCommand))
                {
                    if (_enableDebugLog)
                    {
                        Debug.LogWarning($"[CommandProcessor] ⚠️ 命令仍在冷却中，跳过 - {nextCommand.Id}");
                    }
                    return;
                }
                
                // 处理冲突（根据优先级裁决）
                ICommand commandToExecute = ResolveConflict(nextCommand, _currentAction);
                
                if (commandToExecute != null)
                {
                    // 如果新命令要执行，且当前有正在执行的命令，记录中断
                    if (_currentAction != null && commandToExecute == nextCommand)
                    {
                        if (_enableDebugLog)
                        {
                            Debug.Log($"[CommandProcessor] 🔄 命令中断 - 当前: {_currentAction.Id} (优先级: {_currentAction.Priority}) → 新命令: {nextCommand.Id} (优先级: {nextCommand.Priority})");
                        }
                    }
                    
                    // 执行命令
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[CommandProcessor] ▶️ 执行命令 - {commandToExecute.Id}");
                    }
                    
                    commandToExecute.Execute(_owner);
                    _currentAction = commandToExecute;
                }
                else
                {
                    // 冲突裁决决定不执行新命令
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[CommandProcessor] ⏸️ 命令被忽略（优先级较低）- {nextCommand.Id} (优先级: {nextCommand.Priority})");
                    }
                }
            }
        }
        
        /// <summary>
        /// 通知命令处理器当前命令已完成（由状态机调用）
        /// </summary>
        public void NotifyCommandCompleted()
        {
            if (_currentAction != null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[CommandProcessor] ✅ 命令已完成 - {_currentAction.Id}");
                }
                _currentAction = null;
            }
        }
        
        /// <summary>
        /// 清除当前正在执行的命令（用于重置或错误恢复）
        /// </summary>
        public void ClearCurrentAction()
        {
            _currentAction = null;
        }
        
        /// <summary>
        /// 清空命令队列
        /// </summary>
        public void ClearQueue()
        {
            _commandQueue.Clear();
            if (_enableDebugLog)
            {
                Debug.Log("[CommandProcessor] 🗑️ 命令队列已清空");
            }
        }
        
        #endregion
        
        #region Private Validation Methods
        
        /// <summary>
        /// 验证体力是否足够执行命令
        /// 
        /// 【修复】移除临时绕过逻辑，系统缺失时返回 false 并记录错误
        /// </summary>
        /// <param name="command">待验证的命令</param>
        /// <returns>是否有足够的体力</returns>
        private bool CheckStamina(ICommand command)
        {
            if (command == null || _owner == null)
            {
                return false;
            }
            
            // 如果命令不需要消耗体力，直接通过
            if (command.StaminaCost <= 0)
            {
                return true;
            }
            
            // 获取 StaminaSystem
            StaminaSystem staminaSystem = _owner?.StaminaSystem;
            
            if (staminaSystem == null)
            {
                // 【修复】改为错误日志，不再临时绕过
                Debug.LogError("[CommandProcessor] ❌ StaminaSystem 未找到，无法检查体力！请确保 CharacterBase 正确初始化。");
                return false; // 改为返回 false，强制系统完整性
            }
            
            // 检查体力是否足够
            bool canConsume = staminaSystem.CanConsume(command.StaminaCost);
            
            if (_enableDebugLog && !canConsume)
            {
                float currentStamina = staminaSystem.GetCurrentStamina();
                Debug.LogWarning($"[CommandProcessor] 体力不足 - 当前: {currentStamina}, 需要: {command.StaminaCost}");
            }
            
            return canConsume;
        }
        
        /// <summary>
        /// 验证命令是否处于冷却状态
        /// 
        /// 【修复】移除临时绕过逻辑，系统缺失时返回 false 并记录错误
        /// </summary>
        /// <param name="command">待验证的命令</param>
        /// <returns>是否不在冷却中（true = 可以执行，false = 仍在冷却）</returns>
        private bool CheckCooldown(ICommand command)
        {
            if (command == null || _owner == null)
            {
                return false;
            }
            
            // 如果命令没有冷却时间，直接通过
            if (command.Cooldown <= 0)
            {
                return true;
            }
            
            // 获取 CooldownSystem
            CooldownSystem cooldownSystem = _owner?.CooldownSystem;
            
            if (cooldownSystem == null)
            {
                // 【修复】改为错误日志，不再临时绕过
                Debug.LogError("[CommandProcessor] ❌ CooldownSystem 未找到，无法检查冷却！请确保 CharacterBase 正确初始化。");
                return false; // 改为返回 false，强制系统完整性
            }
            
            // 检查是否在冷却中（CheckCooldown 返回 true 表示在冷却中）
            bool isOnCooldown = cooldownSystem.CheckCooldown(command.Id);
            
            if (_enableDebugLog && isOnCooldown)
            {
                float remaining = cooldownSystem.GetRemainingCooldown(command.Id);
                Debug.LogWarning($"[CommandProcessor] 命令仍在冷却中 - {command.Id}, 剩余时间: {remaining:F2}秒");
            }
            
            // 返回相反值：不在冷却中 = true（可以执行）
            return !isOnCooldown;
        }
        
        #endregion
        
        #region Conflict Resolution
        
        /// <summary>
        /// 根据 Priority 属性，裁决命令间的冲突
        /// </summary>
        /// <param name="newCommand">新命令</param>
        /// <param name="currentAction">当前正在执行的命令</param>
        /// <returns>最终被执行的命令，如果冲突则返回优先级更高的命令，如果应该忽略新命令则返回 null</returns>
        private ICommand ResolveConflict(ICommand newCommand, ICommand currentAction)
        {
            if (newCommand == null)
            {
                return null;
            }
            
            // 如果当前没有正在执行的命令，直接执行新命令
            if (currentAction == null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[CommandProcessor] 无冲突，直接执行新命令 - {newCommand.Id} (优先级: {newCommand.Priority})");
                }
                return newCommand;
            }
            
            // 根据优先级裁决
            // 优先级数字越大，优先级越高
            if (newCommand.Priority > currentAction.Priority)
            {
                // 新命令优先级更高，中断当前命令，执行新命令
                if (_enableDebugLog)
                {
                    Debug.Log($"[CommandProcessor] 🔄 优先级裁决：新命令优先级更高 - {newCommand.Id} ({newCommand.Priority}) > {currentAction.Id} ({currentAction.Priority})");
                }
                return newCommand;
            }
            else if (newCommand.Priority < currentAction.Priority)
            {
                // 当前命令优先级更高，继续执行当前命令，忽略新命令
                if (_enableDebugLog)
                {
                    Debug.Log($"[CommandProcessor] ⏸️ 优先级裁决：当前命令优先级更高 - {currentAction.Id} ({currentAction.Priority}) > {newCommand.Id} ({newCommand.Priority})");
                }
                return null;
            }
            else
            {
                // 优先级相同，执行新命令（后到先执行，覆盖当前命令）
                if (_enableDebugLog)
                {
                    Debug.Log($"[CommandProcessor] 🔄 优先级相同，执行新命令（覆盖当前）- {newCommand.Id} (优先级: {newCommand.Priority})");
                }
                return newCommand;
            }
        }
        
        #endregion
    }
}

