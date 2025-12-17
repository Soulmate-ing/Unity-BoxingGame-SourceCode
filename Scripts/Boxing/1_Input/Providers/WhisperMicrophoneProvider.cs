using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BoxingAI.Input.Providers.Whisper;

namespace BoxingAI.Input.Providers
{
    /// <summary>
    /// Whisper 语音识别提供者（新架构）
    /// 
    /// 功能：
    /// 1. 实时语音识别，停顿后输出完整句子
    /// 2. 支持流式识别（Partial + Final 结果）
    /// 3. 可切换本地/远程/Mock 实现
    /// 
    /// 适配新系统：
    /// - 实现 IVoiceInputProvider 接口
    /// - 使用 IWhisperProvider 进行实际识别
    /// - 支持 Whisper Unity 插件或自定义实现
    /// </summary>
    public class WhisperMicrophoneProvider : MonoBehaviour, IVoiceInputProvider
    {
        [Header("Whisper 实现选择")]
        [Tooltip("Whisper 实现类型")]
        [SerializeField] private WhisperImplType implType = WhisperImplType.Mock;
        
        //[Tooltip("是否使用稳定版本（WhisperLocalImplStable，线程安全）")]
        //[SerializeField] private bool useStableVersion = false;
        
        [Header("识别设置")]
        [Tooltip("停顿时间（秒）：如果在此时间内没有新的识别结果，将输出当前句子（建议1.5-2秒）")]
        [SerializeField] private float silenceTimeout = 1.5f;
        
        // TODO: 最长录音时间功能（暂未实现）
        // 使用场景：当需要限制单次录音的最大时长时启用
        // 实现时机：在 CheckSilenceTimeout 协程中实现超时检测逻辑
        // [Tooltip("最长录音时间（秒），0表示无限制")]
        // [SerializeField] private float maxRecordingTime = 0f;
        
        [Header("Mock 测试设置（仅当 implType = Mock 时有效）")]
        [Tooltip("Mock 模式返回的测试文本")]
        [SerializeField] private string mockText = "测试文本";

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool debug = false;

        /// <summary>
        /// 语音识别完成事件（输出完整句子）
        /// </summary>
        public event Action<string> OnVoiceRecognized;

        /// <summary>
        /// 实时识别结果更新事件（用于UI显示）
        /// </summary>
        public event Action<string> OnPartialResultUpdated;

        /// <summary>
        /// 是否正在监听
        /// </summary>
        public bool IsListening => isListening;
        
        /// <summary>
        /// 是否已初始化（用于外部检查初始化状态）
        /// </summary>
        public bool IsInitialized => isInitialized;

        private bool isListening = false;
        private IWhisperProvider whisperProvider;
        private Coroutine silenceCheckCoroutine;
        private string currentPartialText = "";
        private DateTime lastPartialUpdateTime;
        private bool isInitialized = false;
        private bool isInitializing = false; // 标记是否正在初始化
        private Coroutine waitForInitCoroutine; // 等待初始化的协程
        
        // 主线程队列：用于处理来自后台线程的事件回调
        private readonly Queue<Action> mainThreadActions = new Queue<Action>();
        private readonly object queueLock = new object();
        
        // 去重：记录最近处理的 Final 结果，避免重复触发
        private string lastFinalText = "";
        private DateTime lastFinalTime = DateTime.MinValue;
        
        /// <summary>
        /// Whisper 实现类型
        /// </summary>
        public enum WhisperImplType
        {
            Mock,      // Mock 实现（测试用）
            Local,     // 本地模型（需要 Whisper Unity 插件）
            // TODO: Remote 和 Hybrid 实现（暂未实现）
            // 使用场景：当需要云端识别或混合识别时启用
            // 实现时机：需要配置远程服务器地址和认证信息时
            // Remote,    // 远程 API（需要配置服务器地址）
            // Hybrid     // 混合模式（本地优先，远程回退）
        }

        void Start()
        {
            InitializeWhisperProvider();
        }
        
        void Update()
        {
            // 在主线程中处理来自后台线程的事件回调
            ProcessMainThreadQueue();
        }

        /// <summary>
        /// 初始化 Whisper Provider
        /// </summary>
        private async void InitializeWhisperProvider()
        {
            if (isInitializing)
            {
                return; // 已经在初始化中，避免重复初始化
            }
            
            isInitializing = true;
            
            try
            {
                // 根据类型创建对应的实现
                switch (implType)
                {
                    case WhisperImplType.Mock:
                        whisperProvider = new WhisperMockImpl(mockText);
                        break;
                    
                    case WhisperImplType.Local:
                        // 创建本地实现（使用 Whisper Unity 插件）
                            whisperProvider = new WhisperLocalImpl();
                            if (debug)
                                Debug.Log("[WhisperMicrophoneProvider] ✅ 使用本地 Whisper 实现");
                        break;
                    
                    // TODO: Remote 和 Hybrid 实现（暂未实现）
                    // 使用场景：当需要云端识别或混合识别时启用
                    // 实现时机：需要配置远程服务器地址和认证信息时
                    // case WhisperImplType.Remote:
                    //     // 创建远程实现（需要配置服务器地址）
                    //     whisperProvider = new WhisperRemoteImpl(serverUrl, apiKey);
                    //     break;
                    // 
                    // case WhisperImplType.Hybrid:
                    //     // 创建混合实现（本地优先，远程回退）
                    //     var localImpl = new WhisperLocalImpl();
                    //     var remoteImpl = new WhisperRemoteImpl(serverUrl, apiKey);
                    //     whisperProvider = new WhisperHybridImpl(localImpl, remoteImpl);
                    //     break;
                }

                // 订阅事件
                if (whisperProvider != null)
                {
                    whisperProvider.OnPartialResult += HandlePartialResult;
                    whisperProvider.OnFinalResult += HandleFinalResult;
                    whisperProvider.OnError += HandleError;
                    whisperProvider.OnStatusChanged += HandleStatusChanged;

                    // 初始化
                    await whisperProvider.InitAsync();
                    isInitialized = true;
                    isInitializing = false;

                    if (debug)
                        Debug.Log($"[WhisperMicrophoneProvider] ✅ 初始化完成，类型: {implType}");
                }
            }
            catch (Exception ex)
            {
                isInitializing = false;
                Debug.LogError($"[WhisperMicrophoneProvider] ❌ 初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 开始监听
        /// 如果未初始化，会自动等待初始化完成后再开始监听
        /// </summary>
        public void StartListening()
        {
            if (isListening)
            {
                if (debug)
                    Debug.LogWarning("[WhisperMicrophoneProvider] ⚠️ 已经在监听中");
                return;
            }

            // 如果未初始化，等待初始化完成
            if (!isInitialized || whisperProvider == null)
            {
                // 如果正在初始化，等待完成
                if (isInitializing)
                {
                    if (debug)
                        Debug.Log("[WhisperMicrophoneProvider] ⏳ 正在初始化中，等待完成...");
                    
                    // 启动等待初始化的协程
                    if (waitForInitCoroutine == null)
                    {
                        waitForInitCoroutine = StartCoroutine(WaitForInitializationAndStart());
                    }
                    return;
                }
                
                // 如果未开始初始化，先触发初始化
                if (whisperProvider == null)
                {
                    if (debug)
                        Debug.Log("[WhisperMicrophoneProvider] 🔄 未初始化，开始初始化...");
                    InitializeWhisperProvider();
                    
                    // 启动等待初始化的协程
                    if (waitForInitCoroutine == null)
                    {
                        waitForInitCoroutine = StartCoroutine(WaitForInitializationAndStart());
                    }
                    return;
                }
                
                // 如果初始化失败，报错
                Debug.LogError("[WhisperMicrophoneProvider] ❌ Whisper Provider 初始化失败，无法开始监听");
                return;
            }

            isListening = true;
            currentPartialText = "";
            lastPartialUpdateTime = DateTime.Now;

            // 开始流式识别
            var streamOptions = new WhisperStreamOptions
            {
                SilenceTimeoutSec = silenceTimeout,
                EnableVAD = true,
                AllowPartialResultDebounce = true,
                PartialDebounceMs = 150
            };

            whisperProvider.StartStreaming(streamOptions);

            // 启动静默检测协程
            if (silenceCheckCoroutine != null)
            {
                StopCoroutine(silenceCheckCoroutine);
            }
            silenceCheckCoroutine = StartCoroutine(CheckSilenceTimeout());

            if (debug)
                Debug.Log("[WhisperMicrophoneProvider] 🎤 开始监听");
        }
        
        /// <summary>
        /// 等待初始化完成并开始监听
        /// </summary>
        private IEnumerator WaitForInitializationAndStart()
        {
            // 等待初始化完成（最多等待 10 秒）
            float timeout = 10f;
            float elapsed = 0f;
            
            while (!isInitialized && elapsed < timeout)
            {
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
            }
            
            waitForInitCoroutine = null;
            
            if (isInitialized && whisperProvider != null)
            {
                // 初始化完成，开始监听
                if (debug)
                    Debug.Log("[WhisperMicrophoneProvider] ✅ 初始化完成，开始监听");
                
                // 直接调用内部逻辑，避免重复检查
                isListening = true;
                currentPartialText = "";
                lastPartialUpdateTime = DateTime.Now;

                var streamOptions = new WhisperStreamOptions
                {
                    SilenceTimeoutSec = silenceTimeout,
                    EnableVAD = true,
                    AllowPartialResultDebounce = true,
                    PartialDebounceMs = 150
                };

                whisperProvider.StartStreaming(streamOptions);

                if (silenceCheckCoroutine != null)
                {
                    StopCoroutine(silenceCheckCoroutine);
                }
                silenceCheckCoroutine = StartCoroutine(CheckSilenceTimeout());

                if (debug)
                    Debug.Log("[WhisperMicrophoneProvider] 🎤 开始监听（延迟启动）");
            }
            else
            {
                Debug.LogError($"[WhisperMicrophoneProvider] ❌ 初始化超时或失败（等待 {elapsed:F1} 秒），无法开始监听");
            }
        }

        /// <summary>
        /// 停止监听
        /// </summary>
        public void StopListening()
        {
            if (!isListening)
            {
                return;
            }

            isListening = false;

            // 停止流式识别
            if (whisperProvider != null)
            {
                whisperProvider.StopStreaming();
            }

            // 停止静默检测
            if (silenceCheckCoroutine != null)
            {
                StopCoroutine(silenceCheckCoroutine);
                silenceCheckCoroutine = null;
            }

            // 如果有未完成的 Partial 文本，立即输出
            if (!string.IsNullOrEmpty(currentPartialText))
            {
                OnVoiceRecognized?.Invoke(currentPartialText);
                currentPartialText = "";
            }

            if (debug)
                Debug.Log("[WhisperMicrophoneProvider] 🛑 停止监听");
        }

        /// <summary>
        /// 处理部分识别结果（Partial）
        /// 注意：这个方法可能在任何线程被调用（来自 Whisper Provider 的后台线程）
        /// 所以将事件回调放入主线程队列，确保在主线程执行
        /// </summary>
        private void HandlePartialResult(WhisperResult result)
        {
            if (result == null || string.IsNullOrEmpty(result.Text))
                return;

            // 线程安全：更新状态（这些操作是线程安全的）
            currentPartialText = result.Text;
            lastPartialUpdateTime = DateTime.Now;

            // 将 UI 更新放入主线程队列
            lock (queueLock)
            {
                mainThreadActions.Enqueue(() =>
                {
                    // 在主线程中触发事件
                    OnPartialResultUpdated?.Invoke(result.Text);
                    
                    if (debug)
                        Debug.Log($"[WhisperMicrophoneProvider] 📝 Partial: \"{result.Text}\"");
                });
            }
        }

        /// <summary>
        /// 处理最终识别结果（Final）
        /// 注意：这个方法可能在任何线程被调用（来自 Whisper Provider 的后台线程）
        /// 所以将事件回调放入主线程队列，确保在主线程执行
        /// </summary>
        private void HandleFinalResult(WhisperResult result)
        {
            if (result == null || string.IsNullOrEmpty(result.Text))
                return;

            // 去重：如果和最近的结果相同且时间很近（500ms内），跳过
            var now = DateTime.Now;
            if (result.Text == lastFinalText && (now - lastFinalTime).TotalMilliseconds < 500)
            {
                if (debug)
                    Debug.Log($"[WhisperMicrophoneProvider] ⏭️ 跳过重复的 Final 结果: \"{result.Text}\"");
                return;
            }
            
            lastFinalText = result.Text;
            lastFinalTime = now;
            currentPartialText = "";

            // 添加调试日志
            if (debug)
                Debug.Log($"[WhisperMicrophoneProvider] HandleFinalResult 收到: \"{result.Text}\"");

            lock (queueLock)
            {
                mainThreadActions.Enqueue(() =>
                {
                    // 检查事件订阅
                    int subscriberCount = OnVoiceRecognized?.GetInvocationList()?.Length ?? 0;
                    if (debug)
                        Debug.Log($"[WhisperMicrophoneProvider] 🎯 主线程执行: 触发 OnVoiceRecognized, 订阅者: {subscriberCount}");
                    
                    if (subscriberCount == 0)
                    {
                        Debug.LogWarning("[WhisperMicrophoneProvider] ⚠️ OnVoiceRecognized 没有订阅者！");
                    }
                    
                    OnVoiceRecognized?.Invoke(result.Text);
                    
                    if (debug)
                        Debug.Log($"[WhisperMicrophoneProvider] ✅ Final 事件已触发: \"{result.Text}\"");
                });
                
                if (debug)
                    Debug.Log($"[WhisperMicrophoneProvider] 📦 已入队，队列大小: {mainThreadActions.Count}");
            }
        }

        /// <summary>
        /// 处理错误
        /// 注意：错误信息也通过主线程队列处理，确保日志输出在主线程
        /// </summary>
        private void HandleError(string error)
        {
            lock (queueLock)
            {
                mainThreadActions.Enqueue(() =>
                {
                    Debug.LogError($"[WhisperMicrophoneProvider] ❌ 错误: {error}");
                });
            }
        }

        /// <summary>
        /// 处理状态变化
        /// 注意：状态变化也通过主线程队列处理
        /// </summary>
        private void HandleStatusChanged(string status)
        {
            lock (queueLock)
            {
                mainThreadActions.Enqueue(() =>
                {
                    if (debug)
                        Debug.Log($"[WhisperMicrophoneProvider] 📊 状态变化: {status}");
                });
            }
        }
        
        /// <summary>
        /// 在主线程中处理队列中的事件回调
        /// 这个方法在 Update() 中调用，确保所有操作都在主线程执行
        /// </summary>
        private void ProcessMainThreadQueue()
        {
            lock (queueLock)
            {
                int count = mainThreadActions.Count;
                if (count > 0)
                {
                    if (debug)
                        Debug.Log($"[WhisperMicrophoneProvider] 🔄 Update 处理队列: {count} 项");
                    
                    while (mainThreadActions.Count > 0)
                    {
                        try
                        {
                            mainThreadActions.Dequeue()?.Invoke();
                        }
                        catch (Exception ex)
                        {
                            Debug.LogError($"[WhisperMicrophoneProvider] ❌ 队列处理异常: {ex.Message}\n{ex.StackTrace}");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 检测静默超时（如果超过 silenceTimeout 没有新的 Partial 更新，输出当前文本）
        /// </summary>
        private IEnumerator CheckSilenceTimeout()
        {
            while (isListening)
            {
                yield return new WaitForSeconds(0.1f);

                if (!string.IsNullOrEmpty(currentPartialText))
                {
                    var elapsed = (DateTime.Now - lastPartialUpdateTime).TotalSeconds;
                    
                    if (elapsed >= silenceTimeout)
                    {
                        // 静默超时，输出当前 Partial 文本作为最终结果
                        OnVoiceRecognized?.Invoke(currentPartialText);
                        currentPartialText = "";

                        if (debug)
                            Debug.Log($"[WhisperMicrophoneProvider] ⏰ 静默超时（{elapsed:F1}秒），输出文本");
                    }
                }

                // TODO: 最长录音时间检测（暂未实现）
                // 使用场景：当需要限制单次录音的最大时长时启用
                // 实现时机：在 CheckSilenceTimeout 协程中实现超时检测逻辑
                // if (maxRecordingTime > 0)
                // {
                //     var recordingTime = Time.time - recordingStartTime;
                //     if (recordingTime >= maxRecordingTime)
                //     {
                //         // 超时，停止录音并输出当前文本
                //         StopListening();
                //         if (!string.IsNullOrEmpty(currentPartialText))
                //         {
                //             OnVoiceRecognized?.Invoke(currentPartialText);
                //             currentPartialText = "";
                //         }
                //     }
                // }
            }
        }

        void OnDestroy()
        {
            StopListening();
            
            // 取消订阅事件
            if (whisperProvider != null)
            {
                whisperProvider.OnPartialResult -= HandlePartialResult;
                whisperProvider.OnFinalResult -= HandleFinalResult;
                whisperProvider.OnError -= HandleError;
                whisperProvider.OnStatusChanged -= HandleStatusChanged;
                whisperProvider.Dispose();
            }
        }
    }
}

