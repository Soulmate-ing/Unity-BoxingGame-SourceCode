using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace BoxingAI.Input.Data
{
    /// <summary>
    /// 命令定义 ScriptableObject
    /// 
    /// 职责：
    /// - 存储命令信息，支持本地规则与 AI 分析共用
    /// - 单表驱动，避免硬编码命令
    /// 
    /// 输入/输出：
    /// - 输入：Excel/CSV 导入数据
    /// - 输出：本地规则查询 / AI 解析
    /// </summary>
    [CreateAssetMenu(fileName = "CommandDefinition", menuName = "BoxingAI/Command Definition")]
    public class CommandDefinitionSO : ScriptableObject
    {
        [Header("基础信息")]
        [Tooltip("唯一命令标识（如：LeftHook, RightHook, Block）")]
        public string commandID;
        
        [Tooltip("AI 描述（用于构建 Prompt，说明命令的用途和含义）")]
        [TextArea(2, 5)]
        public string descriptionForAI;
        
        [Header("本地匹配规则")]
        [Tooltip("关键词列表（用 | 分隔，如：左勾拳|左拳|left hook）")]
        public string keywords;
        
        [Tooltip("拼音/谐音匹配模式（用 | 分隔，如：zuogouquan|zuoquan）")]
        public string pinyinPatterns;
        
        [Tooltip("本地规则优先级（0-100，数值越高优先级越高，优先匹配）")]
        [Range(0, 100)]
        public int priority = 50;
        
        [Tooltip("是否只用于本地匹配（true=不发送给远程AI，false=可发送给AI）")]
        public bool localOnly = false;
        
        [Header("命令参数（可选）")]
        [Tooltip("命令参数说明（用于AI理解命令的参数需求）")]
        [TextArea(1, 3)]
        public string parameterDescription;
        
        [Header("示例文本（可选）")]
        [Tooltip("用于AI提示词的示例文本（用 | 分隔，如：左勾拳|打左勾拳|左拳攻击）。如果为空，则从 Keywords 自动生成")]
        public string examples;
        
        /// <summary>
        /// 获取关键词列表（分割 keywords 字符串）
        /// </summary>
        public List<string> GetKeywordsList()
        {
            List<string> result = new List<string>();
            if (!string.IsNullOrEmpty(keywords))
            {
                string[] parts = keywords.Split('|');
                foreach (string part in parts)
                {
                    string trimmed = part.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        result.Add(trimmed);
                    }
                }
            }
            return result;
        }
        
        /// <summary>
        /// 获取拼音模式列表（分割 pinyinPatterns 字符串）
        /// </summary>
        public List<string> GetPinyinPatternsList()
        {
            List<string> result = new List<string>();
            if (!string.IsNullOrEmpty(pinyinPatterns))
            {
                string[] parts = pinyinPatterns.Split('|');
                foreach (string part in parts)
                {
                    string trimmed = part.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        result.Add(trimmed);
                    }
                }
            }
            return result;
        }
        
        /// <summary>
        /// 获取示例列表（分割 examples 字符串，如果没有则从 keywords 生成）
        /// </summary>
        public List<string> GetExamplesList()
        {
            List<string> result = new List<string>();
            
            // 优先使用 Examples 字段
            if (!string.IsNullOrEmpty(examples))
            {
                string[] parts = examples.Split('|');
                foreach (string part in parts)
                {
                    string trimmed = part.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        result.Add(trimmed);
                    }
                }
            }
            
            // 如果 Examples 为空，则从 Keywords 生成（取前3个）
            if (result.Count == 0)
            {
                var keywords = GetKeywordsList();
                result = keywords.Take(3).ToList();
            }
            
            return result;
        }
        
        /// <summary>
        /// 验证命令定义是否有效
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrEmpty(commandID) && 
                   !string.IsNullOrEmpty(descriptionForAI);
        }
        
        public override string ToString()
        {
            return $"CommandDefinitionSO(ID={commandID}, Priority={priority}, LocalOnly={localOnly})";
        }
    }
}

