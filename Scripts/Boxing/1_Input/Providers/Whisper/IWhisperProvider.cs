using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace BoxingAI.Input.Providers.Whisper
{
    /// <summary>
    /// Whisper Provider 抽象接口：负责 Audio -> Text 的职责
    /// </summary>
    public interface IWhisperProvider : IDisposable
    {
        /// <summary>初始化资源（模型、网络连接等）。必须是异步的。</summary>
        Task InitAsync(CancellationToken ct = default);
        
        /// <summary>
        /// 将一个 AudioClip 做一次完整识别（一次性 / 非流式）。
        /// 返回最终识别结果（Final）。
        /// </summary>
        Task<WhisperResult> TranscribeAsync(AudioClip clip, WhisperOptions options, CancellationToken ct = default);
        
        /// <summary>
        /// 开始流式识别（实时），以事件回传 Partial/Final 结果。
        /// StartStreaming 可以被多次 Start/Stop。
        /// </summary>
        void StartStreaming(WhisperStreamOptions options = null);
        
        /// <summary>停止流式识别（Graceful stop）。</summary>
        void StopStreaming();
        
        /// <summary>当前统计/状态信息。</summary>
        string Status { get; }
        
        /// <summary>事件：部分识别（partial）回调（低延迟），适用于 UI 预览。</summary>
        event Action<WhisperResult> OnPartialResult;
        
        /// <summary>事件：最终识别回调（final），适合进入 SmartCommandParser。</summary>
        event Action<WhisperResult> OnFinalResult;
        
        /// <summary>事件：错误信息回调（连接、模型、超时等）。</summary>
        event Action<string> OnError;
        
        /// <summary>事件：状态变化（Init, Ready, Streaming, Stopped 等）。</summary>
        event Action<string> OnStatusChanged;
    }
}

