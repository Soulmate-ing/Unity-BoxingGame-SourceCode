using System.Collections.Generic;
using System.Linq;

namespace Boxing.Combat
{
    /// <summary>
    /// 冷却系统
    /// 
    /// CooldownSystem 是您战斗系统中的"时间限制器"。
    /// 它的职责是高度内聚的：只负责管理动作的时间戳和可用性。
    /// 
    /// 它不关心体力或状态，只通过 actionId 来跟踪哪个动作在何时可用。
    /// 它被 ICommand.CanExecute() 查询（调用 CheckCooldown），
    /// 并被 ICommand.Execute() 修改（调用 StartCooldown），
    /// 是控制战斗节奏和防止"刷操作"的核心服务。
    /// </summary>
    public class CooldownSystem
    {
        // =======================================================
        // A. 依赖的数据模型/变量 (内部引用)
        // =======================================================
        
        /// <summary>
        /// 存储动作 ID 和其冷却结束的绝对时间点
        /// Key: 动作 ID (string)
        /// Value: 冷却结束的绝对时间 (float, 使用 Time.time)
        /// </summary>
        private Dictionary<string, float> _cooldowns;
        
        // =======================================================
        // B. 构造函数
        // =======================================================
        
        /// <summary>
        /// 初始化冷却系统
        /// </summary>
        public CooldownSystem()
        {
            _cooldowns = new Dictionary<string, float>();
        }
        
        // =======================================================
        // C. 核心方法 (对外契约)
        // =======================================================
        
        /// <summary>
        /// 检查指定动作 ID 是否仍在冷却中
        /// </summary>
        /// <param name="actionId">动作的唯一标识符</param>
        /// <returns>如果动作在冷却中返回 true，否则返回 false</returns>
        public bool CheckCooldown(string actionId)
        {
            if (string.IsNullOrEmpty(actionId))
            {
                return false;
            }
            
            // 如果字典中没有该动作，说明不在冷却中
            if (!_cooldowns.ContainsKey(actionId))
            {
                return false;
            }
            
            // 检查冷却时间是否已过
            float cooldownEndTime = _cooldowns[actionId];
            float currentTime = UnityEngine.Time.time;
            
            // 如果当前时间已经超过冷却结束时间，说明冷却已完成
            if (currentTime >= cooldownEndTime)
            {
                // 移除已完成的冷却记录
                _cooldowns.Remove(actionId);
                return false;
            }
            
            // 仍在冷却中
            return true;
        }
        
        /// <summary>
        /// 记录一个动作，使其进入冷却状态
        /// </summary>
        /// <param name="actionId">动作的唯一标识符</param>
        /// <param name="duration">冷却持续时间（秒）</param>
        public void StartCooldown(string actionId, float duration)
        {
            if (string.IsNullOrEmpty(actionId))
            {
                return;
            }
            
            if (duration <= 0)
            {
                // 如果冷却时间为 0 或负数，不记录冷却
                return;
            }
            
            // 计算冷却结束的绝对时间
            float cooldownEndTime = UnityEngine.Time.time + duration;
            
            // 记录或更新冷却时间
            _cooldowns[actionId] = cooldownEndTime;
        }
        

        //TODO: 后续阶段实现完整的GetAvailableActions方法
        /// <summary>
        /// 为 AI 系统提供“不在冷却中的动作列表”，用于决策
        /// </summary>
        /// <returns>未在冷却中的动作 ID 列表</returns>
        public List<string> GetAvailableActions()
        {
            float currentTime = UnityEngine.Time.time;
            List<string> availableActions = new List<string>();
            
            // 遍历所有冷却记录，找出已完成的
            var completedCooldowns = _cooldowns
                .Where(kvp => currentTime >= kvp.Value)
                .Select(kvp => kvp.Key)
                .ToList();
            
            // 移除已完成的冷却记录
            foreach (var actionId in completedCooldowns)
            {
                _cooldowns.Remove(actionId);
            }
            
            // 注意：此方法返回的是"不在冷却中的动作"
            // 实际使用中，可能需要传入所有可能的动作列表，然后过滤出可用的
            // 当前实现返回空列表，因为无法知道所有可能的动作
            
            return availableActions;
        }
        
        /// <summary>
        /// 获取指定动作的剩余冷却时间
        /// </summary>
        /// <param name="actionId">动作的唯一标识符</param>
        /// <returns>剩余冷却时间（秒），如果不在冷却中则返回 0</returns>
        public float GetRemainingCooldown(string actionId)
        {
            if (string.IsNullOrEmpty(actionId) || !_cooldowns.ContainsKey(actionId))
            {
                return 0f;
            }
            
            float cooldownEndTime = _cooldowns[actionId];
            float currentTime = UnityEngine.Time.time;
            float remaining = cooldownEndTime - currentTime;
            
            // 如果冷却已完成，移除记录并返回 0
            if (remaining <= 0)
            {
                _cooldowns.Remove(actionId);
                return 0f;
            }
            
            return remaining;
        }
        
        /// <summary>
        /// 清除所有冷却记录
        /// </summary>
        public void ClearAll()
        {
            _cooldowns.Clear();
        }
    }
}

