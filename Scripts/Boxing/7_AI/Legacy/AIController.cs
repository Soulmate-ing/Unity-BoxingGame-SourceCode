using UnityEngine;
using Boxing.Commands;

namespace Boxing.AI
{
    /// <summary>
    /// AI 大脑核心/驱动器
    /// 
    /// AIController 是 AI 系统的"驱动器"和"策略持有者"。
    /// 作为 MonoBehaviour 驱动器，负责持有并驱动 AI 的决策逻辑（IAIStrategy），
    /// 并在 Update 循环中调用策略，将生成的 ICommand 提交到 AI 自己的 CommandProcessor 队列中。
    /// 
    /// 它的职责是高度内聚的：只负责驱动 AI 的决策时钟（Update），并管理 AI 当前的行为策略（IAIStrategy）。
    /// 它不关心如何决策（那是 IAIStrategy 的职责），也不关心命令如何执行（那是 CommandProcessor 的职责）。
    /// 它完美地将 AI 的输入流与玩家的输入流隔离开来，但最终将 ICommand 汇入相同的战斗逻辑管道。
    /// </summary>
    public class AIController : MonoBehaviour
    {
        // =======================================================
        // A. 依赖的数据模型/变量 (内部引用)
        // =======================================================
        
        /// <summary>
        /// 当前正在使用的决策逻辑
        /// </summary>
        private IAIStrategy _currentStrategy;
        
        /// <summary>
        /// AI 自身角色的引用
        /// </summary>
        private Boxing.Character.CharacterBase _selfCharacter;
        
        /// <summary>
        /// 玩家角色的引用
        /// </summary>
        private Boxing.Character.CharacterBase _opponentCharacter;
        
        /// <summary>
        /// AI 自己的命令处理器实例
        /// </summary>
        private CommandProcessor _commandProcessor;
        
        // =======================================================
        // B. 核心方法 (MonoBehaviour Lifecycle & Public API)
        // =======================================================
        
        /// <summary>
        /// 初始化 AI 自身的 CharacterBase 实例及其所有子系统
        /// </summary>
        void Awake()
        {
            // TODO: 后续阶段实现完整的初始化逻辑
            // 1. 获取或创建 AI 自身的 CharacterBase 组件
            // _selfCharacter = GetComponent<Boxing.Character.CharacterBase>();
            // 2. 查找玩家角色（通过 Tag 或其他方式）
            // _opponentCharacter = GameObject.FindGameObjectWithTag("Player").GetComponent<Boxing.Character.CharacterBase>();
            // 3. 创建 CommandProcessor 实例
            // _commandProcessor = new CommandProcessor(_selfCharacter);
            // 4. 初始化默认策略
            // _currentStrategy = new RandomAIStrategy();
            // _currentStrategy.Initialize(_selfCharacter, _opponentCharacter);
        }
        
        /// <summary>
        /// 驱动 AI 决策循环
        /// </summary>
        void Update()
        {
            if (_currentStrategy == null || _commandProcessor == null)
            {
                return;
            }
            
            // 调用策略决策并提交命令
            GenerateAndEnqueueCommand(Time.deltaTime);
            
            // 处理命令队列
            _commandProcessor.ProcessCommands();
        }
        
        /// <summary>
        /// 切换 AI 的行为模式（例如：从 RandomAIStrategy 切换到 AggressiveAIStrategy）
        /// </summary>
        /// <param name="newStrategy">新的 AI 策略</param>
        public void SetStrategy(IAIStrategy newStrategy)
        {
            if (newStrategy == null)
            {
                Debug.LogWarning("[AIController] 尝试设置空策略");
                return;
            }
            
            _currentStrategy = newStrategy;
            
            // 重新初始化策略
            if (_selfCharacter != null && _opponentCharacter != null)
            {
                _currentStrategy.Initialize(_selfCharacter, _opponentCharacter);
            }
        }
        
        /// <summary>
        /// (Internal) 调用 _currentStrategy.Decide() 并将命令提交到 _commandProcessor
        /// </summary>
        /// <param name="dt">时间增量</param>
        private void GenerateAndEnqueueCommand(float dt)
        {
            if (_currentStrategy == null || _commandProcessor == null)
            {
                return;
            }
            
            // 调用策略决策
            ICommand command = _currentStrategy.Decide(dt);
            
            // 如果策略返回了命令，将其加入队列
            if (command != null)
            {
                _commandProcessor.Enqueue(command);
            }
        }
    }
}

