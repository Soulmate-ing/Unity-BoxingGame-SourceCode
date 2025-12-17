using Boxing.Commands;

namespace Boxing.AI
{
    /// <summary>
    /// AI 策略接口
    /// 
    /// IAIStrategy 是您 AI 系统的可插拔"大脑"。
    /// 它的职责是高度内聚的：只负责根据当前战局（self, opponent）和时间（dt）来"决策"出一个 ICommand。
    /// 
    /// 它不关心命令如何执行（那是 CommandProcessor 的职责），也不关心命令的细节（那是 ActionConfig 的职责）。
    /// 这种设计使得 AI 逻辑与玩家的命令流共享同一个执行管道，确保了系统的公平性和一致性。
    /// 
    /// 封装 AI 的决策逻辑，允许 AIController 动态切换不同的行为模式（如随机、激进、防御）。
    /// 这是 B 承诺提供给 A 的 AI"大脑"的接口。
    /// </summary>
    public interface IAIStrategy
    {
        // =======================================================
        // A. 依赖的数据模型/变量 (无内部变量)
        // =======================================================
        
        // (接口不包含变量，只定义契约)
        
        // =======================================================
        // B. 核心方法 (对外契约)
        // =======================================================
        
        /// <summary>
        /// 初始化 AI 策略
        /// 传入 AI 自身和对手的引用，供决策时评估
        /// </summary>
        /// <param name="self">AI 自身角色</param>
        /// <param name="opponent">对手角色</param>
        void Initialize(Boxing.Character.CharacterBase self, Boxing.Character.CharacterBase opponent);
        
        /// <summary>
        /// AI 的核心决策方法
        /// 每帧或每周期调用，返回一个要执行的命令（或 null）
        /// </summary>
        /// <param name="dt">时间增量（delta time），用于计时和决策延迟</param>
        /// <returns>要执行的命令，如果当前不需要执行命令则返回 null</returns>
        ICommand Decide(float dt);
    }
}

