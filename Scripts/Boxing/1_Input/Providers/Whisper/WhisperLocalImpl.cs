using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Whisper; // Whisper Unity 插件命名空间
using Whisper.Utils;
using PluginWhisperResult = Whisper.WhisperResult; // 类型别名，避免与我们的 WhisperResult 冲突

namespace BoxingAI.Input.Providers.Whisper
{
    /// <summary>
    /// 本地 Whisper 模型实现（使用 Whisper Unity 插件）
    /// - 负责模型加载 / GPU or CPU 调度
    /// - Streaming: 以 chunk 推送到本地模型进行流式识别
    /// </summary>
    public class WhisperLocalImpl : IWhisperProvider
    {
        private bool disposed = false;
        private bool isStreaming = false;
        private string _status = "Idle";
        private bool debug = false; // 调试日志开关
        
        // Whisper Unity 插件组件
        private WhisperManager whisperManager;
        private WhisperStream currentStream;
        private MicrophoneRecord microphoneRecord;
        
        // 流式识别配置
        private WhisperStreamOptions streamOptions;
        private int sampleRate = 16000;
        private int channels = 1;
        
        // 在类中添加一个标志位，标记是否正在停止
        private bool isStopping = false;
        
        // 用于去重：记录最近处理的 Final 结果，避免重复触发
        private string lastFinalText = "";
        private DateTime lastFinalTime = DateTime.MinValue;
        
        public event Action<WhisperResult> OnPartialResult;
        public event Action<WhisperResult> OnFinalResult;
        public event Action<string> OnError;
        public event Action<string> OnStatusChanged;
        
        public string Status => _status;
        
        /// <summary>
        /// 构造函数：自动查找场景中的 WhisperManager
        /// </summary>
        public WhisperLocalImpl()
        {
            whisperManager = UnityEngine.Object.FindObjectOfType<WhisperManager>();
            if (whisperManager == null)
            {
                UnityEngine.Debug.LogError("[WhisperLocalImpl] ❌ 未找到 WhisperManager 组件，请确保场景中有 WhisperManager");
            }
        }
        
        /// <summary>
        /// 构造函数：使用指定的 WhisperManager
        /// </summary>
        public WhisperLocalImpl(WhisperManager manager)
        {
            whisperManager = manager;
            if (whisperManager == null)
            {
                UnityEngine.Debug.LogError("[WhisperLocalImpl] ❌ WhisperManager 为 null");
            }
        }
        
        public async Task InitAsync(CancellationToken ct = default)
        {
            if (whisperManager == null)
            {
                OnError?.Invoke("WhisperManager 未找到");
                return;
            }
            
            try
            {
                OnStatusChanged?.Invoke("Initializing Local Model");
                _status = "Initializing";
                
                // 如果模型未加载，则初始化
                if (!whisperManager.IsLoaded && !whisperManager.IsLoading)
                {
                    await whisperManager.InitModel();
                }
                
                // 等待模型加载完成
                int maxWaitTime = 30000; // 最多等待30秒
                int waited = 0;
                while (whisperManager.IsLoading && waited < maxWaitTime)
                {
                    await Task.Delay(100, ct);
                    waited += 100;
                }
                
                if (!whisperManager.IsLoaded)
                {
                    OnError?.Invoke("模型加载超时或失败");
                    _status = "Error";
                    return;
                }
                
                _status = "Ready";
                OnStatusChanged?.Invoke("Ready");
                
                UnityEngine.Debug.Log("[WhisperLocalImpl] ✅ 本地模型初始化完成");
            }
            catch (Exception ex)
            {
                _status = "Error";
                OnError?.Invoke($"初始化失败: {ex.Message}");
                UnityEngine.Debug.LogError($"[WhisperLocalImpl] ❌ 初始化异常: {ex}");
            }
        }
        
        public async Task<WhisperResult> TranscribeAsync(AudioClip clip, WhisperOptions options, CancellationToken ct = default)
        {
            if (whisperManager == null || !whisperManager.IsLoaded)
            {
                OnError?.Invoke("模型未加载");
                return new WhisperResult { Text = "", Confidence = 0f, IsPartial = false };
            }
            
            var sw = Stopwatch.StartNew();
            try
            {
                // 调用 Whisper Unity 插件进行识别
                PluginWhisperResult pluginResult = await whisperManager.GetTextAsync(clip);
                
                sw.Stop();
                
                if (pluginResult == null || string.IsNullOrEmpty(pluginResult.Result))
                {
                    return new WhisperResult { Text = "", Confidence = 0f, IsPartial = false };
                }
                
                // 转换为我们的 WhisperResult
                var result = new WhisperResult
                {
                    Text = pluginResult.Result,
                    Confidence = 0.9f, // Whisper Unity 插件不直接提供置信度，使用默认值
                    DurationSec = clip != null ? clip.length : 0f,
                    ProcessingMs = sw.ElapsedMilliseconds,
                    Language = pluginResult.Language ?? "auto",
                    IsPartial = false
                };
                
                OnFinalResult?.Invoke(result);
                return result;
            }
            catch (Exception ex)
            {
                sw.Stop();
                OnError?.Invoke($"识别失败: {ex.Message}");
                UnityEngine.Debug.LogError($"[WhisperLocalImpl] ❌ 识别异常: {ex}");
                return new WhisperResult { Text = "", Confidence = 0f, IsPartial = false };
            }
        }
        
        public void StartStreaming(WhisperStreamOptions options = null)
        {
            if (isStreaming)
            {
                UnityEngine.Debug.LogWarning("[WhisperLocalImpl] ⚠️ 流式识别已在进行中");
                return;
            }
            
            if (whisperManager == null || !whisperManager.IsLoaded)
            {
                OnError?.Invoke("模型未加载，无法开始流式识别");
                return;
            }
            
            try
            {
                streamOptions = options ?? new WhisperStreamOptions();
                sampleRate = streamOptions.SampleRate;
                channels = 1; // 麦克风通常是单声道
                
                // 创建流式识别（异步）
                _ = CreateAndStartStreamAsync();
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"启动流式识别失败: {ex.Message}");
                UnityEngine.Debug.LogError($"[WhisperLocalImpl] ❌ 启动流式识别异常: {ex}");
            }
        }
        
        private async Task CreateAndStartStreamAsync()
        {
            try
            {
                // 如果已经有流在运行，先停止它
                if (currentStream != null && isStreaming)
                {
                    UnityEngine.Debug.LogWarning("[WhisperLocalImpl] ⚠️ 检测到已有流在运行，先停止旧流");
                    StopStreaming();
                    // 等待一小段时间确保旧流停止
                    await Task.Delay(100);
                }
                
                _status = "CreatingStream";
                OnStatusChanged?.Invoke(_status);
                
                // 确保有 MicrophoneRecord 组件（用于自动捕获麦克风音频）
                if (microphoneRecord == null)
                {
                    // 尝试查找场景中的 MicrophoneRecord
                    microphoneRecord = UnityEngine.Object.FindObjectOfType<MicrophoneRecord>();
                    
                    // 如果没有，在 WhisperManager 的 GameObject 上创建一个
                    if (microphoneRecord == null && whisperManager != null)
                    {
                        microphoneRecord = whisperManager.gameObject.AddComponent<MicrophoneRecord>();
                        if (debug)
                            UnityEngine.Debug.Log("[WhisperLocalImpl] ✅ 自动创建 MicrophoneRecord 组件");
                    }
                }
                
                // 创建流：如果有 MicrophoneRecord，使用它；否则使用频率/通道数版本
                if (microphoneRecord != null)
                {
                    // 使用 MicrophoneRecord 版本（自动捕获麦克风）
                    currentStream = await whisperManager.CreateStream(microphoneRecord);
                    
                    if (debug)
                        UnityEngine.Debug.Log("[WhisperLocalImpl] ✅ 使用 MicrophoneRecord 创建流（自动捕获麦克风）");
                }
                else
                {
                    // 回退到手动版本（需要手动添加音频数据）
                    currentStream = await whisperManager.CreateStream(sampleRate, channels);
                    
                    if (debug)
                        UnityEngine.Debug.LogWarning("[WhisperLocalImpl] ⚠️ 未找到 MicrophoneRecord，使用手动模式（需要手动添加音频数据）");
                }
                
                if (currentStream == null)
                {
                    OnError?.Invoke("创建流失败");
                    _status = "Error";
                    return;
                }
                
                // 订阅流事件（确保没有重复订阅）
                currentStream.OnResultUpdated -= HandleStreamResultUpdated; // 先取消，避免重复
                currentStream.OnSegmentUpdated -= HandleStreamSegmentUpdated;
                currentStream.OnSegmentFinished -= HandleStreamSegmentFinished;
                currentStream.OnStreamFinished -= HandleStreamFinished;
                
                currentStream.OnResultUpdated += HandleStreamResultUpdated;
                currentStream.OnSegmentUpdated += HandleStreamSegmentUpdated;
                currentStream.OnSegmentFinished += HandleStreamSegmentFinished;
                currentStream.OnStreamFinished += HandleStreamFinished;
                
                // 如果使用 MicrophoneRecord，需要先启动录音
                if (microphoneRecord != null)
                {
                    // 确保麦克风已启动
                    if (!microphoneRecord.IsRecording)
                    {
                        microphoneRecord.StartRecord();
                        if (debug)
                            UnityEngine.Debug.Log("[WhisperLocalImpl] 🎤 启动麦克风录音");
                    }
                }
                
                // 开始流式识别
                currentStream.StartStream();
                isStreaming = true;
                _status = "Streaming";
                OnStatusChanged?.Invoke(_status);
                
                UnityEngine.Debug.Log("[WhisperLocalImpl] ✅ 流式识别已启动");
            }
            catch (Exception ex)
            {
                _status = "Error";
                OnError?.Invoke($"创建流失败: {ex.Message}");
                UnityEngine.Debug.LogError($"[WhisperLocalImpl] ❌ 创建流异常: {ex}");
                
                // 清理状态
                if (currentStream != null)
                {
                    currentStream = null;
                }
                isStreaming = false;
            }
        }
        
        private void HandleStreamResultUpdated(string updatedResult)
        {
            // 这是完整的流式结果（从开始到现在的所有文本）
            // 可以作为 Partial 结果发送
            if (!string.IsNullOrEmpty(updatedResult))
            {
                var partialResult = new WhisperResult
                {
                    Text = updatedResult,
                    Confidence = 0.85f,
                    IsPartial = true
                };
                OnPartialResult?.Invoke(partialResult);
            }
        }
        
        private void HandleStreamSegmentUpdated(PluginWhisperResult segment)
        {
            // 当前段更新（Partial）
            // 注意：这里的 PluginWhisperResult 是插件的 Whisper.WhisperResult 类型
            if (segment != null && !string.IsNullOrEmpty(segment.Result))
            {
                var partialResult = new WhisperResult
                {
                    Text = segment.Result,
                    Confidence = 0.85f,
                    IsPartial = true,
                    Language = segment.Language ?? "auto"
                };
                OnPartialResult?.Invoke(partialResult);
            }
        }
        
        private void HandleStreamSegmentFinished(PluginWhisperResult segment)
        {
            // 当前段完成（Final）
            // 注意：这里的 PluginWhisperResult 是插件的 Whisper.WhisperResult 类型
            if (segment != null && !string.IsNullOrEmpty(segment.Result))
            {
                // 去重：如果和最近的结果相同且时间很近（500ms内），跳过
                var now = DateTime.Now;
                if (segment.Result == lastFinalText && (now - lastFinalTime).TotalMilliseconds < 500)
                {
                    if (debug)
                        UnityEngine.Debug.Log($"[WhisperLocalImpl] ⏭️ 跳过重复的 Final 结果: \"{segment.Result}\"");
                    return;
                }
                
                lastFinalText = segment.Result;
                lastFinalTime = now;
                
                var finalResult = new WhisperResult
                {
                    Text = segment.Result,
                    Confidence = 0.9f,
                    IsPartial = false,
                    Language = segment.Language ?? "auto"
                };
                OnFinalResult?.Invoke(finalResult);
            }
        }
        
        private void HandleStreamFinished(string finalResult)
        {
            // 整个流完成
            // 注意：如果 HandleStreamSegmentFinished 已经处理过相同的结果，这里就不重复触发了
            if (!string.IsNullOrEmpty(finalResult))
            {
                // 去重：如果和最近的结果相同且时间很近（500ms内），跳过
                var now = DateTime.Now;
                if (finalResult == lastFinalText && (now - lastFinalTime).TotalMilliseconds < 500)
                {
                    if (debug)
                        UnityEngine.Debug.Log($"[WhisperLocalImpl] ⏭️ HandleStreamFinished 跳过重复结果: \"{finalResult}\"");
                }
                else
                {
                    lastFinalText = finalResult;
                    lastFinalTime = now;
                    
                    var result = new WhisperResult
                    {
                        Text = finalResult,
                        Confidence = 0.9f,
                        IsPartial = false
                    };
                    OnFinalResult?.Invoke(result);
                }
            }
            
            // 流已完成，清理引用
            ForceCleanupStream();
            
            UnityEngine.Debug.Log("[WhisperLocalImpl] ✅ 流式识别已完全停止并清理");
        }
        
        public void StopStreaming()
        {
            if (!isStreaming) return;
            
            try
            {
                // 标记正在停止，但不立即取消订阅
                isStopping = true;
                isStreaming = false;
                _status = "Stopping";
                OnStatusChanged?.Invoke(_status);
                
                // 停止麦克风录音（如果使用）
                if (microphoneRecord != null && microphoneRecord.IsRecording)
                {
                    microphoneRecord.StopRecord();
                    if (debug)
                        UnityEngine.Debug.Log("[WhisperLocalImpl] 🛑 停止麦克风录音");
                }
                
                // 关键修改：不要立即取消订阅事件，让识别完成后再清理
                // 只调用 StopStream()，让流自然结束，事件会在 HandleStreamFinished 中清理
                if (currentStream != null)
                {
                    // 调用 StopStream()，但保留事件订阅，等待识别完成
                    currentStream.StopStream();
                    UnityEngine.Debug.Log("[WhisperLocalImpl] 🛑 正在停止流式识别（等待识别完成）...");
                    
                    // 设置一个超时，如果识别太久没完成，强制清理
                    // 使用 MainThreadDispatcher 启动协程（因为此类不是 MonoBehaviour）
                    MainThreadDispatcher.StartOnMainThreadCoroutine(ForceCleanupAfterTimeout());
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"停止流式识别失败: {ex.Message}");
                UnityEngine.Debug.LogError($"[WhisperLocalImpl] ❌ 停止流式识别异常: {ex}");
            }
        }

        // 添加超时清理协程
        private System.Collections.IEnumerator ForceCleanupAfterTimeout()
        {
            yield return new WaitForSeconds(5f); // 等待5秒
            
            // 如果还在停止状态且流还存在，强制清理
            if (isStopping && currentStream != null)
            {
                UnityEngine.Debug.LogWarning("[WhisperLocalImpl] ⚠️ 识别超时，强制清理流");
                ForceCleanupStream();
            }
        }

        // 添加强制清理方法
        private void ForceCleanupStream()
        {
            if (currentStream != null)
            {
                currentStream.OnResultUpdated -= HandleStreamResultUpdated;
                currentStream.OnSegmentUpdated -= HandleStreamSegmentUpdated;
                currentStream.OnSegmentFinished -= HandleStreamSegmentFinished;
                currentStream.OnStreamFinished -= HandleStreamFinished;
                currentStream = null;
            }
            isStopping = false;
            isStreaming = false;
            _status = "Stopped";
            OnStatusChanged?.Invoke(_status);
        }
        
        public void Dispose()
        {
            if (disposed) return;
            
            StopStreaming();
            disposed = true;
            
            // 注意：不销毁 WhisperManager，因为它可能被其他组件使用
        }
    }
}

