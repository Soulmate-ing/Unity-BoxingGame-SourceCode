using System.Collections.Generic;
using BoxingAI.Input.Data;

namespace BoxingAI.Input.LLM
{
    /// <summary>
    /// 提示词构建器
    /// 
    /// 职责：
    /// - 动态构建系统提示词
    /// 
    /// 输入/输出：
    /// - 输入：systemTemplate, CommandRegistrySO, playerInput, context
    /// - 输出：finalSystemPrompt
    /// </summary>
    public class PromptBuilder
    {
        private string _systemTemplate;
        private CommandRegistrySO _registry;
        
        public PromptBuilder(string template, CommandRegistrySO registry)
        {
            _systemTemplate = template;
            _registry = registry;
        }
        
        /// <summary>
        /// 构建系统提示词
        /// </summary>
        /// <param name="playerInput">玩家输入</param>
        /// <param name="context">上下文信息（可选）</param>
        /// <returns>完整的系统提示词</returns>
        public string Build(string playerInput, Dictionary<string, string> context = null)
        {
            if (_registry == null)
            {
                return GetDefaultPrompt(playerInput);
            }
            
            // 生成命令列表
            string cmdList = _registry.GeneratePromptList();
            
            // 生成示例列表
            string examples = _registry.GenerateExamples(5);
            
            // 替换模板中的占位符
            string prompt = _systemTemplate;
            if (prompt.Contains("{COMMAND_LIST}"))
            {
                prompt = prompt.Replace("{COMMAND_LIST}", cmdList);
            }
            if (prompt.Contains("{EXAMPLES}"))
            {
                prompt = prompt.Replace("{EXAMPLES}", examples);
            }
            
            // 添加玩家输入（更明确的格式）
            prompt += $"\n\n## 当前玩家输入\n玩家说：\"{playerInput}\"\n\n请根据上述命令列表，理解玩家的真实意图，返回对应的命令ID。\n\n返回命令ID：";
            
            // 添加上下文信息（如果有）
            if (context != null && context.Count > 0)
            {
                prompt += "\n\n## 上下文信息\n";
                foreach (var kvp in context)
                {
                    prompt += $"- {kvp.Key}: {kvp.Value}\n";
                }
            }
            
            return prompt;
        }
        
        /// <summary>
        /// 获取默认提示词（当注册表未配置时使用）
        /// </summary>
        private string GetDefaultPrompt(string playerInput)
        {
            return $@"你是一个拳击游戏的AI命令理解系统。

## 任务
将玩家的语音指令转换为标准的游戏命令ID。

## 输出要求
只返回命令ID，多个命令用逗号分隔。如果无法确定，返回 ""None""。

## 当前玩家输入
""{playerInput}""

返回命令ID：";
        }
        
        /// <summary>
        /// 设置系统模板
        /// </summary>
        public void SetTemplate(string template)
        {
            _systemTemplate = template;
        }
        
        /// <summary>
        /// 设置命令注册表
        /// </summary>
        public void SetRegistry(CommandRegistrySO registry)
        {
            _registry = registry;
        }
    }
}

