using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using BoxingAI.Input.AI;
using BoxingAI.Input.Data; // CommandData, AINetConfigSO
using BoxingAI.Input.Orchestrator;
using BoxingAI.Input.Core; // InputMode 枚举
using BoxingAI.Input.Providers; // Provider 实现
using Boxing.Commands;
using BoxingAI.Input.Mapping; // 新的 CommandFactory

namespace BoxingAI.Input.Core
{
    /// <summary>
    /// 语音输入系统管理器（新架构）
    /// 
    /// 职责：
    /// - 统一管理输入模块和AI系统
    /// - 连接输入提供者到AI解析器
    /// - 处理命令执行流程
    /// 
    /// 📊 系统架构图：参见 ../思维导图_系统架构.md
    /// </summary>
    public class VoiceInputSystemManager : MonoBehaviour
    {
        #region 字段和属性
        
        [Header("输入模式配置")]
        [Tooltip("当前输入模式（可在运行时切换）")]
        [SerializeField] private InputMode currentInputMode = InputMode.KeyboardSimulation;
        
        [Header("组件引用")]
        [Tooltip("键盘模拟输入组件")]
        [SerializeField] private KeyboardInputSimulator keyboardSimulator;
        
        [Tooltip("Whisper 麦克风语音识别组件")]
        [SerializeField] private WhisperMicrophoneProvider whisperProvider;
        
        [Tooltip("AI管理器（新架构）")]
        [SerializeField] private AIManager aiManager;
        
        [Tooltip("命令工厂（将CommandData转换为ICommand）")]
        [SerializeField] private CommandFactory commandFactory;
        
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool enableDebugLog = true;
        
        /// <summary>
        /// 语音识别完成事件
        /// </summary>
        public event Action<string> OnVoiceRecognized;
        
        /// <summary>
        /// 命令就绪事件（当成功解析文本并生成命令时触发）
        /// </summary>
        public event Action<ICommand> OnCommandReady;
        
        private IVoiceInputProvider _activeProvider;
        
        // 输入模式到提供者的映射字典（替代 Switch）
        private Dictionary<InputMode, IVoiceInputProvider> _providerMap;
        
        // 命令执行器
        private CommandExecutor _commandExecutor;
        
        // 主线程队列：用于处理来自后台线程的语音识别结果
        private ConcurrentQueue<string> _recognizedTextQueue = new ConcurrentQueue<string>();
        
        /// <summary>
        /// 当前输入模式
        /// </summary>
        public InputMode CurrentInputMode => currentInputMode;
        
        /// <summary>
        /// 是否正在监听
        /// </summary>
        public bool IsListening => _activeProvider != null && _activeProvider.IsListening;
        
        /// <summary>
        /// 当前提供者是否已初始化（用于检查是否可以开始录音）
        /// </summary>
        public bool IsProviderInitialized
        {
            get
            {
                if (_activeProvider is WhisperMicrophoneProvider whisperProvider)
                {
                    return whisperProvider.IsInitialized;
                }
                // 其他提供者（如 KeyboardSimulator）默认已初始化
                return _activeProvider != null;
            }
        }
        
        #endregion
        
        #region Unity 生命周期
        
        void Start()
        {
            Initialize();
        }
        
        void Update()
        {
            // 在主线程中处理来自后台线程的语音识别结果
            ProcessRecognizedTextQueue();
        }
        
        #endregion
        
        #region 初始化
        
        /// <summary>
        /// 初始化系统
        /// </summary>
        private void Initialize()
        {
            // 使用 InputSystemInitializer 初始化组件
            InputSystemInitializer.InitializeProviders(
                gameObject,
                out keyboardSimulator,
                out whisperProvider
            );
            
            // 初始化AI管理器
            aiManager = InputSystemInitializer.InitializeAIManager(gameObject);
            
            // 初始化命令工厂
            commandFactory = InputSystemInitializer.InitializeCommandFactory(gameObject);
            
            // 初始化命令执行器
            _commandExecutor = new CommandExecutor(commandFactory, OnCommandReady);
            
            // 初始化提供者映射字典
            _providerMap = new Dictionary<InputMode, IVoiceInputProvider>
            {
                { InputMode.KeyboardSimulation, keyboardSimulator },
                { InputMode.Microphone, whisperProvider }
            };
            
            // 注意：不订阅 OnCommandParsed 事件，避免重复执行命令
            // 命令执行在 HandleVoiceRecognized 中统一处理
            
            // 根据当前模式选择活动提供者
            SwitchInputMode(currentInputMode);
            
            if (enableDebugLog)
            {
                Debug.Log("[VoiceInputSystemManager] ✅ 初始化完成");
            }
        }
        
        #endregion
        
        #region 输入模式管理
        
        /// <summary>
        /// 切换输入模式（使用字典映射替代 Switch）
        /// 
        /// 职责：只负责模式切换和提供者绑定，不自动启动监听
        /// 监听启动应由调用者通过 StartListening() 明确控制
        /// </summary>
        public void SwitchInputMode(InputMode mode)
        {
            // 停止当前提供者
            if (_activeProvider != null)
            {
                _activeProvider.OnVoiceRecognized -= HandleVoiceRecognized;
                _activeProvider.StopListening();
            }
            
            currentInputMode = mode;
            
            // 使用字典映射选择新的提供者
            if (_providerMap != null && _providerMap.TryGetValue(mode, out IVoiceInputProvider provider))
            {
                _activeProvider = provider;
            }
            else
            {
                Debug.LogWarning($"[VoiceInputSystemManager] ⚠️ 未找到输入模式 {mode} 对应的提供者");
                _activeProvider = null;
            }
            
            // 绑定新提供者的事件（但不启动监听）
            if (_activeProvider != null)
            {
                // 注意：HandleVoiceRecognized 现在只是将结果放入队列，不直接处理
                _activeProvider.OnVoiceRecognized += HandleVoiceRecognized;
                
                // ✅ 职责分离：不在此处自动启动监听
                // 监听启动应由调用者通过 StartListening() 明确控制
                // 这样可以避免游戏开始时自动开始处理语音输入
                
                if (enableDebugLog)
                {
                    Debug.Log($"[VoiceInputSystemManager] 切换到输入模式: {mode}（监听未启动，等待用户操作）");
                }
            }
        }
        
        #endregion
        
        #region 语音识别处理
        
        /// <summary>
        /// 处理语音识别结果（线程安全版本）
        /// 这个方法可能在任何线程被调用（来自 Whisper Provider 的后台线程）
        /// 所以只将结果放入队列，不直接处理 UI 或 Unity API
        /// </summary>
        private void HandleVoiceRecognized(string recognizedText)
        {
            // 线程安全：将结果放入队列，不直接处理
            if (!string.IsNullOrEmpty(recognizedText))
            {
                _recognizedTextQueue.Enqueue(recognizedText);
                
                if (enableDebugLog)
                {
                    Debug.Log($"[VoiceInputSystemManager] 📥 收到识别结果（后台线程）: {recognizedText}");
                }
            }
        }
        
        /// <summary>
        /// 在主线程中处理语音识别结果队列
        /// 这个方法在 Update() 中调用，确保所有操作都在主线程执行
        /// </summary>
        private void ProcessRecognizedTextQueue()
        {
            // 处理队列中的所有结果（在主线程中）
            while (_recognizedTextQueue.TryDequeue(out string recognizedText))
            {
                HandleVoiceRecognizedMainThread(recognizedText);
            }
        }
        
        /// <summary>
        /// 在主线程中处理语音识别结果
        /// 注意：这个方法保证在主线程执行，可以安全调用 Unity API 和 UI
        /// </summary>
        private async void HandleVoiceRecognizedMainThread(string recognizedText)
        {
            try
            {
                if (string.IsNullOrEmpty(recognizedText))
                {
                    return;
                }
                
                if (enableDebugLog)
                {
                    Debug.Log($"[VoiceInputSystemManager] 📝 识别到文本（主线程）: {recognizedText}");
                }
                
                // 触发事件（主线程安全）
                OnVoiceRecognized?.Invoke(recognizedText);
                
                // 发送到AI管理器进行解析
                if (aiManager != null)
                {
                    // 在主线程中 await，Unity 的 async/await 会在主线程上继续执行
                    List<CommandData> results = null;
                    try
                    {
                        if (enableDebugLog)
                        {
                            Debug.Log($"[VoiceInputSystemManager] 🔍 开始AI解析: \"{recognizedText}\"");
                        }
                        
                        results = await aiManager.ProcessPlayerInput(recognizedText);
                        
                        if (enableDebugLog)
                        {
                            if (results != null && results.Count > 0)
                            {
                                Debug.Log($"[VoiceInputSystemManager] 📊 AI解析返回 {results.Count} 个命令");
                                foreach (var cmd in results)
                                {
                                    Debug.Log($"[VoiceInputSystemManager]   - 命令: {cmd.commandID}, 置信度: {cmd.confidence:F2}, 方法: {cmd.matchMethod}");
                                }
                            }
                            else
                            {
                                Debug.LogWarning($"[VoiceInputSystemManager] ⚠️ AI解析返回空结果: \"{recognizedText}\"");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[VoiceInputSystemManager] ❌ AI解析异常: {ex.Message}\n{ex.StackTrace}");
                        return; // 发生异常时直接返回，避免后续处理
                    }
                    
                    // 在主线程上处理结果（使用命令执行器）
                    if (results != null && results.Count > 0)
                    {
                        int successCount = _commandExecutor?.ExecuteCommands(results) ?? 0;
                        if (enableDebugLog)
                        {
                            if (successCount > 0)
                            {
                                Debug.Log($"[VoiceInputSystemManager] ✅ 成功执行 {successCount} 个命令");
                            }
                            else
                            {
                                Debug.LogWarning($"[VoiceInputSystemManager] ⚠️ 命令执行器返回 0，可能命令执行失败");
                            }
                        }
                    }
                    else if (enableDebugLog)
                    {
                        Debug.LogWarning($"[VoiceInputSystemManager] ⚠️ 未找到匹配命令: {recognizedText}");
                    }
                }
                else
                {
                    Debug.LogError("[VoiceInputSystemManager] ❌ AIManager 为 null，无法解析命令！");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[VoiceInputSystemManager] ❌ 处理语音识别结果时发生异常: {ex.Message}\n{ex.StackTrace}");
            }
        }
        
        // 注意：HandleCommandParsed 方法已移除
        // 命令执行统一在 HandleVoiceRecognized 中通过 _commandExecutor.ExecuteCommands 处理
        // 避免与 AIManager.OnCommandParsed 事件重复执行
        
        #endregion
        
        #region 公共方法
        
        /// <summary>
        /// 手动发送文本进行解析（用于测试）
        /// </summary>
        public async void SendTextForParsing(string text)
        {
            try
            {
                if (aiManager != null)
                {
                    await aiManager.ProcessPlayerInput(text);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[VoiceInputSystemManager] ❌ 发送文本解析失败: {ex.Message}\n{ex.StackTrace}");
            }
        }
        
        #endregion
        
        #region 监听控制
        
        /// <summary>
        /// 延迟启动监听的协程（确保提供者已初始化）
        /// </summary>
        private IEnumerator DelayedStartListening(IVoiceInputProvider provider)
        {
            // 等待一帧，给异步初始化时间完成
            yield return null;
            
            // 如果是 WhisperMicrophoneProvider，等待初始化完成
            if (provider is WhisperMicrophoneProvider whisperProvider)
            {
                // 等待初始化完成（最多等待 5 秒）
                float timeout = 5f;
                float elapsed = 0f;
                
                while (!whisperProvider.IsInitialized && elapsed < timeout)
                {
                    yield return new WaitForSeconds(0.1f);
                    elapsed += 0.1f;
                }
                
                if (whisperProvider.IsInitialized)
                {
                    // 已初始化，启动监听
                    whisperProvider.StartListening();
                    if (enableDebugLog)
                    {
                        Debug.Log("[VoiceInputSystemManager] ✅ WhisperMicrophoneProvider 已初始化并启动监听");
                    }
                }
                else
                {
                    // 超时后仍然尝试启动（可能初始化已完成但检查失败）
                    whisperProvider.StartListening();
                    if (enableDebugLog)
                    {
                        Debug.LogWarning("[VoiceInputSystemManager] ⚠️ WhisperMicrophoneProvider 初始化超时，但已尝试启动");
                    }
                }
            }
            else
            {
                // 其他提供者直接启动
                provider.StartListening();
            }
        }
        
        /// <summary>
        /// 开始监听（用于UI控制）
        /// 
        /// 职责：明确启动监听，处理提供者的异步初始化
        /// 调用者：VoiceInputUIController（用户按下空格键时）
        /// </summary>
        public void StartListening()
        {
            if (_activeProvider == null)
            {
                if (enableDebugLog)
                {
                    Debug.LogWarning("[VoiceInputSystemManager] ⚠️ 无法启动监听：当前没有活动的提供者");
                }
                return;
            }
            
            // 如果是 WhisperMicrophoneProvider，需要处理异步初始化
            if (_activeProvider is WhisperMicrophoneProvider whisperProvider)
            {
                // 使用延迟启动协程，确保提供者已初始化
                StartCoroutine(DelayedStartListening(_activeProvider));
            }
            else
            {
                // 其他提供者直接启动
                _activeProvider.StartListening();
                
                if (enableDebugLog)
                {
                    Debug.Log($"[VoiceInputSystemManager] 🎤 开始监听 (模式: {currentInputMode})");
                }
            }
        }
        
        /// <summary>
        /// 停止监听（用于UI控制）
        /// </summary>
        public void StopListening()
        {
            if (_activeProvider != null)
            {
                _activeProvider.StopListening();
                
                if (enableDebugLog)
                {
                    Debug.Log("[VoiceInputSystemManager] 🛑 停止监听");
                }
            }
        }
        
        #endregion
    }
}

