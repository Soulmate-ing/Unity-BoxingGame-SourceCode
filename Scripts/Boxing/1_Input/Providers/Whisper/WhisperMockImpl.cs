using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace BoxingAI.Input.Providers.Whisper
{
    /// <summary>
    /// Mock 实现，用于自动化测试 / 本地开发
    /// - 通过配置返回预设文本或读取本地文本文件
    /// </summary>
    public class WhisperMockImpl : IWhisperProvider
    {
        public event Action<WhisperResult> OnPartialResult;
        public event Action<WhisperResult> OnFinalResult;
#pragma warning disable CS0067 // 事件在接口中定义，Mock实现中不需要触发错误事件
        public event Action<string> OnError;
#pragma warning restore CS0067
        public event Action<string> OnStatusChanged;
        
        private readonly string fixedText;
        private string _status = "Idle";
        
        public string Status => _status;
        
        public WhisperMockImpl(string text = "测试内容")
        {
            fixedText = text;
        }
        
        public Task InitAsync(CancellationToken ct = default)
        {
            _status = "MockReady";
            OnStatusChanged?.Invoke(_status);
            return Task.CompletedTask;
        }
        
        public Task<WhisperResult> TranscribeAsync(AudioClip clip, WhisperOptions options, CancellationToken ct = default)
        {
            var res = new WhisperResult
            {
                Text = fixedText,
                Confidence = 0.99f,
                DurationSec = clip != null ? clip.length : 0f,
                ProcessingMs = 10
            };
            
            OnFinalResult?.Invoke(res);
            return Task.FromResult(res);
        }
        
        public void StartStreaming(WhisperStreamOptions options = null)
        {
            _status = "MockStreaming";
            OnStatusChanged?.Invoke(_status);
            
            // emit partial then final after small delay
            Task.Run(async () =>
            {
                if (fixedText.Length > 0)
                {
                    int partialLength = Math.Min(2, fixedText.Length);
                    OnPartialResult?.Invoke(new WhisperResult 
                    { 
                        Text = fixedText.Substring(0, partialLength), 
                        IsPartial = true, 
                        Confidence = 0.8f 
                    });
                    
                    await Task.Delay(100);
                    
                    OnFinalResult?.Invoke(new WhisperResult 
                    { 
                        Text = fixedText, 
                        IsPartial = false, 
                        Confidence = 0.99f 
                    });
                }
            });
        }
        
        public void StopStreaming()
        {
            _status = "MockStopped";
            OnStatusChanged?.Invoke(_status);
        }
        
        public void Dispose() { }
    }
}

