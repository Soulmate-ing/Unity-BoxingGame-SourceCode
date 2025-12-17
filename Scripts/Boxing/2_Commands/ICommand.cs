namespace Boxing.Commands
{
    /// <summary>
    /// 命令抽象契约
    /// 定义所有输入意图必须遵循的规范，并作为数据载体启动流程。
    /// 
    /// 核心职责可概括为：决策、消耗与启动。
    /// ICommand 负责通过 Priority 和 Id 解决命令冲突；
    /// 通过 CanExecute() 方法进行资源预检（检查体力、冷却和角色状态），严格禁止在不合法状态下执行；
    /// 一旦通过验证，它会立即消耗资源，并以 ActionConfigSO 作为数据载体，
    /// 将控制权严格委托给状态机 (StateMachine.ChangeState)，
    /// 绝不直接调用任何底层组件（如动画或物理），从而确保了战斗逻辑的清晰、可控和数据驱动。
    /// </summary>
    public interface ICommand
    {
        // A. 属性 (只读数据)
        
        /// <summary>
        /// 唯一标识，用于冷却系统和日志
        /// </summary>
        string Id { get; }
        
        /// <summary>
        /// 优先级，用于 CommandProcessor 解决冲突
        /// </summary>
        int Priority { get; }
        
        /// <summary>
        /// 体力成本，用于 CanExecute 预检
        /// </summary>
        float StaminaCost { get; }
        
        /// <summary>
        /// 冷却时间，用于 Execute 启动计时
        /// </summary>
        float Cooldown { get; }
        
        // B. 核心方法
        
        /// <summary>
        /// 状态和资源检查，纯查询
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        /// <returns>是否可以执行</returns>
        bool CanExecute(Boxing.Character.CharacterBase source);
        
        /// <summary>
        /// 消耗资源并委托状态机启动动作
        /// </summary>
        /// <param name="source">执行命令的角色</param>
        void Execute(Boxing.Character.CharacterBase source);
    }
}

