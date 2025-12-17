using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BoxingAI.Input.Data; // CommandData, CommandDefinitionSO, AINetConfigSO
using BoxingAI.Input.Orchestrator;
using BoxingAI.Input.AI;
using BoxingAI.Input.LLM; // LLMService

namespace BoxingAI.Input.AI
{
    /// <summary>
    /// AI 管理器（门面/管理器）
    /// 
    /// 职责：
    /// - Unity MonoBehaviour 生命周期管理（Awake、Start）
    /// - 初始化 LLMService（单例获取和配置）
    /// - 创建和管理 SmartCommandParser 实例
    /// - 提供统一入口（ProcessPlayerInput）
    /// - 提供事件通知（OnCommandParsed）
    /// - 提供 Inspector 配置接口（enableSmartParser、forceUseLLM）
    /// - 提供缓存管理接口（ClearAllCaches、LogCacheStats）
    /// 
    /// 注意：
    /// - 实际的解析决策逻辑在 SmartCommandParser 中实现
    /// - SmartCommandParser 负责：缓存 → 本地规则 → 匹配器 → LLM 的完整流程
    /// - 本类只是门面，将请求委托给 SmartCommandParser 处理
    /// 
    /// 输入/输出：
    /// - 输入：玩家语音/文本
    /// - 输出：CommandData 列表
    /// </summary>
    public class AIManager : MonoBehaviour
    {
        [Header("配置")]
        [Tooltip("命令注册表")]
        [SerializeField] private CommandRegistrySO commandRegistry;
        
        [Tooltip("AI 网络配置（服务器地址、模型等）")]
        [SerializeField] private AINetConfigSO aiNetConfig;
        
        [Header("策略设置")]
        [Tooltip("是否启用智能解析器")]
        [SerializeField] private bool enableSmartParser = true;
        
        [Tooltip("强制使用LLM（跳过本地规则和匹配器，仅用于测试LLM功能）")]
        [SerializeField] private bool forceUseLLM = false;
        
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool enableDebugLog = true;
        
        // 智能解析器实例
        private SmartCommandParser _smartParser;
        
        // LLM 服务实例（底层 LLM API 调用）
        private LLMService _llmService;
        
        // 事件：命令解析完成
        public System.Action<CommandData> OnCommandParsed;
        public System.Action<List<CommandData>> OnMultipleCommandsParsed;
        
        private void Awake()
        {
            // 初始化 LLM 服务
            _llmService = LLMService.Instance;
            
            if (aiNetConfig != null && _llmService != null)
            {
                _llmService.Initialize(aiNetConfig);
            }
        }
        
        private void Start()
        {
            // 确保命令注册表已加载
            if (commandRegistry != null)
            {
                commandRegistry.LoadRegistry();
                
                if (enableDebugLog)
                {
                    var allCommands = commandRegistry.GetAllCommands();
                    Debug.Log($"[AIManager] 命令注册表已加载，共 {allCommands.Count} 个命令");
                    
                    // 列出所有命令的关键词（用于调试）
                    foreach (var cmd in allCommands)
                    {
                        if (cmd != null)
                        {
                            var keywords = cmd.GetKeywordsList();
                            Debug.Log($"[AIManager] 命令: {cmd.commandID}, 关键词: {string.Join(", ", keywords)}, LocalOnly: {cmd.localOnly}");
                        }
                    }
                }
                
                // 初始化智能解析器
                _smartParser = new SmartCommandParser(commandRegistry, _llmService, forceUseLLM);
                
                if (forceUseLLM && enableDebugLog)
                {
                    Debug.LogWarning("[AIManager] ⚠️ 已启用强制LLM模式，将跳过本地规则和匹配器，所有输入都会调用LLM");
                }
            }
            else
            {
                Debug.LogError("[AIManager] ❌ 命令注册表未配置！请在 Inspector 中设置 Command Registry。");
            }
        }
        
        /// <summary>
        /// 处理玩家输入（主要入口方法）
        /// 
        /// 注意：本方法将解析请求委托给 SmartCommandParser 处理。
        /// SmartCommandParser 内部实现完整的决策流程：
        /// 缓存 → 本地规则 → 匹配器 → LLM（按优先级顺序）
        /// </summary>
        /// <param name="input">玩家输入的文本</param>
        /// <returns>解析后的命令数据列表</returns>
        public async Task<List<CommandData>> ProcessPlayerInput(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                Debug.LogWarning("[AIManager] 玩家输入为空");
                return new List<CommandData>();
            }
            
            if (enableDebugLog)
            {
                Debug.Log($"[AIManager] 📥 开始处理玩家输入: {input}");
            }
            
            // 将解析请求委托给 SmartCommandParser（真正的决策逻辑在 SmartCommandParser 中）
            if (enableSmartParser && _smartParser != null)
            {
                var result = await _smartParser.ParseAsync(input);
                if (result != null)
                {
                    var results = new List<CommandData> { result };
                    
                    if (enableDebugLog)
                    {
                        Debug.Log($"[AIManager] ✅ 解析完成: {input} -> {result.commandID}");
                    }
                    
                    // 触发事件
                    OnCommandParsed?.Invoke(result);
                    
                    return results;
                }
            }
            
            if (enableDebugLog)
            {
                Debug.LogWarning($"[AIManager] ❌ 未找到匹配命令: {input}");
            }
            
            return new List<CommandData>();
        }
        
        /// <summary>
        /// 设置命令注册表
        /// </summary>
        public void SetCommandRegistry(CommandRegistrySO registry)
        {
            commandRegistry = registry;
            
            // 重新初始化智能解析器
            if (registry != null)
            {
                _smartParser = new SmartCommandParser(registry, _llmService);
            }
            
            if (enableDebugLog)
            {
                Debug.Log("[AIManager] 命令注册表已更新");
            }
        }
        
        /// <summary>
        /// 清空所有缓存
        /// </summary>
        public void ClearAllCaches()
        {
            if (_smartParser != null)
            {
                _smartParser.ClearCache();
            }
            
            if (enableDebugLog)
            {
                Debug.Log("[AIManager] 所有缓存已清空");
            }
        }
        
        /// <summary>
        /// 获取缓存统计信息
        /// </summary>
        public void LogCacheStats()
        {
            if (_smartParser != null)
            {
                var stats = _smartParser.GetCacheStats();
                if (stats != null)
                {
                    Debug.Log($"[AIManager] 缓存统计: 总数={stats.TotalEntries}, 最大={stats.MaxEntries}, 过期={stats.ExpiredEntries}");
                }
            }
        }
    }
}
