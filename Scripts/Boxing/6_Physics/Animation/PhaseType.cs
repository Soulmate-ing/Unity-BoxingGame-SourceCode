namespace Boxing.Animation
{
    /// <summary>
    /// 动作执行的生命周期阶段
    ///
    /// 这是整个物理系统的**"时间词汇表"**。它定义了一个动作在执行过程中必须经历的生命周期。
    /// 作用：将连续的时间（如 0.0s ~ 1.0s）切分为离散的、有逻辑意义的阶段。
    /// </summary>
    public enum PhaseType
    {
        /// <summary>
        /// 无动作/空闲状态 (默认值)
        /// 重要补充：表示当前没有动作，或者动作已结束。防止逻辑初始化时的错误。
        /// </summary>
        None = 0,

        /// <summary>
        /// 启动/蓄力阶段 (Startup)
        /// 特点：动画开始播放，物理权重逐渐增加，但伤害判定未开启。
        /// 此时物理权重通常从 0 升到 1。
        /// </summary>
        Startup,

        /// <summary>
        /// 生效/判定阶段 (Active)
        /// 特点：动作达到高潮，物理权重最大，RagdollCollisionReceiver 处于活跃状态。
        /// 拳头伸直、最具威胁的时刻。此时物理权重最大，碰撞检测开启。
        /// </summary>
        Active,

        /// <summary>
        /// 恢复/后摇阶段 (Recovery)
        /// 特点：动作即将结束，物理权重逐渐衰减，准备切回 Idle。
        /// 此时物理权重降低，准备回到 Idle。
        /// </summary>
        Recovery
    }
}
