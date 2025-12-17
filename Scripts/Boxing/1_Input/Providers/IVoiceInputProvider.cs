using System;

namespace BoxingAI.Input.Providers
{
    /// <summary>
    /// 统一语音输入接口
    /// 所有语音输入模块（KeyboardInputSimulator、WhisperMicrophoneProvider等）均实现此接口
    /// </summary>
    public interface IVoiceInputProvider
    {
        /// <summary>
        /// 语音识别完成事件
        /// 参数：识别文本
        /// </summary>
        event Action<string> OnVoiceRecognized;
        
        /// <summary>
        /// 开始监听语音输入
        /// </summary>
        void StartListening();
        
        /// <summary>
        /// 停止监听语音输入
        /// </summary>
        void StopListening();
        
        /// <summary>
        /// 是否正在监听
        /// </summary>
        bool IsListening { get; }
    }
}

