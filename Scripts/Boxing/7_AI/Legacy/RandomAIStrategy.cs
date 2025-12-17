using UnityEngine;
using Boxing.Commands;
using Boxing.Data;

namespace Boxing.AI
{
    /// <summary>
    /// 随机 AI 策略
    /// 
    /// RandomAIStrategy 随机策略。作为 IAIStrategy 的最简实现，它基于计时器和随机数，
    /// 周期性地决策并生成一个随机的攻击或防御 ICommand。
    /// </summary>
    public class RandomAIStrategy : IAIStrategy
    {
        // =======================================================
        // A. 依赖的数据模型/变量 (内部引用)
        // =======================================================
        
        /// <summary>
        /// AI 自身角色的引用
        /// </summary>
        private Boxing.Character.CharacterBase _self;
        
        /// <summary>
        /// 对手角色的引用
        /// </summary>
        private Boxing.Character.CharacterBase _opponent;
        
        /// <summary>
        /// 决策计时器
        /// </summary>
        private float _timer;
        
        /// <summary>
        /// 决策间隔时间（秒）
        /// </summary>
        private float _decisionInterval = 1.0f;
        
        /// <summary>
        /// 可用的动作配置列表（需要在外部设置）
        /// </summary>
        private ActionConfigSO[] _availableActions;
        
        // =======================================================
        // B. 核心方法 (IAIStrategy 接口实现)
        // =======================================================
        
        /// <summary>
        /// 初始化 AI 策略
        /// 传入 AI 自身和对手的引用
        /// </summary>
        /// <param name="self">AI 自身角色</param>
        /// <param name="opponent">对手角色</param>
        public void Initialize(Boxing.Character.CharacterBase self, Boxing.Character.CharacterBase opponent)
        {
            _self = self;
            _opponent = opponent;
            _timer = 0f;
            
            // TODO: 后续阶段从 Character 或配置中获取可用的动作列表
            // _availableActions = _self.GetAvailableActions();
        }
        
        /// <summary>
        /// AI 的核心决策方法
        /// 根据计时器和随机数，返回一个 ICommand（或 null）
        /// </summary>
        /// <param name="dt">时间增量</param>
        /// <returns>要执行的命令，如果当前不需要执行命令则返回 null</returns>
        public ICommand Decide(float dt)
        {
            // 更新计时器
            _timer += dt;
            
            // 如果还没到决策时间，返回 null
            if (_timer < _decisionInterval)
            {
                return null;
            }
            
            // 重置计时器
            _timer = 0f;
            
            // TODO: 后续阶段实现完整的随机决策逻辑
            // 1. 从 _availableActions 中随机选择一个 ActionConfigSO
            // 2. 根据 ActionConfigSO 创建对应的 ICommand（如 LeftHookCommand）
            // 3. 返回命令
            
            // 当前占位符实现：返回 null
            // 后续阶段会实现完整的随机命令生成逻辑
            return null;
        }
    }
}

