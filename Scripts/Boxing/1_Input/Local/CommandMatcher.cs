using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using BoxingAI.Input.Data;

namespace BoxingAI.Input.Local
{
    /// <summary>
    /// 命令匹配器
    /// 
    /// 职责：
    /// - 查表 + 拼音相似度 + 模糊匹配
    /// - 计算匹配分数
    /// 
    /// 输入/输出：
    /// - 输入：rawText, CommandRegistrySO
    /// - 输出：MatchResult (CommandDefinitionSO + score) 或 null
    /// 
    /// 限制：
    /// - 计算量相对较高
    /// </summary>
    public class CommandMatcher
    {
        private CommandRegistrySO _registry;
        
        public CommandMatcher(CommandRegistrySO registry)
        {
            _registry = registry;
        }
        
        /// <summary>
        /// 查找最佳匹配
        /// </summary>
        /// <param name="rawText">原始输入文本</param>
        /// <returns>匹配结果（包含命令定义和分数）</returns>
        public MatchResult FindBestMatch(string rawText)
        {
            if (string.IsNullOrEmpty(rawText) || _registry == null)
            {
                return null;
            }
            
            string cleaned = CleanText(rawText);
            var allCommands = _registry.GetAllCommands();
            
            List<MatchResult> results = new List<MatchResult>();
            
            foreach (var cmd in allCommands)
            {
                if (cmd == null) continue;
                
                float score = CalculateMatchScore(cmd, cleaned);
                if (score > 0)
                {
                    results.Add(new MatchResult
                    {
                        Command = cmd,
                        Score = score
                    });
                }
            }
            
            if (results.Count == 0)
            {
                return null;
            }
            
            // 按分数和优先级排序
            var bestMatch = results
                .OrderByDescending(r => r.Score)
                .ThenByDescending(r => r.Command.priority)
                .First();
            
            return bestMatch;
        }
        
        /// <summary>
        /// 计算匹配分数（0.0-1.0）
        /// </summary>
        private float CalculateMatchScore(CommandDefinitionSO cmd, string input)
        {
            float score = 0f;
            float maxScore = 0f;
            
            // 1. 关键词匹配（权重：0.6）
            var keywords = cmd.GetKeywordsList();
            float keywordWeight = 0.6f;
            maxScore += keywordWeight;
            
            foreach (var keyword in keywords)
            {
                string lowerKeyword = keyword.ToLowerInvariant();
                if (input.Contains(lowerKeyword))
                {
                    // 完全匹配得分更高
                    if (input.Equals(lowerKeyword))
                    {
                        score += keywordWeight;
                    }
                    else
                    {
                        score += keywordWeight * 0.7f; // 部分匹配
                    }
                    break;
                }
            }
            
            // 2. 拼音匹配（权重：0.3）
            var pinyinPatterns = cmd.GetPinyinPatternsList();
            float pinyinWeight = 0.3f;
            maxScore += pinyinWeight;
            
            foreach (var pattern in pinyinPatterns)
            {
                if (input.Contains(pattern.ToLowerInvariant()))
                {
                    score += pinyinWeight;
                    break;
                }
            }
            
            // 3. 描述匹配（权重：0.1，简单实现）
            float descWeight = 0.1f;
            maxScore += descWeight;
            if (!string.IsNullOrEmpty(cmd.descriptionForAI))
            {
                string descPrefix = cmd.descriptionForAI.Substring(0, Mathf.Min(5, cmd.descriptionForAI.Length)).ToLowerInvariant();
                if (input.Contains(descPrefix))
                {
                    score += descWeight * 0.5f;
                }
            }
            
            // 归一化分数
            if (maxScore > 0)
            {
                score = score / maxScore;
            }
            
            return score;
        }
        
        /// <summary>
        /// 计算拼音相似度（TODO: 实现更复杂的拼音相似度算法）
        /// </summary>
        private float PinyinSimilarity(string text, string pattern)
        {
            // TODO: 转拼音并计算 LCS/n-gram 相似度
            // 当前简单实现：包含匹配
            if (text.Contains(pattern) || pattern.Contains(text))
            {
                return 0.5f;
            }
            return 0f;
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
    
    /// <summary>
    /// 匹配结果
    /// </summary>
    public class MatchResult
    {
        public CommandDefinitionSO Command;
        public float Score;
    }
}

