namespace Boxing.Events
{
    /// <summary>
    /// 生命值变化事件
    /// 
    /// 当角色的生命值发生变化时（受到伤害、恢复生命值等）发布此事件
    /// 订阅者：FightHUD（UI更新）、音效系统、特效系统等
    /// </summary>
    public class HealthChangedEvent
    {
        /// <summary>
        /// 当前生命值
        /// </summary>
        public float CurrentHealth { get; }
        
        /// <summary>
        /// 最大生命值
        /// </summary>
        public float MaxHealth { get; }
        
        /// <summary>
        /// 生命值百分比（0-1）
        /// </summary>
        public float HealthPercentage => MaxHealth > 0f ? CurrentHealth / MaxHealth : 0f;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="currentHealth">当前生命值</param>
        /// <param name="maxHealth">最大生命值</param>
        public HealthChangedEvent(float currentHealth, float maxHealth)
        {
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
        }
    }
}

