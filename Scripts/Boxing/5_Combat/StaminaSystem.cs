namespace Boxing.Combat
{
    /// <summary>
    /// 体力管理系统
    /// 
    /// StaminaSystem 是您战斗系统中的"资源经济"模块。
    /// 它的职责是高度内聚的：只负责管理体力这一个数值的增减和校验。
    /// 
    /// 它被 ICommand.CanExecute() 查询（调用 CanConsume），
    /// 被 ICommand.Execute() 修改（调用 Consume），
    /// 并被 IdleState（或 Character.Update）驱动（调用 Recover），
    /// 确保了战斗的资源限制和节奏。
    /// </summary>
    public class StaminaSystem
    {
        // =======================================================
        // A. 依赖的数据模型/变量 (内部引用)
        // =======================================================
        
        /// <summary>
        /// 角色的当前体力值
        /// </summary>
        private float _currentStamina;
        
        /// <summary>
        /// 引用角色的属性配置（如最大体力和恢复速率）
        /// </summary>
        private CharacterStats _config;
        
        // =======================================================
        // B. 构造函数
        // =======================================================
        
        /// <summary>
        /// 初始化体力系统
        /// </summary>
        /// <param name="config">角色属性配置</param>
        public StaminaSystem(CharacterStats config)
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
            
            // 初始化时体力为满
            _currentStamina = _config.MaxStamina;
        }
        
        // =======================================================
        // C. 核心属性 (对外提供状态)
        // =======================================================
        
        /// <summary>
        /// 返回当前体力值
        /// </summary>
        /// <returns>当前体力值</returns>
        public float GetCurrentStamina()
        {
            return _currentStamina;
        }
        
        /// <summary>
        /// 获取最大体力值
        /// </summary>
        /// <returns>最大体力值</returns>
        public float GetMaxStamina()
        {
            return _config.MaxStamina;
        }
        
        /// <summary>
        /// 获取体力值百分比（0-1）
        /// </summary>
        /// <returns>体力值百分比</returns>
        public float GetStaminaPercentage()
        {
            return _config.MaxStamina > 0f ? _currentStamina / _config.MaxStamina : 0f;
        }
        
        // =======================================================
        // D. 核心方法 (对外契约)
        // =======================================================
        
        /// <summary>
        /// 检查当前体力是否足够消耗
        /// </summary>
        /// <param name="amount">需要消耗的体力值</param>
        /// <returns>是否有足够的体力</returns>
        public bool CanConsume(float amount)
        {
            if (amount < 0)
            {
                return false;
            }
            
            return _currentStamina >= amount;
        }
        
        /// <summary>
        /// 消耗指定数量的体力
        /// </summary>
        /// <param name="amount">要消耗的体力值</param>
        /// <returns>是否成功消耗（如果体力不足则返回 false）</returns>
        public bool Consume(float amount)
        {
            if (amount < 0)
            {
                return false;
            }
            
            if (!CanConsume(amount))
            {
                return false;
            }
            
            _currentStamina -= amount;
            
            // 确保体力不会低于 0
            if (_currentStamina < 0)
            {
                _currentStamina = 0;
            }
            
            return true;
        }
        
        /// <summary>
        /// 在 Update 中调用，随时间恢复体力
        /// </summary>
        /// <param name="deltaTime">时间增量（秒）</param>
        public void Recover(float deltaTime)
        {
            if (deltaTime <= 0)
            {
                return;
            }
            
            // 计算恢复的体力值
            float recoveryAmount = _config.StaminaRecoveryRate * deltaTime;
            
            // 恢复体力
            _currentStamina += recoveryAmount;
            
            // 确保体力不超过最大值
            if (_currentStamina > _config.MaxStamina)
            {
                _currentStamina = _config.MaxStamina;
            }
        }
    }
}

