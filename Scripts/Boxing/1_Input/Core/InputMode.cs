namespace BoxingAI.Input.Core
{
    /// <summary>
    /// 输入模式枚举（新系统独立版本）
    /// 用于指定语音输入系统的输入源类型
    /// </summary>
    public enum InputMode
    {
        /// <summary>
        /// 键盘模拟输入（用于测试）
        /// </summary>
        KeyboardSimulation,
        
        /// <summary>
        /// 麦克风语音识别（实时语音输入）
        /// </summary>
        Microphone
    }
}

