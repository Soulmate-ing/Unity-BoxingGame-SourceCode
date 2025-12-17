using System;
using System.Collections.Generic;

namespace BoxingAI.Input.Data
{
    /// <summary>
    /// 命令数据（解析结果）
    /// 
    /// 职责：
    /// - 存储解析后的命令信息
    /// 
    /// 输入/输出：
    /// - 输入：LocalRuleEngine / CommandMatcher / SmartCommandParser 的解析结果
    /// - 输出：传递给游戏逻辑层执行命令
    /// </summary>
    [Serializable]
    public class CommandData
    {
        /// <summary>命令ID（对应 CommandDefinitionSO.commandID）</summary>
        public string commandID;
        
        /// <summary>命令类型（通常等于 commandID）</summary>
        public string commandType;
        
        /// <summary>命令参数（如强度、速度等，键值对形式）</summary>
        public Dictionary<string, float> parameters;
        
        /// <summary>置信度（0.0-1.0），表示解析结果的信心</summary>
        public float confidence;
        
        /// <summary>原始文本（玩家输入的原始指令）</summary>
        public string originalText;
        
        /// <summary>解析原因/说明（AI 解释为什么这样解析）</summary>
        public string reasoning;
        
        /// <summary>匹配方式（LocalRule / SmartParser / AI）</summary>
        public string matchMethod;
        
        /// <summary>
        /// 默认构造函数
        /// </summary>
        public CommandData()
        {
            parameters = new Dictionary<string, float>();
            confidence = 0.5f;
        }
        
        /// <summary>
        /// 带参数的构造函数
        /// </summary>
        public CommandData(string commandID, float confidence = 0.8f, string originalText = null, string reasoning = null, string matchMethod = "Unknown")
        {
            this.commandID = commandID;
            this.commandType = commandID; 
            this.confidence = confidence;
            this.originalText = originalText;
            this.reasoning = reasoning;
            this.matchMethod = matchMethod;
            this.parameters = new Dictionary<string, float>();
        }
        
        /// <summary>
        /// 从 CommandDefinitionSO 创建 CommandData
        /// </summary>
        public static CommandData FromCommandDefinition(CommandDefinitionSO cmd, string originalText = null, float confidence = 1.0f, string matchMethod = "LocalRule")
        {
            if (cmd == null)
            {
                return null;
            }
            
            return new CommandData(cmd.commandID, confidence, originalText, $"匹配到命令: {cmd.descriptionForAI}", matchMethod);
        }
        
        /// <summary>
        /// 添加参数
        /// </summary>
        public void AddParameter(string key, float value)
        {
            if (parameters == null)
            {
                parameters = new Dictionary<string, float>();
            }
            parameters[key] = value;
        }
        
        /// <summary>
        /// 获取参数值（如果不存在则返回默认值）
        /// </summary>
        public float GetParameter(string key, float defaultValue = 0f)
        {
            if (parameters != null && parameters.ContainsKey(key))
            {
                return parameters[key];
            }
            return defaultValue;
        }
        
        public override string ToString()
        {
            return $"CommandData(ID={commandID}, confidence={confidence:F2}, method={matchMethod}, params={parameters?.Count ?? 0})";
        }
    }
}

