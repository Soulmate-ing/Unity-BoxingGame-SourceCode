using UnityEngine;

namespace Boxing.Combat
{
    /// <summary>
    /// 角色属性（运行时数据）
    /// 
    /// 职责：存储角色的运行时属性数据，包括基础属性和运行时状态。
    /// 
    /// CharacterStats 是角色的"运行时属性表"，它：
    /// - 存储从 CharacterStatsConfigSO 复制的基础属性（只读）
    /// - 存储运行时状态（CurrentHealth, CurrentStamina）
    /// - 提供修改自身数据的方法（TakeDamage, ConsumeStamina 等）
    /// 
    /// 注意：所有计算逻辑（伤害计算、暴击判定等）已移至 DamageHandler
    /// </summary>
    [System.Serializable]
    public class CharacterStats
    {
        #region 运行时数据（Runtime Data）
        
        /// <summary>
        /// 当前生命值（只读数据，生命值管理已移至 HealthSystem）
        /// 【注意】此属性仅用于数据展示，不应直接修改
        /// 生命值修改应通过 CharacterBase.HealthSystem 进行
        /// </summary>
        public float CurrentHealth { get; private set; }
        
        /// <summary>
        /// 当前体力值（只读数据，体力管理已移至 StaminaSystem）
        /// 【注意】此属性仅用于数据展示，不应直接修改
        /// 体力修改应通过 CharacterBase.StaminaSystem 进行
        /// </summary>
        public float CurrentStamina { get; private set; }
        
        #endregion
        
        #region 基础数据（Base Data，从 ConfigSO 复制）
        
        /// <summary>
        /// 最大生命值
        /// </summary>
        public float MaxHealth { get; private set; }
        
        /// <summary>
        /// 最大体力值
        /// </summary>
        public float MaxStamina { get; private set; }
        
        /// <summary>
        /// 体力恢复速率（每秒恢复的体力值）
        /// </summary>
        public float StaminaRecoveryRate { get; private set; }
        
        /// <summary>
        /// 基础攻击力
        /// </summary>
        public float BaseAttack { get; private set; }
        
        /// <summary>
        /// 基础防御力
        /// </summary>
        public float BaseDefense { get; private set; }
        
        /// <summary>
        /// 攻击速度倍率
        /// </summary>
        public float AttackSpeed { get; private set; }
        
        /// <summary>
        /// 【已废弃】移动速度（保留用于向后兼容）
        /// 请使用 MoveSpeed 替代
        /// </summary>
        [System.Obsolete("请使用 MoveSpeed 替代")]
        public float MovementSpeed { get; private set; }
        
        /// <summary>
        /// 基础移动速度（米/秒）
        /// </summary>
        public float MoveSpeed { get; private set; }
        
        /// <summary>
        /// 移动时的旋转速度（度/秒）
        /// </summary>
        public float RotationSpeed { get; private set; }
        
        /// <summary>
        /// 移动体力消耗（每米）
        /// </summary>
        public float MoveStaminaCost { get; private set; }
        
        /// <summary>
        /// 硬直抗性
        /// </summary>
        public float StunResistance { get; private set; }
        
        /// <summary>
        /// 击倒抗性
        /// </summary>
        public float KnockdownResistance { get; private set; }
        
        /// <summary>
        /// 暴击率
        /// </summary>
        public float CriticalChance { get; private set; }
        
        /// <summary>
        /// 暴击倍率
        /// </summary>
        public float CriticalMultiplier { get; private set; }
        
        #endregion
        
        #region 构造函数
        
        /// <summary>
        /// 从模板初始化运行时实例
        /// </summary>
        /// <param name="config">角色属性配置模板（CharacterStatsConfigSO）</param>
        public CharacterStats(CharacterStatsConfigSO config)
        {
            if (config == null)
            {
                Debug.LogWarning("[CharacterStats] CharacterStatsConfigSO 为空，使用默认值");
                InitializeDefaults();
                return;
            }
            
            // 初始化所有基础属性（从 ConfigSO 复制）
            MaxHealth = config.MaxHealth;
            MaxStamina = config.MaxStamina;
            StaminaRecoveryRate = config.StaminaRecoveryRate;
            BaseAttack = config.BaseAttack;
            BaseDefense = config.BaseDefense;
            AttackSpeed = config.AttackSpeed;
            MovementSpeed = config.MoveSpeed; // 保留用于向后兼容，使用 MoveSpeed 的值
            MoveSpeed = config.MoveSpeed;
            RotationSpeed = config.RotationSpeed;
            MoveStaminaCost = config.MoveStaminaCost;
            StunResistance = config.StunResistance;
            KnockdownResistance = config.KnockdownResistance;
            CriticalChance = config.CriticalChance;
            CriticalMultiplier = config.CriticalMultiplier;
            
            // 初始化运行时属性
            CurrentHealth = MaxHealth;
            CurrentStamina = MaxStamina;
        }
        
        /// <summary>
        /// 默认构造函数（使用默认值）
        /// </summary>
        public CharacterStats()
        {
            InitializeDefaults();
        }
        
        /// <summary>
        /// 复制构造函数
        /// </summary>
        /// <param name="other">要复制的 CharacterStats 实例</param>
        public CharacterStats(CharacterStats other)
        {
            if (other == null)
            {
                InitializeDefaults();
                return;
            }
            
            // 复制基础属性
            MaxHealth = other.MaxHealth;
            MaxStamina = other.MaxStamina;
            StaminaRecoveryRate = other.StaminaRecoveryRate;
            BaseAttack = other.BaseAttack;
            BaseDefense = other.BaseDefense;
            AttackSpeed = other.AttackSpeed;
            MovementSpeed = other.MovementSpeed; // 保留用于向后兼容
            MoveSpeed = other.MoveSpeed;
            RotationSpeed = other.RotationSpeed;
            MoveStaminaCost = other.MoveStaminaCost;
            StunResistance = other.StunResistance;
            KnockdownResistance = other.KnockdownResistance;
            CriticalChance = other.CriticalChance;
            CriticalMultiplier = other.CriticalMultiplier;
            
            // 复制运行时属性
            CurrentHealth = other.CurrentHealth;
            CurrentStamina = other.CurrentStamina;
        }
        
        /// <summary>
        /// 初始化默认值
        /// </summary>
        private void InitializeDefaults()
        {
            MaxHealth = 100.0f;
            MaxStamina = 100.0f;
            StaminaRecoveryRate = 10.0f;
            BaseAttack = 10.0f;
            BaseDefense = 5.0f;
            AttackSpeed = 1.0f;
            MovementSpeed = 1.0f; // 保留用于向后兼容
            MoveSpeed = 2.5f;
            RotationSpeed = 360f;
            MoveStaminaCost = 5.0f;
            StunResistance = 0.0f;
            KnockdownResistance = 0.0f;
            CriticalChance = 0.1f;
            CriticalMultiplier = 2.0f;
            
            CurrentHealth = MaxHealth;
            CurrentStamina = MaxStamina;
        }
        
        #endregion
        
        #region 数据修改方法（修改自身数据）
        
        /// <summary>
        /// 【已废弃】受到伤害
        /// 
        /// 【架构变更】生命值管理已移至 HealthSystem
        /// 请使用 CharacterBase.HealthSystem.TakeDamage() 替代
        /// </summary>
        /// <param name="amount">伤害值</param>
        [System.Obsolete("请使用 CharacterBase.HealthSystem.TakeDamage() 替代")]
        public void TakeDamage(float amount)
        {
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            Debug.LogWarning("[CharacterStats] ⚠️ TakeDamage() 已废弃，请使用 HealthSystem.TakeDamage()");
        }
        
        /// <summary>
        /// 【已废弃】消耗体力
        /// 
        /// 【架构变更】体力管理已移至 StaminaSystem
        /// 请使用 CharacterBase.StaminaSystem.Consume() 替代
        /// </summary>
        /// <param name="amount">消耗的体力值</param>
        [System.Obsolete("请使用 CharacterBase.StaminaSystem.Consume() 替代")]
        public void ConsumeStamina(float amount)
        {
            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
            Debug.LogWarning("[CharacterStats] ⚠️ ConsumeStamina() 已废弃，请使用 StaminaSystem.Consume()");
        }
        
        /// <summary>
        /// 【已废弃】恢复体力
        /// 
        /// 【架构变更】体力管理已移至 StaminaSystem
        /// 请使用 CharacterBase.StaminaSystem.Recover() 替代
        /// </summary>
        /// <param name="amount">恢复的体力值</param>
        [System.Obsolete("请使用 CharacterBase.StaminaSystem.Recover() 替代")]
        public void RecoverStamina(float amount)
        {
            CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + amount);
            Debug.LogWarning("[CharacterStats] ⚠️ RecoverStamina() 已废弃，请使用 StaminaSystem.Recover()");
        }
        
        /// <summary>
        /// 【已废弃】恢复生命值
        /// 
        /// 【架构变更】生命值管理已移至 HealthSystem
        /// 请使用 CharacterBase.HealthSystem.Heal() 替代
        /// </summary>
        /// <param name="amount">恢复的生命值</param>
        [System.Obsolete("请使用 CharacterBase.HealthSystem.Heal() 替代")]
        public void Heal(float amount)
        {
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            Debug.LogWarning("[CharacterStats] ⚠️ Heal() 已废弃，请使用 HealthSystem.Heal()");
        }
        
        /// <summary>
        /// 【已废弃】检查是否被击倒（KO）
        /// 
        /// 【架构变更】生命值管理已移至 HealthSystem
        /// 请使用 CharacterBase.HealthSystem.IsKO() 替代
        /// </summary>
        /// <returns>如果生命值 <= 0 返回 true</returns>
        [System.Obsolete("请使用 CharacterBase.HealthSystem.IsKO() 替代")]
        public bool IsKO()
        {
            Debug.LogWarning("[CharacterStats] ⚠️ IsKO() 已废弃，请使用 HealthSystem.IsKO()");
            return CurrentHealth <= 0f;
        }
        
        /// <summary>
        /// 【已废弃】获取生命值百分比（0-1）
        /// 
        /// 【架构变更】生命值管理已移至 HealthSystem
        /// 请使用 CharacterBase.HealthSystem.GetHealthPercentage() 替代
        /// </summary>
        /// <returns>生命值百分比</returns>
        [System.Obsolete("请使用 CharacterBase.HealthSystem.GetHealthPercentage() 替代")]
        public float GetHealthPercentage()
        {
            Debug.LogWarning("[CharacterStats] ⚠️ GetHealthPercentage() 已废弃，请使用 HealthSystem.GetHealthPercentage()");
            return MaxHealth > 0f ? CurrentHealth / MaxHealth : 0f;
        }
        
        /// <summary>
        /// 【已废弃】获取体力值百分比（0-1）
        /// 
        /// 【架构变更】体力管理已移至 StaminaSystem
        /// 请使用 CharacterBase.StaminaSystem 的相关方法替代
        /// </summary>
        /// <returns>体力值百分比</returns>
        [System.Obsolete("请使用 CharacterBase.StaminaSystem 的相关方法替代")]
        public float GetStaminaPercentage()
        {
            Debug.LogWarning("[CharacterStats] ⚠️ GetStaminaPercentage() 已废弃");
            return MaxStamina > 0f ? CurrentStamina / MaxStamina : 0f;
        }
        
        #endregion
    }
}
