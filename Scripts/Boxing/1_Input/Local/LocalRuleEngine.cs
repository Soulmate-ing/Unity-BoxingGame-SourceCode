using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using BoxingAI.Input.Data;

namespace BoxingAI.Input.Local
{
    /// <summary>
    /// 本地规则匹配引擎
    /// 
    /// 职责：
    /// - 快速基于完全/包含匹配的规则返回命令
    /// - 只做确定性判断，优先级最高
    /// 
    /// 输入/输出：
    /// - 输入：rawText
    /// - 输出：CommandID 或 null
    /// 
    /// 限制：
    /// - 只做确定性判断，优先级最高
    /// </summary>
    public class LocalRuleEngine
    {
        private CommandRegistrySO _registry;
        private Dictionary<string, string> _keywordMap = new Dictionary<string, string>();
        
        /// <summary>
        /// 初始化本地规则引擎
        /// </summary>
        public void Initialize(CommandRegistrySO registry)
        {
            _registry = registry;
            _keywordMap.Clear();
            
            if (registry == null)
            {
                return;
            }
            
            // 构建关键词索引
            foreach (var cmd in registry.GetAllCommands())
            {
                if (cmd == null) continue;
                
                // 索引本地规则命令的关键词
                if (cmd.localOnly)
                {
                    var keywords = cmd.GetKeywordsList();
                    foreach (var keyword in keywords)
                    {
                        string key = keyword.ToLowerInvariant();
                        if (!_keywordMap.ContainsKey(key))
                        {
                            _keywordMap[key] = cmd.commandID;
                        }
                    }
                }
            }
            
            Debug.Log($"[LocalRuleEngine] 初始化完成，索引了 {_keywordMap.Count} 个关键词");
        }
        
        /// <summary>
        /// 尝试匹配命令
        /// </summary>
        /// <param name="rawText">原始输入文本</param>
        /// <param name="commandID">输出：匹配到的命令ID</param>
        /// <returns>是否匹配成功</returns>
        public bool TryMatch(string rawText, out string commandID)
        {
            commandID = null;
            
            if (string.IsNullOrEmpty(rawText) || _registry == null)
            {
                return false;
            }
            
            string cleaned = CleanText(rawText);
            
            // 1. 直接ID匹配
            var directMatch = _registry.GetCommandByID(cleaned);
            if (directMatch != null)
            {
                commandID = directMatch.commandID;
                Debug.Log($"[LocalRuleEngine] ✅ 直接ID匹配: {cleaned} -> {commandID}");
                return true;
            }
            
            // 2. 关键词匹配
            foreach (var kvp in _keywordMap)
            {
                if (cleaned.Contains(kvp.Key))
                {
                    commandID = kvp.Value;
                    Debug.Log($"[LocalRuleEngine] ✅ 关键词匹配: {kvp.Key} -> {commandID}");
                    return true;
                }
            }
            
            // 3. 拼音匹配（简单实现）
            var localCommands = _registry.GetLocalOnlyCommands();
            foreach (var cmd in localCommands.OrderByDescending(c => c.priority))
            {
                var pinyinPatterns = cmd.GetPinyinPatternsList();
                foreach (var pattern in pinyinPatterns)
                {
                    if (cleaned.Contains(pattern.ToLowerInvariant()))
                    {
                        commandID = cmd.commandID;
                        Debug.Log($"[LocalRuleEngine] ✅ 拼音匹配: {pattern} -> {commandID}");
                        return true;
                    }
                }
            }
            
            return false;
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
    }
}

