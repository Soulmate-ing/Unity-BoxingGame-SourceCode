using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace BoxingAI.Input.Data
{
    /// <summary>
    /// 命令注册表
    /// 
    /// 职责：
    /// - 管理所有 CommandDefinitionSO，提供查询接口
    /// - 读取 ScriptableObject 单表，提供命令查询接口
    /// - 支持版本管理和缓存
    /// 
    /// 输入/输出：
    /// - 输入：CSV 导入脚本生成的 ScriptableObject
    /// - 输出：SmartCommandParser / PromptBuilder 使用命令数据
    /// 
    /// 限制：
    /// - 保证唯一性，支持版本管理
    /// </summary>
    [CreateAssetMenu(fileName = "CommandRegistry", menuName = "BoxingAI/Command Registry")]
    public class CommandRegistrySO : ScriptableObject
    {
        [Header("命令列表")]
        [Tooltip("所有命令定义的列表")]
        public List<CommandDefinitionSO> allCommands = new List<CommandDefinitionSO>();
        
        [Header("版本信息")]
        [Tooltip("注册表版本号（用于版本管理）")]
        public string version = "1.0.0";
        
        [Tooltip("最后更新时间")]
        public string lastUpdateTime;
        
        [Header("解析器配置")]
        [Tooltip("软阈值（0.0-1.0）：匹配分数超过此值直接使用匹配结果，不调用LLM")]
        [Range(0f, 1f)]
        public float softThreshold = 0.8f;
        
        [Tooltip("硬阈值（0.0-1.0）：匹配分数低于此值才调用LLM")]
        [Range(0f, 1f)]
        public float hardThreshold = 0.5f;
        
        [Tooltip("缓存最大条目数（LRU缓存）")]
        [Range(10, 1000)]
        public int cacheMaxEntries = 100;
        
        [Tooltip("缓存过期时间（秒，0表示不过期）")]
        [Range(0, 3600)]
        public int cacheTTLSeconds = 300;
        
        // 缓存：按 commandID 索引的命令字典
        private Dictionary<string, CommandDefinitionSO> _commandDict;
        private bool _isCacheDirty = true;
        
        /// <summary>
        /// 加载注册表（初始化缓存）
        /// </summary>
        public void LoadRegistry()
        {
            if (_isCacheDirty || _commandDict == null)
            {
                _commandDict = new Dictionary<string, CommandDefinitionSO>();
                
                foreach (var cmd in allCommands)
                {
                    if (cmd != null && cmd.IsValid())
                    {
                        if (_commandDict.ContainsKey(cmd.commandID))
                        {
                            Debug.LogWarning($"[CommandRegistry] 发现重复的命令ID: {cmd.commandID}，将覆盖之前的定义");
                        }
                        _commandDict[cmd.commandID] = cmd;
                    }
                }
                
                _isCacheDirty = false;
                
                Debug.Log($"[CommandRegistry] 加载完成，共 {_commandDict.Count} 个有效命令");
            }
        }
        
        /// <summary>
        /// 获取所有命令
        /// </summary>
        public List<CommandDefinitionSO> GetAllCommands()
        {
            LoadRegistry();
            return allCommands.Where(cmd => cmd != null && cmd.IsValid()).ToList();
        }
        
        /// <summary>
        /// 根据 commandID 获取命令定义
        /// </summary>
        public CommandDefinitionSO GetCommandByID(string commandID)
        {
            LoadRegistry();
            if (_commandDict != null && _commandDict.TryGetValue(commandID, out CommandDefinitionSO cmd))
            {
                return cmd;
            }
            return null;
        }
        
        /// <summary>
        /// 获取所有本地规则命令（localOnly = true）
        /// </summary>
        public List<CommandDefinitionSO> GetLocalOnlyCommands()
        {
            LoadRegistry();
            return GetAllCommands().Where(cmd => cmd.localOnly).OrderByDescending(cmd => cmd.priority).ToList();
        }
        
        /// <summary>
        /// 获取所有可发送给AI的命令（localOnly = false）
        /// </summary>
        public List<CommandDefinitionSO> GetAICommands()
        {
            LoadRegistry();
            return GetAllCommands().Where(cmd => !cmd.localOnly).OrderByDescending(cmd => cmd.priority).ToList();
        }
        
        /// <summary>
        /// 生成 Prompt 列表（用于构建 AI 系统提示词）
        /// </summary>
        public string GeneratePromptList()
        {
            LoadRegistry();
            // 注意：这里应该包含所有命令，不仅仅是AI命令，因为LLM需要知道所有可用命令
            var commands = GetAllCommands();
            
            if (commands.Count == 0)
            {
                return "当前没有可用的命令定义。";
            }
            
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("可用命令列表（按优先级排序）：");
            sb.AppendLine();
            
            // 按优先级排序，优先显示常用命令
            var sortedCommands = commands.OrderByDescending(c => c.priority).ThenBy(c => c.commandID);
            
            foreach (var cmd in sortedCommands)
            {
                sb.AppendLine($"**{cmd.commandID}**");
                sb.AppendLine($"  - 描述: {cmd.descriptionForAI}");
                
                var keywords = cmd.GetKeywordsList();
                if (keywords.Count > 0)
                {
                    sb.AppendLine($"  - 关键词: {string.Join(", ", keywords)}");
                }
                
                var pinyinPatterns = cmd.GetPinyinPatternsList();
                if (pinyinPatterns.Count > 0)
                {
                    sb.AppendLine($"  - 拼音: {string.Join(", ", pinyinPatterns)}");
                }
                
                if (!string.IsNullOrEmpty(cmd.parameterDescription))
                {
                    sb.AppendLine($"  - 参数: {cmd.parameterDescription}");
                }
                
                sb.AppendLine($"  - 优先级: {cmd.priority}");
                sb.AppendLine();
            }
            
            return sb.ToString();
        }
        
        /// <summary>
        /// 生成示例列表（用于构建 AI 系统提示词）
        /// 从命令的关键词和描述中自动生成示例
        /// </summary>
        public string GenerateExamples(int maxExamples = 5)
        {
            LoadRegistry();
            var commands = GetAllCommands();
            
            if (commands.Count == 0)
            {
                return "";
            }
            
            // 按优先级排序，优先显示常用命令
            var sortedCommands = commands.OrderByDescending(c => c.priority).ThenBy(c => c.commandID).Take(maxExamples);
            
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("## 重要示例（帮助理解）");
            
            foreach (var cmd in sortedCommands)
            {
                // 优先使用 Examples 字段，如果没有则从 Keywords 生成
                var examples = cmd.GetExamplesList();
                if (examples.Count > 0)
                {
                    // 格式化示例文本（用引号包裹，用顿号连接）
                    var formattedExamples = examples.Select(e => $"\"{e}\"");
                    string exampleList = string.Join("、", formattedExamples);
                    
                    // 构建示例行
                    sb.AppendLine($"- {exampleList} → **{cmd.commandID}**（{cmd.descriptionForAI}）");
                }
            }
            
            return sb.ToString();
        }
        
        /// <summary>
        /// 验证注册表（检查重复ID、无效命令等）
        /// </summary>
        public bool ValidateRegistry(out List<string> errors)
        {
            errors = new List<string>();
            LoadRegistry();
            
            // 检查重复ID
            var idGroups = allCommands
                .Where(cmd => cmd != null && !string.IsNullOrEmpty(cmd.commandID))
                .GroupBy(cmd => cmd.commandID)
                .Where(g => g.Count() > 1);
            
            foreach (var group in idGroups)
            {
                errors.Add($"发现重复的命令ID: {group.Key}（出现 {group.Count()} 次）");
            }
            
            // 检查无效命令
            int invalidCount = allCommands.Count(cmd => cmd == null || !cmd.IsValid());
            if (invalidCount > 0)
            {
                errors.Add($"发现 {invalidCount} 个无效的命令定义");
            }
            
            return errors.Count == 0;
        }
        
        /// <summary>
        /// 标记缓存为脏（当命令列表更新时调用）
        /// </summary>
        public void MarkCacheDirty()
        {
            _isCacheDirty = true;
        }
        
        private void OnValidate()
        {
            // Unity Editor 中自动验证
            MarkCacheDirty();
        }
    }
}

