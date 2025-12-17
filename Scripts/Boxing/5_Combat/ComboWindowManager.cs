using System.Collections.Generic;
using UnityEngine;
using Boxing.Character;

namespace Boxing.Combat
{
    /// <summary>
    /// 连击窗口管理器
    /// 
    /// 职责：管理每个攻击者-目标对的连击窗口期，实现"补齐差价"逻辑
    /// 
    /// 核心逻辑：
    /// - 在一个极短的"连击窗口期"（默认0.2秒）内，针对同一个敌人：
    ///   1. 第一次碰撞：计算出伤害，造成全部伤害，记录已造成伤害
    ///   2. 后续碰撞：如果计算伤害 > 已造成伤害，补齐差价；如果计算伤害 <= 已造成伤害，忽略不计
    /// </summary>
    public class ComboWindowManager
    {
        #region Private Classes
        
        /// <summary>
        /// 连击窗口数据
        /// </summary>
        private class ComboWindow
        {
            public CharacterBase Attacker { get; set; }
            public CharacterBase Target { get; set; }
            public float WindowStartTime { get; set; }
            public float TotalDamageDealt { get; set; }  // 已造成的总伤害
            public float LastCalculatedDamage { get; set; }  // 最后一次计算的伤害值（应用部位倍率后）
            
            public ComboWindow(CharacterBase attacker, CharacterBase target, float startTime)
            {
                Attacker = attacker;
                Target = target;
                WindowStartTime = startTime;
                TotalDamageDealt = 0f;
                LastCalculatedDamage = 0f;
            }
        }
        
        #endregion
        
        #region Private Fields
        
        /// <summary>
        /// 连击窗口期持续时间（秒）
        /// </summary>
        private float m_WindowDuration = 0.2f;
        
        /// <summary>
        /// 连击窗口字典：Key = "AttackerID_TargetID", Value = ComboWindow
        /// </summary>
        private Dictionary<string, ComboWindow> m_ComboWindows = new Dictionary<string, ComboWindow>();
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="windowDuration">连击窗口期持续时间（秒）</param>
        public ComboWindowManager(float windowDuration = 0.2f)
        {
            m_WindowDuration = windowDuration;
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 处理伤害（实现"补齐差价"逻辑）
        /// </summary>
        /// <param name="attacker">攻击者</param>
        /// <param name="target">目标</param>
        /// <param name="calculatedDamage">计算出的伤害值（已应用部位倍率等）</param>
        /// <returns>实际应该造成的伤害（补齐差价后的值）</returns>
        public float ProcessDamage(CharacterBase attacker, CharacterBase target, float calculatedDamage)
        {
            if (attacker == null || target == null || calculatedDamage <= 0f)
            {
                return 0f;
            }
            
            string key = GetComboKey(attacker, target);
            float currentTime = Time.time;
            
            // 检查是否存在有效的连击窗口
            if (m_ComboWindows.TryGetValue(key, out ComboWindow window))
            {
                // 检查窗口是否过期
                if (currentTime - window.WindowStartTime > m_WindowDuration)
                {
                    // 窗口过期，创建新窗口
                    window = CreateNewWindow(attacker, target, currentTime, calculatedDamage);
                    m_ComboWindows[key] = window;
                    return calculatedDamage;  // 新窗口，直接返回计算的伤害
                }
                
                // 窗口有效，执行"补齐差价"逻辑
                if (calculatedDamage > window.LastCalculatedDamage)
                {
                    // 这是一次更有效的攻击，补齐差价
                    float damageDifference = calculatedDamage - window.LastCalculatedDamage;
                    window.TotalDamageDealt += damageDifference;
                    window.LastCalculatedDamage = calculatedDamage;
                    
                    return damageDifference;  // 只造成差价部分
                }
                else
                {
                    // 这是一次无效的余波，忽略不计
                    return 0f;
                }
            }
            else
            {
                // 不存在窗口，创建新窗口
                window = CreateNewWindow(attacker, target, currentTime, calculatedDamage);
                m_ComboWindows[key] = window;
                return calculatedDamage;  // 新窗口，直接返回计算的伤害
            }
        }
        
        /// <summary>
        /// 清理过期的连击窗口（定期调用，避免内存泄漏）
        /// </summary>
        public void CleanupExpiredWindows()
        {
            float currentTime = Time.time;
            List<string> keysToRemove = new List<string>();
            
            foreach (var kvp in m_ComboWindows)
            {
                // 过期时间 = 窗口期 * 2（给一些缓冲时间）
                if (currentTime - kvp.Value.WindowStartTime > m_WindowDuration * 2f)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }
            
            foreach (string key in keysToRemove)
            {
                m_ComboWindows.Remove(key);
            }
        }
        
        /// <summary>
        /// 强制关闭指定攻击者-目标对的连击窗口（例如目标死亡时）
        /// </summary>
        public void CloseWindow(CharacterBase attacker, CharacterBase target)
        {
            if (attacker == null || target == null)
            {
                return;
            }
            
            string key = GetComboKey(attacker, target);
            m_ComboWindows.Remove(key);
        }
        
        /// <summary>
        /// 清理所有连击窗口
        /// </summary>
        public void ClearAllWindows()
        {
            m_ComboWindows.Clear();
        }
        
        /// <summary>
        /// 设置连击窗口期持续时间
        /// </summary>
        public void SetWindowDuration(float duration)
        {
            m_WindowDuration = Mathf.Max(0.05f, duration);  // 最小0.05秒
        }
        
        #endregion
        
        #region Private Methods
        
        /// <summary>
        /// 获取连击窗口的键值
        /// 使用对象的哈希码生成唯一键（CharacterBase 不是 MonoBehaviour，没有 GetInstanceID）
        /// </summary>
        private string GetComboKey(CharacterBase attacker, CharacterBase target)
        {
            return $"{attacker.GetHashCode()}_{target.GetHashCode()}";
        }
        
        /// <summary>
        /// 创建新的连击窗口
        /// </summary>
        private ComboWindow CreateNewWindow(CharacterBase attacker, CharacterBase target, float startTime, float initialDamage)
        {
            ComboWindow window = new ComboWindow(attacker, target, startTime);
            window.TotalDamageDealt = initialDamage;
            window.LastCalculatedDamage = initialDamage;
            return window;
        }
        
        #endregion
    }
}

