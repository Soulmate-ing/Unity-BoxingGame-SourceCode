using UnityEngine;
using BoxingAI.Input.Providers;
using BoxingAI.Input.AI;
using BoxingAI.Input.Mapping;

namespace BoxingAI.Input.Core
{
    /// <summary>
    /// 输入系统初始化器
    /// 
    /// 职责：
    /// - 初始化输入系统的所有组件
    /// - 管理组件的创建和配置
    /// - 与 VoiceInputSystemManager 解耦，专注于初始化逻辑
    /// </summary>
    public class InputSystemInitializer
    {
        /// <summary>
        /// 初始化输入提供者
        /// </summary>
        public static void InitializeProviders(GameObject target, 
            out KeyboardInputSimulator keyboardSimulator,
            out WhisperMicrophoneProvider whisperProvider)
        {
            // 初始化键盘模拟输入
            keyboardSimulator = target.GetComponent<KeyboardInputSimulator>();
            if (keyboardSimulator == null)
            {
                keyboardSimulator = target.AddComponent<KeyboardInputSimulator>();
            }
            
            // 初始化 Whisper 语音识别
            whisperProvider = target.GetComponent<WhisperMicrophoneProvider>();
            if (whisperProvider == null)
            {
                whisperProvider = target.AddComponent<WhisperMicrophoneProvider>();
            }
        }
        
        /// <summary>
        /// 初始化 AI 管理器
        /// </summary>
        public static AIManager InitializeAIManager(GameObject target)
        {
            AIManager aiManager = target.GetComponent<AIManager>();
            if (aiManager == null)
            {
                aiManager = target.AddComponent<AIManager>();
            }
            return aiManager;
        }
        
        /// <summary>
        /// 初始化命令工厂
        /// </summary>
        public static CommandFactory InitializeCommandFactory(GameObject target)
        {
            CommandFactory commandFactory = target.GetComponent<CommandFactory>();
            if (commandFactory == null)
            {
                commandFactory = target.AddComponent<CommandFactory>();
            }
            return commandFactory;
        }
    }
}

