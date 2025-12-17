namespace BoxingAI.Input.Providers.Whisper
{
    /// <summary>
    /// 一次性转写/短片段识别时使用的选项
    /// </summary>
    public class WhisperOptions
    {
        public string Language { get; set; } = "auto";
        public bool EnableNoiseSuppression { get; set; } = true;
        public bool EnableVAD { get; set; } = true;
        public float SilenceThreshold { get; set; } = 0.35f; // e.g. rms threshold
        public float MaxDurationSec { get; set; } = 30f;
        public bool ReturnWordTimestamps { get; set; } = false;
    }
}

