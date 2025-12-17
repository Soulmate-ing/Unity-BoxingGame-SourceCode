using UnityEngine;
using Boxing.Character;
using Boxing.Events;
using Boxing.States;
using Boxing.Data;
using ERagdollBoneID = FIMSpace.FProceduralAnimation.ERagdollBoneID;

namespace Boxing.Combat
{
    /// <summary>
    /// 伤害处理系统
    /// 
    /// 职责：伤害处理。负责接收命中结果 (HitResult)，计算最终伤害，应用伤害到角色，并决策是否触发状态转移（如 StunState 或 KOState）。
    /// 
    /// DamageHandler 是连接物理碰撞与游戏逻辑的核心桥梁。
    /// 它的职责是高度内聚的：只负责伤害的应用和后果决策。
    /// 它被 RagdollCollisionReceiver 调用，在计算并应用伤害后，
    /// 必须检查目标是否应进入 StunState（基于硬直阈值）或 KOState（基于 CheckKO()），
    /// 并最终通过 EventBus 将结果广播给 UI 和其他系统。
    /// </summary>
    public class DamageHandler
    {
        #region Private Fields
        
        // =======================================================
        // A. 依赖的数据模型/变量 (内部引用)
        // =======================================================
        
        /// <summary>
        /// 用于广播命中和 KO 事件
        /// 注意：EventBus 是静态类，这里使用接口引用以便未来扩展
        /// </summary>
        private IEventBus _eventBus;
        
        /// <summary>
        /// 全局角色属性配置（包含基础防御力或伤害阈值）
        /// 可选，如果未设置则使用目标角色的 CharacterStats
        /// </summary>
        private CharacterStatsConfigSO _globalStats;
        
        /// <summary>
        /// 【全局配置 - 单例模式】全局伤害计算配置
        /// 所有 DamageHandler 实例共享此配置
        /// </summary>
        private static DamageCalculationConfigSO s_GlobalDamageConfig;
        
        /// <summary>
        /// 连击窗口管理器（单例）
        /// </summary>
        private static ComboWindowManager s_ComboWindowManager;
        
        /// <summary>
        /// 实例配置（可选，用于覆盖全局配置）
        /// 如果为 null，则使用全局配置 s_GlobalDamageConfig
        /// </summary>
        private DamageCalculationConfigSO _damageConfig;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="eventBus">事件总线（可选，如果为 null 则使用静态 EventBus）</param>
        /// <param name="globalStats">全局角色属性配置（可选）</param>
        /// <param name="damageConfig">伤害计算配置（可选，如果为 null 则使用全局配置）</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public DamageHandler(
            IEventBus eventBus = null, 
            CharacterStatsConfigSO globalStats = null,
            DamageCalculationConfigSO damageConfig = null,
            bool enableDebugLog = true)
        {
            // EventBus 是静态类，这里创建一个适配器或直接使用静态方法
            // 为了符合接口设计，如果 eventBus 为 null，我们使用静态 EventBus 的适配器
            _eventBus = eventBus ?? new StaticEventBusAdapter();
            _globalStats = globalStats;
            _damageConfig = damageConfig;  // 实例配置（可选）
            _enableDebugLog = enableDebugLog;
        }
        
        #endregion
        
        #region Static Configuration Methods
        
        /// <summary>
        /// 设置全局伤害计算配置（单例模式）
        /// 在游戏启动时调用一次，所有 DamageHandler 实例共享此配置
        /// </summary>
        /// <param name="config">伤害计算配置</param>
        public static void SetGlobalConfig(DamageCalculationConfigSO config)
        {
            s_GlobalDamageConfig = config;
            
            if (config != null)
            {
                Debug.Log($"[DamageHandler] ✅ 全局伤害计算配置已设置 - {config.name}");
                
                // 如果连击窗口管理器已存在，更新窗口期
                if (s_ComboWindowManager != null)
                {
                    s_ComboWindowManager.SetWindowDuration(config.ComboWindowDuration);
                }
            }
            else
            {
                Debug.LogWarning("[DamageHandler] ⚠️ 全局伤害计算配置已清除，将使用默认值");
            }
        }
        
        /// <summary>
        /// 获取全局伤害计算配置
        /// </summary>
        /// <returns>全局配置，如果未设置则返回 null</returns>
        public static DamageCalculationConfigSO GetGlobalConfig()
        {
            return s_GlobalDamageConfig;
        }
        
        /// <summary>
        /// 获取当前使用的配置（优先使用实例配置，否则使用全局配置）
        /// </summary>
        /// <returns>当前使用的配置，如果都未设置则返回 null（使用默认值）</returns>
        private DamageCalculationConfigSO GetDamageConfig()
        {
            return _damageConfig ?? s_GlobalDamageConfig;
        }
        
        /// <summary>
        /// 初始化连击窗口管理器
        /// </summary>
        /// <param name="windowDuration">连击窗口期持续时间（秒），如果为-1则从配置中读取</param>
        public static void InitializeComboWindowManager(float windowDuration = -1f)
        {
            if (s_ComboWindowManager == null)
            {
                // 如果未指定窗口期，尝试从配置中读取
                if (windowDuration < 0f)
                {
                    var config = GetGlobalConfig();
                    windowDuration = config != null ? config.ComboWindowDuration : 0.2f;
                }
                
                s_ComboWindowManager = new ComboWindowManager(windowDuration);
                
                Debug.Log($"[DamageHandler] ✅ 连击窗口管理器已初始化，窗口期: {windowDuration}秒");
            }
            else if (windowDuration >= 0f)
            {
                // 更新窗口期
                s_ComboWindowManager.SetWindowDuration(windowDuration);
            }
        }
        
        /// <summary>
        /// 获取连击窗口管理器
        /// </summary>
        public static ComboWindowManager GetComboWindowManager()
        {
            if (s_ComboWindowManager == null)
            {
                InitializeComboWindowManager();  // 使用默认值或配置值初始化
            }
            return s_ComboWindowManager;
        }
        
        #endregion
        
        #region Private Classes
        
        /// <summary>
        /// 静态 EventBus 适配器（将静态 EventBus 适配为 IEventBus 接口）
        /// </summary>
        private class StaticEventBusAdapter : IEventBus
        {
            public void Subscribe<T>(System.Action<T> handler)
            {
                EventBus.Subscribe(handler);
            }
            
            public void Unsubscribe<T>(System.Action<T> handler)
            {
                EventBus.Unsubscribe(handler);
            }
            
            public void Publish<T>(T eventData)
            {
                EventBus.Publish(eventData);
            }
        }
        
        #endregion
        
        #region Public Methods
        
        // =======================================================
        // B. 核心方法 (对外契约)
        // =======================================================
        
        /// <summary>
        /// 应用伤害到目标角色（直接伤害值版本）
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="damageAmount">伤害值</param>
        /// <param name="hitResult">命中结果（可选，用于获取额外信息）</param>
        public void ApplyDamage(CharacterBase target, float damageAmount, HitResult hitResult = null)
        {
            if (target == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DamageHandler] ⚠️ 目标角色为空，无法应用伤害");
                }
                return;
            }
            
            if (damageAmount <= 0f)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[DamageHandler] ⚠️ 伤害值无效: {damageAmount}");
                }
                return;
            }
            
            // 计算最终伤害（考虑防御等）
            float finalDamage = CalculateFinalDamage(hitResult, damageAmount);
            
            // 应用伤害到角色，并触发状态检查
            ApplyDamageToCharacter(target, finalDamage, hitResult);
            
            // 检查并触发状态转移
            CheckAndTriggerStateTransitions(target, finalDamage, hitResult);
        }
        
        /// <summary>
        /// 应用命中结果（更常用的入口，封装了伤害计算）
        /// 接收来自 HitDetector/Evaluator 的命中结果并处理
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="hitResult">命中结果</param>
        public void ApplyHit(CharacterBase target, HitResult hitResult)
        {
            if (target == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DamageHandler] ⚠️ 目标角色为空，无法应用命中");
                }
                return;
            }
            
            if (hitResult == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DamageHandler] ⚠️ 命中结果为空，无法应用伤害");
                }
                return;
            }
            
            if (hitResult.BaseDamage <= 0f)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[DamageHandler] ⚠️ 基础伤害值无效: {hitResult.BaseDamage}");
                }
                return;
            }
            
            // 计算最终伤害（例如考虑防御或动态冲量）
            float finalDamage = CalculateFinalDamage(hitResult);
            
            // 应用伤害到角色，并触发状态检查
            ApplyDamageToCharacter(target, finalDamage, hitResult);
            
            // 检查并触发状态转移
            CheckAndTriggerStateTransitions(target, finalDamage, hitResult);
        }
        
        #endregion
        
        #region Private Methods
        
        /// <summary>
        /// 计算最终伤害（考虑攻击力和防御力）
        /// 【移入的计算逻辑：原 CharacterStats.CalculateFinalDamage】
        /// </summary>
        /// <param name="baseDamage">基础伤害</param>
        /// <param name="attackerStats">攻击者的属性（用于计算攻击力加成）</param>
        /// <param name="defenderStats">防御者的属性（用于计算防御力减伤）</param>
        /// <returns>最终伤害值</returns>
        private float CalculateFinalDamage(float baseDamage, CharacterStats attackerStats, CharacterStats defenderStats)
        {
            if (baseDamage <= 0f)
            {
                return 0f;
            }
            
            // 【修复】使用配置值替代硬编码
            var config = GetDamageConfig();
            float attackDivisor = config != null ? config.AttackModifierDivisor : 100f;  // 【已使用】AttackModifierDivisor
            float defenseDivisor = config != null ? config.DefenseModifierDivisor : 100f;  // 【已使用】DefenseModifierDivisor
            float minDamage = config != null ? config.MinDamage : 1f;  // 【已使用】MinDamage
            
            // 计算攻击力加成
            float attackMultiplier = 1.0f;
            if (attackerStats != null)
            {
                attackMultiplier = 1.0f + (attackerStats.BaseAttack / attackDivisor);
            }
            
            // 计算防御力减伤
            float defenseReduction = 0f;
            if (defenderStats != null)
            {
                defenseReduction = defenderStats.BaseDefense / (defenderStats.BaseDefense + defenseDivisor);
            }
            
            // 最终伤害 = 基础伤害 * 攻击力加成 * (1 - 防御力减伤)
            float finalDamage = baseDamage * attackMultiplier * (1.0f - defenseReduction);
            
            return Mathf.Max(minDamage, finalDamage);  // 【修复】使用配置的最小伤害值
        }
        
        /// <summary>
        /// 计算最终伤害（从 HitResult 计算）
        /// </summary>
        /// <param name="hitResult">命中结果</param>
        /// <param name="overrideBaseDamage">覆盖的基础伤害值（如果 HitResult 为空时使用）</param>
        /// <returns>最终伤害值</returns>
        private float CalculateFinalDamage(HitResult hitResult, float overrideBaseDamage = 0f)
        {
            float baseDamage = hitResult != null ? hitResult.BaseDamage : overrideBaseDamage;
            
            if (baseDamage <= 0f)
            {
                return 0f;
            }
            
            // 如果 HitResult 为空，返回基础伤害
            if (hitResult == null || hitResult.Target == null)
            {
                return baseDamage;
            }
            
            CharacterBase target = hitResult.Target;
            CharacterBase attacker = hitResult.Attacker;
            
            // 获取目标角色的属性
            CharacterStats targetStats = target.Stats;
            if (targetStats == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DamageHandler] ⚠️ 目标角色属性为空，使用基础伤害");
                }
                return baseDamage;
            }
            
            // 获取攻击者的属性（用于计算攻击力加成）
            CharacterStats attackerStats = null;
            if (attacker != null)
            {
                attackerStats = attacker.Stats;
            }
            
            // 【逻辑执行】计算最终伤害（考虑攻击力和防御力）
            float finalDamage = CalculateFinalDamage(baseDamage, attackerStats, targetStats);
            
            // 【逻辑执行】检查暴击
            bool isCritical = RollCritical(attackerStats);
            if (isCritical)
            {
                finalDamage = CalculateCriticalDamage(finalDamage, attackerStats);
                
                if (_enableDebugLog)
                {
                    Debug.Log($"[DamageHandler] 💥 触发暴击！伤害: {baseDamage:F1} → {finalDamage:F1}");
                }
            }
            
            // 如果 HitResult 标记为要害命中，应用额外倍率
            if (hitResult.IsCriticalHit && !isCritical)
            {
                // 【修复】使用配置的要害命中倍率
                var config = GetDamageConfig();
                float criticalMultiplier = config != null ? config.CriticalHitMultiplier : 1.5f;  // 【已使用】CriticalHitMultiplier
                finalDamage *= criticalMultiplier;
                
                if (_enableDebugLog)
                {
                    Debug.Log($"[DamageHandler] 🎯 要害命中！伤害: {finalDamage:F1} (倍率: {criticalMultiplier:F2})");
                }
            }
            
            // 【新增】应用部位倍率
            if (hitResult != null && hitResult.HitBodyPart != ERagdollBoneID.Unknown)
            {
                var config = GetDamageConfig();
                if (config != null)
                {
                    float bodyPartMultiplier = config.GetBodyPartMultiplier(hitResult.HitBodyPart);
                    finalDamage *= bodyPartMultiplier;
                    
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[DamageHandler] 🎯 部位倍率: {hitResult.HitBodyPart} × {bodyPartMultiplier:F2} = {finalDamage:F1}");
                    }
                }
            }
            
            // 【新增】应用连击窗口期逻辑（补齐差价）
            if (hitResult != null && hitResult.Attacker != null && hitResult.Target != null)
            {
                ComboWindowManager comboManager = GetComboWindowManager();
                float calculatedDamage = finalDamage;  // 保存计算出的伤害值
                float actualDamage = comboManager.ProcessDamage(
                    hitResult.Attacker, 
                    hitResult.Target, 
                    calculatedDamage
                );
                
                if (actualDamage != calculatedDamage)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[DamageHandler] 🔄 连击窗口: 计算伤害 {calculatedDamage:F1} → 实际伤害 {actualDamage:F1} (差价: {calculatedDamage - actualDamage:F1})");
                    }
                    finalDamage = actualDamage;
                }
            }
            
            // 【新增】检查目标是否处于防御状态，应用防御伤害减免
            if (target != null && target.StateMachine != null)
            {
                IState currentState = target.StateMachine.GetCurrentState();
                if (currentState is BlockState blockState)
                {
                    // 应用防御伤害减免
                    float reduction = blockState.DamageReduction;
                    float damageBeforeBlock = finalDamage;
                    finalDamage *= (1.0f - reduction);
                    
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[DamageHandler] 🛡️ 目标处于防御状态，伤害减免 {reduction * 100:F0}%: {damageBeforeBlock:F1} → {finalDamage:F1}");
                    }
                }
            }
            
            return finalDamage;
        }
        
        /// <summary>
        /// 应用伤害到角色
        /// 【修复】使用 HealthSystem 替代 CharacterStats
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="damage">伤害值</param>
        /// <param name="hitResult">命中结果</param>
        private void ApplyDamageToCharacter(CharacterBase target, float damage, HitResult hitResult)
        {
            if (target == null || damage <= 0f)
            {
                return;
            }
            
            // 【修复】使用 HealthSystem 替代 CharacterStats
            HealthSystem healthSystem = target.HealthSystem;
            if (healthSystem == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DamageHandler] ⚠️ 目标角色生命值系统为空，无法应用伤害");
                }
                return;
            }
            
            // 【修复】使用 HealthSystem.TakeDamage()
            healthSystem.TakeDamage(damage);
            
            string attackerName = hitResult?.Attacker != null ? hitResult.Attacker.Name : "Unknown";
            string targetName = target.Name;
            
            if (_enableDebugLog)
            {
                Debug.Log($"[DamageHandler] 💥 {attackerName} 对 {targetName} 造成 {damage:F1} 点伤害，当前生命值: {healthSystem.GetCurrentHealth()}/{healthSystem.GetMaxHealth()}");
            }
            
            // 创建并发布 HitEvent（通过 EventBus 广播）
            CreateAndPublishHitEvent(target, damage, hitResult);
        }
        
        /// <summary>
        /// 创建并发布命中事件
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="damage">伤害值</param>
        /// <param name="hitResult">命中结果</param>
        private void CreateAndPublishHitEvent(CharacterBase target, float damage, HitResult hitResult)
        {
            if (target == null)
            {
                return;
            }
            
            CharacterBase attacker = hitResult?.Attacker;
            string attackId = hitResult?.AttackId ?? string.Empty;
            
            // 创建 HitEvent
            HitEvent hitEvent = new HitEvent(attacker, target, damage, attackId);
            hitEvent.BaseDamage = hitResult?.BaseDamage ?? damage;
            hitEvent.HitPosition = hitResult?.HitPosition ?? Vector3.zero;
            hitEvent.HitResult = hitResult; // 传递完整的命中结果，供物理反馈系统使用
            
            // 检查是否暴击（从伤害计算中判断）
            // 这里简化处理，如果最终伤害明显大于基础伤害，认为是暴击
            if (hitResult != null && hitResult.Attacker != null)
            {
                CharacterStats attackerStats = hitResult.Attacker.Stats;
                if (attackerStats != null && damage > hitResult.BaseDamage * 1.2f)
                {
                    hitEvent.IsCritical = true;
                }
            }
            
            // 通过 EventBus 发布事件
            _eventBus?.Publish(hitEvent);
            
            if (_enableDebugLog)
            {
                Debug.Log($"[DamageHandler] 📢 已发布 HitEvent: {hitEvent}");
            }
        }
        
        /// <summary>
        /// 检查并触发状态转移（硬直、击倒等）
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="damage">伤害值</param>
        /// <param name="hitResult">命中结果</param>
        private void CheckAndTriggerStateTransitions(CharacterBase target, float damage, HitResult hitResult)
        {
            if (target == null || target.StateMachine == null)
            {
                return;
            }
            
            // 检查是否 KO
            if (CheckKO(target))
            {
                TriggerKOState(target, hitResult);
                return; // KO 状态优先级最高，直接返回
            }
            
            // 检查是否触发硬直
            if (ShouldTriggerStun(target, damage, hitResult))
            {
                TriggerStunState(target, damage, hitResult);
            }
        }
        
        /// <summary>
        /// 检查目标生命值是否触发 KO
        /// 【修复】使用 HealthSystem 替代 CharacterStats
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <returns>如果触发 KO 返回 true</returns>
        private bool CheckKO(CharacterBase target)
        {
            if (target == null)
            {
                return false;
            }
            
            // 【修复】使用 HealthSystem 替代 CharacterStats
            HealthSystem healthSystem = target.HealthSystem;
            if (healthSystem == null)
            {
                return false;
            }
            
            return healthSystem.IsKO();
        }
        
        /// <summary>
        /// 触发 KO 状态
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="hitResult">最后一击的命中结果</param>
        private void TriggerKOState(CharacterBase target, HitResult hitResult)
        {
            if (target == null || target.StateMachine == null)
            {
                return;
            }

            // 创建并切换到 KOState（终端状态），传递最后一击信息
            KOState koState = new KOState(hitResult);
            target.StateMachine.ChangeState(koState);

            if (_enableDebugLog)
            {
                Debug.Log($"[DamageHandler] 🎯 触发 KO 状态 - {target.Name} 被击倒！");
            }
        }
        
        /// <summary>
        /// 检查是否应该触发硬直状态
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="damage">伤害值</param>
        /// <param name="hitResult">命中结果</param>
        /// <returns>如果应该触发硬直返回 true</returns>
        private bool ShouldTriggerStun(CharacterBase target, float damage, HitResult hitResult)
        {
            if (target == null || damage <= 0f)
            {
                return false;
            }
            
            // 【修复】使用配置的硬直阈值
            var config = GetDamageConfig();
            float stunThreshold = config != null ? config.StunThreshold : 20f;  // 【已使用】StunThreshold
            
            // 如果伤害超过硬直阈值，触发硬直
            if (damage >= stunThreshold)
            {
                return true;
            }
            
            // 考虑目标的硬直抗性
            CharacterStats stats = target.Stats;
            if (stats != null && stats.StunResistance >= 1.0f)
            {
                // 完全免疫硬直
                return false;
            }
            
            // 可以根据其他条件判断（如连续受击、特定攻击类型等）
            // 当前简化实现：仅基于伤害阈值
            
            return false;
        }
        
        /// <summary>
        /// 触发硬直状态
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="damage">伤害值</param>
        /// <param name="hitResult">命中结果</param>
        private void TriggerStunState(CharacterBase target, float damage, HitResult hitResult)
        {
            if (target == null || target.StateMachine == null)
            {
                return;
            }

            // 计算硬直持续时间
            float stunDuration = CalculateStunDuration(target, damage, hitResult);

            // 设置 HitResult 的硬直持续时间
            hitResult.StunDuration = stunDuration;

            // 创建并切换到 StunState
            StunState stunState = new StunState(hitResult);
            target.StateMachine.ChangeState(stunState);

            if (_enableDebugLog)
            {
                Debug.Log($"[DamageHandler] ⚡ 触发硬直状态 - {target.Name}, 持续时间: {stunDuration:F2}秒");
            }
        }
        
        // =======================================================
        // C. 移入的计算逻辑 (原 CharacterStats.cs)
        // =======================================================
        
        /// <summary>
        /// 检查是否触发暴击
        /// 【移入的计算逻辑：原 CharacterStats.RollCritical】
        /// </summary>
        /// <param name="attackerStats">攻击者的属性</param>
        /// <returns>如果触发暴击返回 true</returns>
        private bool RollCritical(CharacterStats attackerStats)
        {
            if (attackerStats == null)
            {
                return false;
            }
            
            return Random.Range(0f, 1f) <= attackerStats.CriticalChance;
        }
        
        /// <summary>
        /// 计算暴击伤害
        /// 【移入的计算逻辑：原 CharacterStats.CalculateCriticalDamage】
        /// </summary>
        /// <param name="baseDamage">基础伤害</param>
        /// <param name="attackerStats">攻击者的属性</param>
        /// <returns>暴击后的伤害值</returns>
        private float CalculateCriticalDamage(float baseDamage, CharacterStats attackerStats)
        {
            if (attackerStats == null)
            {
                return baseDamage;
            }
            
            return baseDamage * attackerStats.CriticalMultiplier;
        }
        
        /// <summary>
        /// 计算硬直持续时间（考虑硬直抗性）
        /// 【移入的计算逻辑：原 CharacterStats.CalculateStunDuration】
        /// </summary>
        /// <param name="baseStunDuration">基础硬直持续时间</param>
        /// <param name="stunResistance">硬直抗性</param>
        /// <returns>实际硬直持续时间</returns>
        private float CalculateStunDuration(float baseStunDuration, float stunResistance)
        {
            return baseStunDuration * (1.0f - stunResistance);
        }
        
        /// <summary>
        /// 计算硬直持续时间（从目标角色计算）
        /// </summary>
        /// <param name="target">目标角色</param>
        /// <param name="damage">伤害值</param>
        /// <param name="hitResult">命中结果</param>
        /// <returns>硬直持续时间（秒）</returns>
        private float CalculateStunDuration(CharacterBase target, float damage, HitResult hitResult)
        {
            if (target == null)
            {
                return 0f;
            }
            
            CharacterStats stats = target.Stats;
            if (stats == null)
            {
                // 【修复】使用配置的基础硬直持续时间
                var config = GetDamageConfig();
                return config != null ? config.BaseStunDuration : 1f;  // 【已使用】BaseStunDuration
            }
            
            // 【修复】使用配置值计算基础硬直时间
            var damageConfig = GetDamageConfig();
            float baseStunDuration = damageConfig != null ? damageConfig.BaseStunDuration : 1f;  // 【已使用】BaseStunDuration
            float stunThreshold = damageConfig != null ? damageConfig.StunThreshold : 20f;  // 【已使用】StunThreshold
            
            // 基础硬直时间根据伤害值调整
            float baseDuration = baseStunDuration * (damage / stunThreshold);
            
            // 【逻辑执行】考虑硬直抗性
            float finalDuration = CalculateStunDuration(baseDuration, stats.StunResistance);
            
            return Mathf.Max(0.1f, finalDuration); // 至少 0.1 秒
        }
        
        #endregion
    }
}

