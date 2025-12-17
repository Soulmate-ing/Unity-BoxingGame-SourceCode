using UnityEngine;
using Boxing.Events;

namespace Boxing.Combat
{
    /// <summary>
    /// 生命值管理系统
    /// 
    /// HealthSystem 是战斗系统中的"生命管理"模块。
    /// 它的职责是高度内聚的：只负责管理生命值这一个数值的增减和校验。
    /// 
    /// 它被 DamageHandler 修改（调用 TakeDamage），
    /// 并被 DamageHandler 查询（调用 IsKO），
    /// 确保战斗的生命值管理和状态决策。
    /// 
    /// 架构说明：
    /// - 与 StaminaSystem 和 CooldownSystem 的设计风格一致
    /// - 通过 CharacterStats 间接支持从 CharacterStatsConfigSO 读取配置
    /// - 发布 HealthChangedEvent 事件，供 UI 和其他系统订阅
    /// </summary>
    public class HealthSystem
    {
        #region Private Fields
        
        /// <summary>
        /// 角色的当前生命值
        /// </summary>
        private float _currentHealth;
        
        /// <summary>
        /// 引用角色的属性配置（如最大生命值）
        /// 注意：CharacterStats 已经包含了从 CharacterStatsConfigSO 读取的 MaxHealth
        /// </summary>
        private CharacterStats _config;
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 初始化生命值系统
        /// </summary>
        /// <param name="config">角色属性配置（已包含从 CharacterStatsConfigSO 读取的 MaxHealth）</param>
        public HealthSystem(CharacterStats config)
        {
            if (config == null)
            {
                // 使用默认配置
                _config = new CharacterStats();
            }
            else
            {
                _config = config;
            }
            
            // 初始化时生命值为满
            _currentHealth = _config.MaxHealth;
        }
        
        #endregion
        
        #region Public Properties
        
        /// <summary>
        /// 返回当前生命值
        /// </summary>
        /// <returns>当前生命值</returns>
        public float GetCurrentHealth()
        {
            return _currentHealth;
        }
        
        /// <summary>
        /// 获取最大生命值
        /// </summary>
        /// <returns>最大生命值</returns>
        public float GetMaxHealth()
        {
            return _config.MaxHealth;
        }
        
        /// <summary>
        /// 获取生命值百分比（0-1）
        /// </summary>
        /// <returns>生命值百分比</returns>
        public float GetHealthPercentage()
        {
            return _config.MaxHealth > 0f ? _currentHealth / _config.MaxHealth : 0f;
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 受到伤害
        /// </summary>
        /// <param name="amount">伤害值</param>
        public void TakeDamage(float amount)
        {
            if (amount < 0)
            {
                return;
            }
            
            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            
            // 发布生命值变化事件
            HealthChangedEvent healthEvent = new HealthChangedEvent(_currentHealth, _config.MaxHealth);
            EventBus.Publish(healthEvent);
        }
        
        /// <summary>
        /// 恢复生命值
        /// </summary>
        /// <param name="amount">恢复的生命值</param>
        public void Heal(float amount)
        {
            if (amount < 0)
            {
                return;
            }
            
            _currentHealth = Mathf.Min(_config.MaxHealth, _currentHealth + amount);
            
            // 发布生命值变化事件
            HealthChangedEvent healthEvent = new HealthChangedEvent(_currentHealth, _config.MaxHealth);
            EventBus.Publish(healthEvent);
        }
        
        /// <summary>
        /// 检查是否被击倒（KO）
        /// </summary>
        /// <returns>如果生命值 <= 0 返回 true</returns>
        public bool IsKO()
        {
            return _currentHealth <= 0f;
        }
        
        /// <summary>
        /// 重置生命值到最大值（用于重新开始或重置）
        /// </summary>
        public void ResetToMax()
        {
            _currentHealth = _config.MaxHealth;
            
            // 发布生命值变化事件
            HealthChangedEvent healthEvent = new HealthChangedEvent(_currentHealth, _config.MaxHealth);
            EventBus.Publish(healthEvent);
        }
        
        #endregion
    }
}

