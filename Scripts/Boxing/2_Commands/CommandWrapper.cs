using Boxing.Character;

namespace Boxing.Commands
{
    /// <summary>
    /// 命令包装器
    /// 
    /// 用于修改命令的优先级，而不改变命令的其他行为。
    /// 主要用于AI自驱动系统：AI创建的命令优先级设为0（低优先级），
    /// 玩家手动命令优先级为10（高优先级），确保玩家可以打断AI的动作。
    /// </summary>
    public class CommandWrapper : ICommand
    {
        /// <summary>
        /// 被包装的原始命令
        /// </summary>
        private readonly ICommand _wrappedCommand;
        
        /// <summary>
        /// 覆盖的优先级（如果为null，则使用原始命令的优先级）
        /// </summary>
        private readonly int? _overridePriority;
        
        /// <summary>
        /// 命令的唯一标识符（从原始命令获取）
        /// </summary>
        public string Id => _wrappedCommand.Id;
        
        /// <summary>
        /// 命令的优先级（如果设置了覆盖优先级，则使用覆盖值，否则使用原始命令的优先级）
        /// </summary>
        public int Priority => _overridePriority ?? _wrappedCommand.Priority;
        
        /// <summary>
        /// 执行所需的体力成本（从原始命令获取）
        /// </summary>
        public float StaminaCost => _wrappedCommand.StaminaCost;
        
        /// <summary>
        /// 执行后的冷却时长（从原始命令获取）
        /// </summary>
        public float Cooldown => _wrappedCommand.Cooldown;
        
        /// <summary>
        /// 初始化命令包装器
        /// </summary>
        /// <param name="wrappedCommand">要包装的原始命令</param>
        /// <param name="overridePriority">覆盖的优先级（可选，如果为null则使用原始命令的优先级）</param>
        public CommandWrapper(ICommand wrappedCommand, int? overridePriority = null)
        {
            _wrappedCommand = wrappedCommand ?? throw new System.ArgumentNullException(nameof(wrappedCommand));
            _overridePriority = overridePriority;
        }
        
        /// <summary>
        /// 检查角色状态（委托给原始命令）
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        /// <returns>是否可以执行</returns>
        public bool CanExecute(CharacterBase source)
        {
            return _wrappedCommand.CanExecute(source);
        }
        
        /// <summary>
        /// 执行命令（委托给原始命令）
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        public void Execute(CharacterBase source)
        {
            _wrappedCommand.Execute(source);
        }
    }
}


