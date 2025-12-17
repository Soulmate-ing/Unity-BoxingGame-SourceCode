/*
 * Author: chenziqiong
 * Module: Voice Input System
 * Description: 本地/云端混合解析器，协调本地规则引擎和 LLM 服务。
 * 实现混合解析策略：本地规则优先（低延迟），未命中或置信度低时回退到 LLM（高准确率）。
 */
using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using BoxingAI.Input.Data;
using BoxingAI.Input.Local;
using BoxingAI.Input.LLM;

namespace BoxingAI.Input.Orchestrator
{
    /// <summary>
    /// 智能命令解析器（主协调器）
    /// 
    /// 职责：
    /// - 解析入口（本地优先；未命中或置信度低回退 LLM）
    /// - 协调 LocalRuleEngine、CommandMatcher、CommandCache、LLMAdapter
    /// 
    /// 输入/输出：
    /// - 输入：rawText, context, weights
    /// - 输出：CommandData 或 null
    /// 
    /// 限制：
    /// - 异步非阻塞，不在主线程阻塞帧
    /// </summary>
    public class SmartCommandParser
    {
        #region 字段和属性
        
        private LocalRuleEngine _localEngine;
        private CommandMatcher _matcher;
        private CommandCache _cache;
        private LLMAdapter _llmAdapter;
        private PromptBuilder _promptBuilder;
        private CommandRegistrySO _registry;
        
        // 从 CommandRegistrySO 读取配置，不再硬编码
        private float _softThreshold;
        private float _hardThreshold;
        
        // 调试选项：强制使用LLM（跳过本地规则和匹配器）
        private bool _forceUseLLM = false;
        
        #endregion
        
        #region 构造函数
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="registry">命令注册表</param>
        /// <param name="llmService">LLM服务（可选）</param>
        /// <param name="forceUseLLM">强制使用LLM，跳过本地规则和匹配器（用于测试）</param>
        public SmartCommandParser(CommandRegistrySO registry, LLMService llmService = null, bool forceUseLLM = false)
        {
            _registry = registry;
            _forceUseLLM = forceUseLLM;
            
            // 从 CommandRegistrySO 读取配置
            if (registry != null)
            {
                registry.LoadRegistry();
                
                // 读取阈值配置（如果未设置或无效，使用默认值）
                _softThreshold = registry.softThreshold > 0f ? registry.softThreshold : 0.8f;
                _hardThreshold = registry.hardThreshold > 0f ? registry.hardThreshold : 0.5f;
                
                // 确保软阈值 >= 硬阈值（逻辑验证）
                if (_softThreshold < _hardThreshold)
                {
                    UnityEngine.Debug.LogWarning($"[SmartCommandParser] ⚠️ 软阈值({_softThreshold})小于硬阈值({_hardThreshold})，自动调整");
                    _softThreshold = _hardThreshold;
                }
                
                UnityEngine.Debug.Log($"[SmartCommandParser] 📋 配置加载: softThreshold={_softThreshold}, hardThreshold={_hardThreshold}, cacheMaxEntries={registry.cacheMaxEntries}, cacheTTLSeconds={registry.cacheTTLSeconds}");
            }
            else
            {
                // 如果没有注册表，使用默认值
                _softThreshold = 0.8f;
                _hardThreshold = 0.5f;
                UnityEngine.Debug.LogWarning("[SmartCommandParser] ⚠️ CommandRegistrySO 为空，使用默认配置值");
            }
            
            // 初始化本地引擎（如果未强制使用LLM）
            if (!_forceUseLLM)
            {
                _localEngine = new LocalRuleEngine();
                _localEngine.Initialize(registry);
                
                // 初始化匹配器
                _matcher = new CommandMatcher(registry);
            }
            
            // 初始化缓存（使用配置）
            int cacheMaxEntries = registry != null ? registry.cacheMaxEntries : 100;
            int cacheTTLSeconds = registry != null ? registry.cacheTTLSeconds : 300;
            _cache = new CommandCache(cacheMaxEntries, cacheTTLSeconds);
            
            // 初始化 LLM 适配器（如果提供了 llmService）
            if (llmService != null)
            {
                _llmAdapter = new LLMAdapter(llmService);
                
                // 初始化提示词构建器
                string defaultTemplate = GetDefaultSystemTemplate();
                _promptBuilder = new PromptBuilder(defaultTemplate, registry);
            }
            
            UnityEngine.Debug.Log($"[SmartCommandParser] 初始化完成，注册表: {registry != null}, LLM服务: {llmService != null}, 强制LLM: {_forceUseLLM}");
        }
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 异步解析命令
        /// </summary>
        /// <param name="rawText">原始输入文本</param>
        /// <param name="context">上下文信息（可选）</param>
        /// <returns>解析后的命令数据</returns>
        public async Task<CommandData> ParseAsync(string rawText, Dictionary<string, string> context = null)
        {
            if (string.IsNullOrEmpty(rawText))
            {
                return null;
            }
            
            string cleaned = CleanText(rawText);
            string contextHash = context != null ? string.Join("|", context.Values) : "";
            string cacheKey = _cache.MakeKey(cleaned, contextHash);
            
            // 1. 检查缓存（如果强制使用LLM，跳过缓存）
            if (!_forceUseLLM && _cache.TryGet(cacheKey, out CommandData cached))
            {
                UnityEngine.Debug.Log($"[SmartCommandParser] 📦 缓存命中: {rawText} -> {cached.commandID}");
                return cached;
            }
            
            // 2. 本地规则引擎（最快，确定性匹配）- 如果强制使用LLM则跳过
            if (!_forceUseLLM && _localEngine != null && _localEngine.TryMatch(cleaned, out string localCommandID))
            {
                var cmdDef = _registry?.GetCommandByID(localCommandID);
                if (cmdDef != null)
                {
                    var cmdData = CommandData.FromCommandDefinition(cmdDef, rawText, 1.0f, "LocalRule");
                    _cache.Set(cacheKey, cmdData);
                    UnityEngine.Debug.Log($"[SmartCommandParser] ✅ 本地规则匹配: {rawText} -> {localCommandID}");
                    return cmdData;
                }
            }
            
            // 3. 命令匹配器（模糊匹配，计算分数）- 如果强制使用LLM则跳过
            MatchResult matchResult = null;
            if (!_forceUseLLM && _matcher != null)
            {
                matchResult = _matcher.FindBestMatch(cleaned);
                
                if (matchResult != null)
                {
                    UnityEngine.Debug.Log($"[SmartCommandParser] 匹配器找到结果: {rawText} -> {matchResult.Command.commandID} (score: {matchResult.Score:F2})");
                    
                    if (matchResult.Score >= _softThreshold)
                    {
                        // 分数足够高，直接使用
                        var cmdData = CommandData.FromCommandDefinition(matchResult.Command, rawText, matchResult.Score, "CommandMatcher");
                        _cache.Set(cacheKey, cmdData);
                        UnityEngine.Debug.Log($"[SmartCommandParser] ✅ 匹配器匹配: {rawText} -> {matchResult.Command.commandID} (score: {matchResult.Score:F2})");
                        return cmdData;
                    }
                }
                else
                {
                    UnityEngine.Debug.Log($"[SmartCommandParser] 匹配器未找到匹配: {rawText}");
                }
            }
            
            // 4. 调用 LLM（如果强制使用LLM，或者分数低于硬阈值）
            if (_llmAdapter != null && _promptBuilder != null)
            {
                if (_forceUseLLM || matchResult == null || matchResult.Score < _hardThreshold)
                {
                    string prompt = _promptBuilder.Build(cleaned, context);
                    string aiResponse = await _llmAdapter.SendRequestAsync(prompt);
                    
                    if (!string.IsNullOrEmpty(aiResponse))
                    {
                        var parsed = ParseAIResponse(aiResponse, cleaned);
                        if (parsed != null)
                        {
                            _cache.Set(cacheKey, parsed);
                            UnityEngine.Debug.Log($"[SmartCommandParser] ✅ LLM解析: {rawText} -> {parsed.commandID}");
                            return parsed;
                        }
                    }
                }
            }
            
            // 5. 如果 LLM 失败，但匹配器有结果（分数在硬阈值和软阈值之间），降级使用
            if (matchResult != null && matchResult.Score >= _hardThreshold)
            {
                var cmdData = CommandData.FromCommandDefinition(matchResult.Command, rawText, matchResult.Score * 0.8f, "CommandMatcher_Fallback");
                _cache.Set(cacheKey, cmdData);
                UnityEngine.Debug.Log($"[SmartCommandParser] ⚠️ 降级匹配: {rawText} -> {matchResult.Command.commandID} (score: {matchResult.Score:F2})");
                return cmdData;
            }
            
            // 6. 所有方法都失败
            UnityEngine.Debug.LogWarning($"[SmartCommandParser] ❌ 未找到匹配: {rawText}\n" +
                "可能的原因：\n" +
                "1. 命令注册表中没有对应的命令定义\n" +
                "2. 关键词不匹配（检查 CommandDefinitionSO 的 Keywords 字段）\n" +
                "3. LocalOnly 设置不正确（本地规则需要 localOnly = true）\n" +
                "4. LLM 服务未配置或未初始化");
            return null;
        }
        
        #endregion
        
        #region 私有辅助方法 - 解析处理
        
        /// <summary>
        /// 解析 AI 响应
        /// </summary>
        private CommandData ParseAIResponse(string aiResponse, string originalText)
        {
            if (string.IsNullOrEmpty(aiResponse))
            {
                UnityEngine.Debug.LogWarning($"[SmartCommandParser] AI响应为空，原始输入: {originalText}");
                return null;
            }
            
            string cleaned = aiResponse.Trim();
            
            // 处理 "None" 情况
            if (cleaned.Equals("None", System.StringComparison.OrdinalIgnoreCase) ||
                cleaned.Equals("无", System.StringComparison.OrdinalIgnoreCase) ||
                cleaned.Equals("NONE", System.StringComparison.OrdinalIgnoreCase))
            {
                UnityEngine.Debug.LogWarning($"[SmartCommandParser] AI返回None，原始输入: {originalText}，可能原因：1)输入不是有效命令 2)命令注册表中没有对应定义");
                return null;
            }
            
            // 移除可能的引号或多余字符
            cleaned = cleaned.Trim('"', '\'', '`', ' ', '\t', '\n', '\r');
            
            // 分割多个命令（用逗号分隔）
            string[] commandIDs = cleaned.Split(new[] { ',', '，' }, System.StringSplitOptions.RemoveEmptyEntries);
            
            // 只处理第一个命令（简化实现）
            if (commandIDs.Length > 0)
            {
                string cmdID = commandIDs[0].Trim();
                
                // 移除可能的类名后缀
                if (cmdID.EndsWith("Command", System.StringComparison.OrdinalIgnoreCase))
                {
                    cmdID = cmdID.Substring(0, cmdID.Length - "Command".Length);
                    UnityEngine.Debug.Log($"[SmartCommandParser] 移除类名后缀，修正命令ID: {cmdID}");
                }
                
                var cmdDef = _registry?.GetCommandByID(cmdID);
                
                if (cmdDef != null)
                {
                    UnityEngine.Debug.Log($"[SmartCommandParser] ✅ LLM解析成功: {originalText} -> {cmdID}");
                    return CommandData.FromCommandDefinition(cmdDef, originalText, 0.9f, "LLM");
                }
                else
                {
                    UnityEngine.Debug.LogWarning($"[SmartCommandParser] ⚠️ AI返回的命令ID '{cmdID}' 在注册表中不存在，原始输入: {originalText}\n" +
                        "可能原因：\n" +
                        "1. AI理解错误，返回了不存在的命令ID\n" +
                        "2. 命令注册表中缺少该命令定义\n" +
                        "3. 命令ID拼写错误");
                    
                    // 尝试模糊匹配（如果注册表中有相似的命令）
                    var allCommands = _registry?.GetAllCommands();
                    if (allCommands != null)
                    {
                        foreach (var cmd in allCommands)
                        {
                            if (cmd != null && cmd.commandID.Contains(cmdID, System.StringComparison.OrdinalIgnoreCase) ||
                                cmdID.Contains(cmd.commandID, System.StringComparison.OrdinalIgnoreCase))
                            {
                                UnityEngine.Debug.LogWarning($"[SmartCommandParser] 💡 找到相似命令: {cmd.commandID}，使用它作为备选");
                                return CommandData.FromCommandDefinition(cmd, originalText, 0.7f, "LLM_Fallback");
                            }
                        }
                    }
                }
            }
            
            UnityEngine.Debug.LogWarning($"[SmartCommandParser] ❌ 无法解析AI响应: {aiResponse}，原始输入: {originalText}");
            return null;
        }
        
        /// <summary>
        /// 清洗文本
        /// </summary>
        private string CleanText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            
            return text.Trim().ToLowerInvariant();
        }
        
        #endregion
        
        #region 私有辅助方法 - 模板和配置
        
        /// <summary>
        /// 获取默认系统模板
        /// </summary>
        private string GetDefaultSystemTemplate()
        {
            return @"你是一个拳击游戏的AI命令理解系统。

## 任务
将玩家的语音指令转换为标准的游戏命令ID（命令唯一标识符）。
**重要：由于语音识别可能存在误差，你需要理解用户的真实意图，即使识别文本有误也要正确解析。**

## 可用命令列表
{COMMAND_LIST}

{EXAMPLES}

## 输出要求
1. **如果输入包含多个命令，返回多个命令ID，用逗号分隔**（如：LeftHook,RightHook）
2. **如果只有一个命令，只返回单个命令ID**（如：LeftHook）
3. **如果输入不是对战相关的命令（如闲聊、无关信息），返回 ""None""
4. **只返回命令ID或 ""None""，不要返回其他内容**
5. **不要返回解释、说明或额外文字**
6. **不要返回类名后缀**（如不要返回 ""LeftHookCommand""，只返回 ""LeftHook""）
7. **如果无法确定是否为有效命令，返回 ""None""**
8. **优先使用标准命令ID**
9. **注意区分：LeftHook（左勾拳，横向）和 Uppercut（上勾拳，向上）是不同的命令**

## 关键原则
1. **根据拼音相似度和上下文，理解用户的真实意图**
2. **""防御""、""格挡""、""防御一下""都应该返回 Block**
3. **""左勾拳""必须返回 LeftHook，不是 Uppercut**
4. **如果输入明显是防御相关（如：防御、格挡、防守、防御一下），必须返回 Block**
5. **如果输入明显是攻击相关，根据方向判断：左→LeftHook，右→RightHook，上→Uppercut**

**关键原则：根据拼音相似度和上下文，理解用户的真实意图，而不是完全依赖识别文本的字面意思。**";
        }
        
        #endregion
        
        #region 缓存管理
        
        /// <summary>
        /// 清空缓存
        /// </summary>
        public void ClearCache()
        {
            _cache?.Clear();
            UnityEngine.Debug.Log("[SmartCommandParser] 缓存已清空");
        }
        
        /// <summary>
        /// 获取缓存统计信息
        /// </summary>
        public CommandCache.CacheStats GetCacheStats()
        {
            return _cache?.GetStats();
        }
        
        #endregion
    }
}

