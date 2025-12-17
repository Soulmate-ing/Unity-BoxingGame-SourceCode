namespace BoxingAI.Input.Providers.Whisper
{
    /// <summary>
    /// 流式识别（StartStreaming）参数
    /// </summary>
    public class WhisperStreamOptions
    {
        public string Language { get; set; } = "auto";
        public int SampleRate { get; set; } = 16000;
        public int ChunkSizeMs { get; set; } = 1000; // 每个 chunk 长度（ms）
        public int ChunkOverlapMs { get; set; } = 200;
        public bool EnableVAD { get; set; } = true;
        public float SilenceTimeoutSec { get; set; } = 0.8f; // 超过静默认定一句话结束
        public bool AllowPartialResultDebounce { get; set; } = true;
        public int PartialDebounceMs { get; set; } = 150;
    }
}

