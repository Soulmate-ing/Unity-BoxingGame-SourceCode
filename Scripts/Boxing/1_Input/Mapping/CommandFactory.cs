using UnityEngine;
using System;
using System.Collections.Generic;
using Boxing.Commands;
using Boxing.Data;
using BoxingAI.Input.Data;

namespace BoxingAI.Input.Mapping
{
    /// <summary>
    /// 命令工厂（数据驱动版本）
    /// 
    /// 职责：
    /// - 根据 CommandID 动态创建 ICommand 对象
    /// - 使用反射和命名约定，无需硬编码 switch case
    /// - 支持配置表映射（可选）
    /// 
    /// 优势：
    /// - 扩展性强：新增命令无需修改代码
    /// - 数据驱动：通过配置表管理命令映射
    /// - 自动降级：找不到命令时使用占位符
    /// </summary>
    public class CommandFactory : MonoBehaviour
    {
        #region 字段和属性
        
        [Header("配置注册表")]
        [Tooltip("ActionConfig 注册表（包含所有 ActionConfigSO 的引用）")]
        [SerializeField] private ActionConfigRegistrySO registry;
        
        [Header("命令映射配置（可选）")]
        [Tooltip("命令映射表（CommandID -> 命令类名），如果为空则使用命名约定")]
        [SerializeField] private CommandMappingConfigSO mappingConfig;
        
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool enableDebugLog = false;
        
        // 命令类型缓存（反射结果）
        private Dictionary<string, Type> _commandTypeCache = new Dictionary<string, Type>();
        
        // 命令类命名空间
        private const string COMMAND_NAMESPACE = "Boxing.Commands";
        
        // 参数应用器
        private CommandParameterApplier _parameterApplier;
        
        #endregion
        
        #region Unity 生命周期
        
        void Awake()
        {
            // 初始化参数应用器
            _parameterApplier = new CommandParameterApplier(enableDebugLog);
            
            // 如果注册表未配置，尝试自动加载
            if (registry == null)
            {
                // 尝试从 Resources 加载注册表（支持多种可能的路径）
                string[] possiblePaths = new string[]
                {
                    "Configs/9_ActionConfigRegistry/MainConfigRegistry",
                    "Configs/9_ActionConfigRegistry/MainActionRegistry",
                    "Configs/ActionConfigRegistry/MainConfigRegistry",
                    "Configs/ActionConfigRegistry/MainActionRegistry",
                    "MainConfigRegistry",
                    "MainActionRegistry"
                };
                
                foreach (string path in possiblePaths)
                {
                    registry = Resources.Load<ActionConfigRegistrySO>(path);
                    if (registry != null)
                    {
                        if (enableDebugLog)
                        {
                            Debug.Log($"[CommandFactory] ✅ 自动加载注册表成功: {path}，包含 {registry.Count} 个配置");
                        }
                        break;
                    }
                }
                
                // 如果还是未找到，报错
                if (registry == null)
                {
                    Debug.LogError("[CommandFactory] ❌ ActionConfigRegistrySO 未配置且自动加载失败！\n" +
                        "请确保 MainConfigRegistry.asset 位于 Resources 文件夹下，或在 Inspector 中手动拖拽赋值。\n" +
                        "建议路径: Assets/Resources/Configs/9_ActionConfigRegistry/MainConfigRegistry.asset");
                }
            }
            else if (enableDebugLog)
            {
                Debug.Log($"[CommandFactory] ✅ 注册表已配置，包含 {registry.Count} 个配置");
            }
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 根据 CommandID 创建命令对象（数据驱动）
        /// </summary>
        /// <param name="commandID">命令ID（来自 CommandDefinitionSO）</param>
        /// <param name="commandData">命令数据（可选，包含参数）</param>
        /// <returns>命令对象，如果创建失败返回占位符命令</returns>
        public ICommand CreateCommand(string commandID, CommandData commandData = null)
        {
            if (string.IsNullOrEmpty(commandID))
            {
                return null;
            }
            
            // 标准化命令ID（移除后缀）
            string normalizedID = NormalizeCommandID(commandID);
            
            if (enableDebugLog)
            {
                Debug.Log($"[CommandFactory] 🔄 创建命令: {commandID} (标准化: {normalizedID})");
            }
            
            // 【修复】移动命令特殊处理：所有移动命令都使用 MoveCommand
            if (IsMovementCommand(normalizedID))
            {
                return CreateMoveCommand(normalizedID);
            }
            
            // 1. 尝试通过映射配置查找
            string commandClassName = GetCommandClassNameFromMapping(normalizedID);
            
            // 2. 如果映射中没有，使用命名约定（CommandID + "Command"）
            if (string.IsNullOrEmpty(commandClassName))
            {
                commandClassName = $"{normalizedID}Command";
            }
            
            // 3. 使用反射创建命令实例
            ICommand command = CreateCommandByReflection(commandClassName, normalizedID);
            
            // 4. 如果反射失败，使用占位符命令
            if (command == null)
            {
                if (enableDebugLog)
                {
                    Debug.LogWarning($"[CommandFactory] ⚠️ 无法创建命令类 {commandClassName}，使用占位符命令");
                }
                command = CreatePlaceholderCommand(normalizedID, commandID);
            }
            
            // 5. 应用命令参数（如果有）
            if (command != null && commandData != null && commandData.parameters != null)
            {
                _parameterApplier?.ApplyParameters(command, commandData.parameters);
            }
            
            return command;
        }
        
        #endregion
        
        #region 私有辅助方法 - 命令创建
        
        /// <summary>
        /// 从映射配置获取命令类名
        /// </summary>
        private string GetCommandClassNameFromMapping(string commandID)
        {
            if (mappingConfig != null && mappingConfig.mappings != null)
            {
                foreach (var mapping in mappingConfig.mappings)
                {
                    if (mapping.commandID.Equals(commandID, StringComparison.OrdinalIgnoreCase))
                    {
                        return mapping.commandClassName;
                    }
                }
            }
            return null;
        }
        
        /// <summary>
        /// 使用反射创建命令实例
        /// </summary>
        private ICommand CreateCommandByReflection(string commandClassName, string commandID)
        {
            try
            {
                // 检查缓存
                if (!_commandTypeCache.TryGetValue(commandClassName, out Type commandType))
                {
                    // 尝试在命名空间中查找类型
                    string fullTypeName = $"{COMMAND_NAMESPACE}.{commandClassName}";
                    commandType = Type.GetType(fullTypeName);
                    
                    // 如果找不到，尝试在当前程序集中查找
                    if (commandType == null)
                    {
                        foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
                        {
                            commandType = assembly.GetType(fullTypeName);
                            if (commandType != null) break;
                            
                            // 也尝试不带命名空间
                            commandType = assembly.GetType(commandClassName);
                            if (commandType != null) break;
                        }
                    }
                    
                    if (commandType != null)
                    {
                        _commandTypeCache[commandClassName] = commandType;
                    }
                }
                
                if (commandType == null)
                {
                    return null;
                }
                
                // 检查是否实现 ICommand 接口
                if (!typeof(ICommand).IsAssignableFrom(commandType))
                {
                    if (enableDebugLog)
                    {
                        Debug.LogWarning($"[CommandFactory] 类型 {commandClassName} 未实现 ICommand 接口");
                    }
                    return null;
                }
                
                // 尝试创建实例（优先使用带 ActionConfigSO 的构造函数）
                ICommand command = null;
                
                // 1. 尝试带 ActionConfigSO 的构造函数
                ActionConfigSO config = LoadActionConfig($"{commandID}Config");
                
                if (config != null)
                {
                    var constructorWithConfig = commandType.GetConstructor(new[] { typeof(ActionConfigSO) });
                    if (constructorWithConfig != null)
                    {
                        command = (ICommand)constructorWithConfig.Invoke(new object[] { config });
                        if (enableDebugLog)
                        {
                            Debug.Log($"[CommandFactory] ✅ 查表成功，创建命令: {commandClassName}");
                        }
                    }
                }
                
                // 2. 如果失败，尝试无参构造函数
                if (command == null)
                {
                    var parameterlessConstructor = commandType.GetConstructor(Type.EmptyTypes);
                    if (parameterlessConstructor != null)
                    {
                        command = (ICommand)parameterlessConstructor.Invoke(null);
                        if (enableDebugLog)
                        {
                            Debug.Log($"[CommandFactory] ✅ 使用无参构造函数创建命令: {commandClassName}");
                        }
                    }
                }
                
                return command;
            }
            catch (Exception ex)
            {
                if (enableDebugLog)
                {
                    Debug.LogError($"[CommandFactory] ❌ 反射创建命令失败: {commandClassName}, 错误: {ex.Message}");
                }
                return null;
            }
        }
        
        /// <summary>
        /// 【修复】检查是否是移动命令
        /// </summary>
        /// <param name="commandID">命令ID</param>
        /// <returns>如果是移动命令返回 true</returns>
        private bool IsMovementCommand(string commandID)
        {
            if (string.IsNullOrEmpty(commandID))
            {
                return false;
            }
            
            // 检查是否是移动命令（不区分大小写）
            string lowerID = commandID.ToLower();
            return lowerID == "forwardmove" || lowerID == "backmove" || 
                   lowerID == "leftmove" || lowerID == "rightmove" ||
                   lowerID.Contains("move");
        }
        
        /// <summary>
        /// 【修复】创建移动命令
        /// </summary>
        /// <param name="commandID">命令ID（如 "BackMove"）</param>
        /// <returns>MoveCommand 实例，如果创建失败返回 null</returns>
        private ICommand CreateMoveCommand(string commandID)
        {
            ActionConfigSO config = null;
            
            // 尝试多种命名格式加载配置（注册表会自动处理路径前缀）
            // 1. BackMove -> BackMoveConfig
            config = LoadActionConfig($"{commandID}Config");
            
            // 2. BackMove -> BackMove (不带Config后缀)
            if (config == null)
            {
                config = LoadActionConfig(commandID);
            }
            
            // 3. 如果命令ID包含Move，尝试去掉Move后缀再添加Config
            if (config == null && commandID.EndsWith("Move", StringComparison.OrdinalIgnoreCase))
            {
                string baseName = commandID.Substring(0, commandID.Length - 4);
                // BackMove -> BackMoveConfig
                config = LoadActionConfig($"{baseName}MoveConfig");
            }
            
            if (config == null)
            {
                if (enableDebugLog)
                {
                    Debug.LogWarning($"[CommandFactory] ⚠️ 无法找到移动命令配置: {commandID} (已尝试: {commandID}Config, {commandID})");
                }
                return null;
            }
            
            // 检查配置是否是移动类型
            if (!config.IsMovement)
            {
                if (enableDebugLog)
                {
                    Debug.LogWarning($"[CommandFactory] ⚠️ 配置 {config.name} 的 IsMovement 为 false，但被用于创建移动命令");
                }
            }
            
            // 创建 MoveCommand 实例
            // 注意：参数化移动需要角色 Transform 才能将本地方向转换为世界方向
            // 这里返回 null，调用者需要提供角色 Transform 或使用其他方法创建移动命令
            if (enableDebugLog)
            {
                Debug.LogWarning($"[CommandFactory] ⚠️ 无法从 ActionConfigSO 直接创建参数化移动命令，需要角色 Transform。请使用 CreateMoveCommand(ActionConfigSO, Transform) 方法");
            }
            return null;
        }
        
        /// <summary>
        /// 从 ActionConfigSO 创建参数化移动命令
        /// 
        /// 将 ActionConfigSO 中的本地方向和距离转换为世界坐标的参数化移动命令
        /// </summary>
        /// <param name="config">动作配置（必须是移动类型）</param>
        /// <param name="characterTransform">角色 Transform（用于将本地方向转换为世界方向）</param>
        /// <returns>移动命令对象，如果创建失败返回 null</returns>
        public ICommand CreateMoveCommand(ActionConfigSO config, Transform characterTransform)
        {
            if (config == null)
            {
                return null;
            }
            
            if (!config.IsMovement)
            {
                if (enableDebugLog)
                {
                    Debug.LogWarning($"[CommandFactory] ⚠️ ActionConfigSO '{config.name}' 的 IsMovement 为 false，无法创建移动命令");
                }
                return null;
            }
            
            if (characterTransform == null)
            {
                if (enableDebugLog)
                {
                    Debug.LogWarning("[CommandFactory] ⚠️ CharacterTransform 为空，无法将本地方向转换为世界方向");
                }
                return null;
            }
            
            // 将本地方向转换为世界方向
            Vector3 worldDirection = characterTransform.TransformDirection(config.MoveDirectionVector);
            float distance = config.MoveDistance;
            
            // 创建参数化移动命令
            ICommand moveCommand = new MoveCommand(worldDirection, distance);
            
            if (enableDebugLog)
            {
                Debug.Log($"[CommandFactory] ✅ 创建参数化移动命令: {config.name}, 世界方向: {worldDirection}, 距离: {distance}米");
            }
            
            return moveCommand;
        }
        
        /// <summary>
        /// 标准化命令ID（移除后缀）
        /// </summary>
        private string NormalizeCommandID(string commandID)
        {
            if (string.IsNullOrEmpty(commandID))
            {
                return commandID;
            }
            
            string normalized = commandID;
            if (normalized.EndsWith("ICommond", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(0, normalized.Length - "ICommond".Length);
            }
            else if (normalized.EndsWith("ICommand", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(0, normalized.Length - "ICommand".Length);
            }
            else if (normalized.EndsWith("Command", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(0, normalized.Length - "Command".Length);
            }
            
            return normalized;
        }
        
        #endregion
        
        #region 私有辅助方法 - 资源加载
        
        /// <summary>
        /// 加载 ActionConfigSO（通过注册表查表）
        /// </summary>
        private ActionConfigSO LoadActionConfig(string configName)
        {
            if (registry == null)
            {
                if (enableDebugLog)
                {
                    Debug.LogWarning($"[CommandFactory] ⚠️ 注册表未配置，无法加载配置: {configName}");
                }
                return null;
            }
            
            return registry.GetConfig(configName);
        }
        
        /// <summary>
        /// 创建占位符命令
        /// </summary>
        private ICommand CreatePlaceholderCommand(string normalizedID, string originalID)
        {
            return new PlaceholderCommand(normalizedID, originalID);
        }
        
        /// <summary>
        /// 清空缓存
        /// </summary>
        public void ClearCache()
        {
            _commandTypeCache.Clear();
            if (enableDebugLog)
            {
                Debug.Log("[CommandFactory] 缓存已清空");
            }
        }
        
        #endregion
    }
    
    #region 辅助类
    
    /// <summary>
    /// 命令映射配置（ScriptableObject）
    /// 用于自定义 CommandID 到命令类名的映射
    /// </summary>
    [CreateAssetMenu(fileName = "CommandMappingConfig", menuName = "BoxingAI/Command Mapping Config")]
    public class CommandMappingConfigSO : ScriptableObject
    {
        [System.Serializable]
        public class CommandMapping
        {
            [Tooltip("命令ID（来自 CommandDefinitionSO）")]
            public string commandID;
            
            [Tooltip("命令类名（如：LeftHookCommand）")]
            public string commandClassName;
        }
        
        [Tooltip("命令映射列表")]
        public List<CommandMapping> mappings = new List<CommandMapping>();
    }
    
    /// <summary>
    /// 占位符命令（临时实现）
    /// </summary>
    internal class PlaceholderCommand : ICommand
    {
        private string _commandType;
        private string _actionName;
        
        public PlaceholderCommand(string commandType, string actionName)
        {
            _commandType = commandType;
            _actionName = actionName;
        }
        
        public string Id => $"{_commandType}_{_actionName}";
        public int Priority => 1;
        public float StaminaCost => 0f;
        public float Cooldown => 0f;
        
        public bool CanExecute(Boxing.Character.CharacterBase source) => true;
        
        public void Execute(Boxing.Character.CharacterBase source)
        {
            Debug.LogWarning($"[PlaceholderCommand] TODO: 执行命令 {_commandType} ({_actionName}) - 需要实现对应的 Command 类");
        }
        
        public override string ToString() => $"{_commandType}({_actionName})";
    }
    
    #endregion
}

