using System;
using System.Collections.Generic;

namespace BoxingAI.Input.Providers.Whisper
{
    /// <summary>
    /// Whisper 识别结果结构
    /// </summary>
    public class WhisperResult
    {
        public string Text { get; set; } = string.Empty;
        
        /// <summary>置信度 0..1（若实现方支持）</summary>
        public float Confidence { get; set; } = 0f;
        
        public float DurationSec { get; set; } = 0f;
        
        public string Language { get; set; } = "auto";
        
        /// <summary>处理耗时（ms）</summary>
        public long ProcessingMs { get; set; } = 0;
        
        /// <summary>Word-level timestamps（可选）</summary>
        public Dictionary<string, float> WordTimestamps { get; set; }
        
        /// <summary>是否为流式 Partial 结果</summary>
        public bool IsPartial { get; set; } = false;
        
        public override string ToString() => $"[{Confidence:F2}] {Text}";
    }
}

