using UnityEngine;
using Boxing.Commands;
using Boxing.Data;
using BoxingAI.Input.Mapping;

namespace Boxing.AI.CommandCreation
{
    /// <summary>
    /// CommandFactory 适配器（简化版）
    /// 
    /// 职责：
    /// - 将 CommandFactory (MonoBehaviour) 适配为 ICommandFactory 接口
    /// - 让 AI 策略可以复用 CommandFactory 的完整功能
    /// 
    /// 优势：
    /// - 代码简洁（约 50 行 vs 317 行）
    /// - 无需维护重复的反射逻辑
    /// - 更可靠（不依赖私有字段反射）
    /// - 统一的命令创建逻辑（玩家输入和 AI 使用同一个工厂）
    /// 
    /// TODO: 性能优化方案
    /// 如果后续性能成为瓶颈（AI 决策频率很高，重复加载 ActionConfigSO 影响性能），
    /// 可以考虑以下优化方案：
    /// 1. 在 CommandFactory 中添加 CreateCommand(ActionConfigSO actionConfig) 重载方法
    /// 2. 或者实现缓存机制，避免重复加载相同的 ActionConfigSO
    /// </summary>
    public class CommandFactoryAdapter : ICommandFactory
    {
        #region 字段和属性
        
        /// <summary>
        /// 被适配的 CommandFactory 实例
        /// </summary>
        private CommandFactory _commandFactory;
        
        /// <summary>
        /// 角色 Transform 引用（用于创建移动命令时转换本地方向为世界方向）
        /// </summary>
        private Transform _characterTransform;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;
        
        #endregion
        
        #region 构造函数
        
        /// <summary>
        /// 初始化适配器
        /// </summary>
        /// <param name="commandFactory">CommandFactory 实例（如果为 null，会尝试查找场景中的实例）</param>
        /// <param name="characterTransform">角色 Transform（可选，用于创建移动命令时转换本地方向为世界方向）</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public CommandFactoryAdapter(CommandFactory commandFactory = null, Transform characterTransform = null, bool enableDebugLog = true)
        {
            _enableDebugLog = enableDebugLog;
            _characterTransform = characterTransform;
            
            // 如果没有提供 CommandFactory，尝试查找场景中的实例
            if (commandFactory == null)
            {
                _commandFactory = Object.FindObjectOfType<CommandFactory>();
                if (_commandFactory == null && _enableDebugLog)
                {
                    Debug.LogWarning("[CommandFactoryAdapter] ⚠️ 未找到场景中的 CommandFactory，将创建临时实例");
                    // 创建一个临时的 GameObject 来挂载 CommandFactory
                    GameObject tempGO = new GameObject("TempCommandFactory");
                    _commandFactory = tempGO.AddComponent<CommandFactory>();
                    Object.DontDestroyOnLoad(tempGO); // 防止场景切换时被销毁
                }
            }
            else
            {
                _commandFactory = commandFactory;
            }
            
            if (_commandFactory != null && _enableDebugLog)
            {
                Debug.Log("[CommandFactoryAdapter] ✅ 成功初始化，使用 CommandFactory 创建命令");
            }
        }
        
        #endregion
        
        #region ICommandFactory 实现
        
        /// <summary>
        /// 根据动作配置创建命令
        /// 
        /// 注意：CommandFactory 会重新加载 ActionConfigSO，这是重复的。
        /// 但由于 AI 决策频率较低（2-5秒一次），这个性能损失可以接受。
        /// 如果后续性能成为瓶颈，请参考类注释中的 TODO 优化方案。
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <returns>命令对象，如果创建失败返回 null</returns>
        public ICommand CreateCommand(ActionConfigSO action)
        {
            if (action == null)
            {
                return null;
            }
            
            if (_commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogError("[CommandFactoryAdapter] ❌ CommandFactory 未初始化");
                }
                return null;
            }
            
            // 移动命令特殊处理：从 ActionConfigSO 转换为参数化移动命令
            if (action.IsMovement)
            {
                // 如果提供了角色 Transform，直接创建移动命令
                if (_characterTransform != null)
                {
                    return CreateMoveCommand(action, _characterTransform);
                }
                
                // 如果没有角色 Transform，尝试从场景中查找（降级方案）
                // 注意：这只是一个临时方案，最好在构造时提供角色 Transform
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[CommandFactoryAdapter] ⚠️ 无法创建移动命令：未提供角色 Transform。请使用 CreateMoveCommand(ActionConfigSO, Transform) 方法或在构造时提供角色 Transform");
                }
                return null;
            }
            
            // 从 ActionConfigSO.name 提取 CommandID
            // 例如："LeftHookConfig" → "LeftHook"
            string commandID = ExtractCommandID(action.name);
            if (string.IsNullOrEmpty(commandID))
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[CommandFactoryAdapter] ⚠️ 无法从 ActionConfigSO.name 提取 CommandID: {action.name}");
                }
                return null;
            }
            
            // 直接使用 CommandFactory 创建命令
            // TODO: 性能优化 - CommandFactory 会重新加载 ActionConfigSO，这是重复的
            // 如果后续性能成为瓶颈，可以考虑：
            // 1. 在 CommandFactory 中添加 CreateCommand(ActionConfigSO actionConfig) 重载方法
            // 2. 或者实现缓存机制，避免重复加载相同的 ActionConfigSO
            ICommand command = _commandFactory.CreateCommand(commandID, null);
            
            return command;
        }
        
        /// <summary>
        /// 从 ActionConfigSO 创建参数化移动命令
        /// 
        /// 将 ActionConfigSO 中的本地方向和距离转换为世界坐标的参数化移动命令
        /// </summary>
        /// <param name="action">动作配置（必须是移动类型）</param>
        /// <param name="characterTransform">角色 Transform（用于将本地方向转换为世界方向）</param>
        /// <returns>移动命令对象，如果创建失败返回 null</returns>
        public ICommand CreateMoveCommand(ActionConfigSO action, Transform characterTransform)
        {
            if (action == null)
            {
                return null;
            }
            
            if (!action.IsMovement)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[CommandFactoryAdapter] ⚠️ ActionConfigSO '{action.name}' 的 IsMovement 为 false，无法创建移动命令");
                }
                return null;
            }
            
            if (characterTransform == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[CommandFactoryAdapter] ⚠️ CharacterTransform 为空，无法将本地方向转换为世界方向");
                }
                return null;
            }
            
            // 将本地方向转换为世界方向
            Vector3 worldDirection = characterTransform.TransformDirection(action.MoveDirectionVector);
            float distance = action.MoveDistance;
            
            // 创建参数化移动命令（使用方向+距离的方式，保持向后兼容）
            return new MoveCommand(worldDirection, distance);
        }

        /// <summary>
        /// 创建移动到目标位置的移动命令
        /// 用于移动到可攻击范围内的目标位置
        /// </summary>
        /// <param name="targetPosition">目标位置（世界坐标）</param>
        /// <returns>移动命令对象</returns>
        public ICommand CreateMoveCommandToTarget(Vector3 targetPosition)
        {
            return new MoveCommand(targetPosition);
        }
        
        #endregion
        
        #region 私有辅助方法
        
        /// <summary>
        /// 从 ActionConfigSO.name 提取 CommandID
        /// 例如："LeftHookConfig" → "LeftHook"
        /// </summary>
        /// <param name="actionConfigName">ActionConfigSO 的名称</param>
        /// <returns>CommandID，如果提取失败返回 null</returns>
        private string ExtractCommandID(string actionConfigName)
        {
            if (string.IsNullOrEmpty(actionConfigName))
            {
                return null;
            }
            
            // 去掉 "Config" 后缀
            if (actionConfigName.EndsWith("Config", System.StringComparison.OrdinalIgnoreCase))
            {
                return actionConfigName.Substring(0, actionConfigName.Length - "Config".Length);
            }
            
            return actionConfigName;
        }
        
        #endregion
    }
}
