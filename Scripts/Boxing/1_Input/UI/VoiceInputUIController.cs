using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using BoxingAI.Input.Core;
using BoxingAI.Input.AI;
using BoxingAI.Input.Data;
using Boxing.Commands;

namespace BoxingAI.Input.UI
{
    /// <summary>
    /// 语音输入UI控制器（新系统统一版本）
    /// 
    /// 功能：
    /// 1. 按住空格键开始录音，松开停止录音
    /// 2. 实时更新UI组件（玩家文本、AI解析、命令队列、提示）
    /// 3. 订阅新系统的事件（VoiceInputSystemManager、AIManager）
    /// 
    /// 适配新系统：
    /// - VoiceInputSystemManager（输入管理）
    /// - AIManager（AI解析）
    /// - SmartCommandParser（智能解析）
    /// </summary>
    public class VoiceInputUIController : MonoBehaviour
    {
        [Header("组件引用")]
        [Tooltip("VoiceInputSystemManager 组件（如果为空，会自动查找）")]
        [SerializeField] private VoiceInputSystemManager voiceInputManager;
        
        [Tooltip("AIManager 组件（如果为空，会自动查找）")]
        [SerializeField] private AIManager aiManager;
        
        [Header("按键设置")]
        [Tooltip("按住说话的按键（默认：空格键）")]
        [SerializeField] private KeyCode holdToTalkKey = KeyCode.Space;
        
        [Header("录音设置")]
        [Tooltip("最长录音时间（秒），超过此时间自动停止")]
        [SerializeField] private float maxRecordingTime = 5.0f;
        
        [Header("UI组件引用")]
        [Tooltip("提示文本组件（显示录音状态）")]
        [SerializeField] private Text tipText;
        
        [Tooltip("玩家文本显示（原始识别结果）")]
        [SerializeField] private Text playerText;
        
        [Tooltip("AI解析文本显示（解析后的命令ID）")]
        [SerializeField] private Text aiText;
        
        [Tooltip("命令队列文本显示（最终输出的命令）")]
        [SerializeField] private Text commandQueueText;
        
        [Header("显示设置")]
        [Tooltip("命令显示保留时间（秒），0表示永久保留")]
        [SerializeField] private float commandDisplayDuration = 5.0f;
        
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool debug = false;
        
        // 状态管理
        private bool isRecording = false;
        private bool wasRecordingLastFrame = false;
        private float recordingStartTime = 0f;
        private int lastRemainingTimeInt = -1;
        
        // 协程管理
        private Coroutine maxTimeCheckCoroutine;
        private Coroutine commandTextClearCoroutine;
        
        // 命令队列管理
        private List<string> commandQueue = new List<string>();
        private const int maxCommandDisplayCount = 5;
        
        // 事件订阅状态
        private bool isSubscribed = false;
        
        void Start()
        { 
            // 自动查找组件
            if (voiceInputManager == null)
            {
                voiceInputManager = FindObjectOfType<VoiceInputSystemManager>();
            }
            
            if (aiManager == null)
            {
                aiManager = FindObjectOfType<AIManager>();
            }
            
            // 验证组件
            if (voiceInputManager == null)
            {
                Debug.LogError("[VoiceInputUIController] VoiceInputSystemManager 未找到！");
            }
            
            if (aiManager == null)
            {
                Debug.LogError("[VoiceInputUIController] AIManager 未找到！");
            }
            
            // ✅ 职责分离：只切换模式，不启动监听
            // 监听启动应由用户按下空格键时通过 StartRecording() 控制
            if (voiceInputManager != null && voiceInputManager.CurrentInputMode != InputMode.Microphone)
            {
                if (debug)
                    Debug.Log($"[VoiceInputUIController] 🔄 初始化时切换输入模式: {voiceInputManager.CurrentInputMode} -> Microphone（监听未启动）");
                voiceInputManager.SwitchInputMode(InputMode.Microphone);
            }
            
            // 订阅事件
            SubscribeToEvents();
            
            // 初始化UI
            InitializeUI();
        }
        
        void OnEnable()
        {
            SubscribeToEvents();
        }
        
        void OnDisable()
        {
            UnsubscribeFromEvents();
        }
        
        void Update()
        {
            // 检测空格键：按下开始录音，松开停止录音
            bool isKeyDown = UnityEngine.Input.GetKey(holdToTalkKey);
            bool isKeyPressed = UnityEngine.Input.GetKeyDown(holdToTalkKey);
            bool isKeyReleased = UnityEngine.Input.GetKeyUp(holdToTalkKey);
            
            // ✅ 如果模型未初始化，显示提示（即使未按下空格键）
            if (voiceInputManager != null && 
                voiceInputManager.CurrentInputMode == InputMode.Microphone &&
                !voiceInputManager.IsProviderInitialized &&
                !isRecording)
            {
                // 每 60 帧更新一次提示，避免过于频繁
                if (Time.frameCount % 60 == 0)
                {
                    UpdateTip("语音模型初始化中，请稍候...");
                }
            }
            
            // 按下时开始录音
            if (isKeyPressed && !isRecording)
            {
                StartRecording();
            }
            // 松开时停止录音
            else if (isKeyReleased && isRecording)
            {
                StopRecording();
            }
            
            // 如果正在录音，更新提示（显示剩余时间）
            if (isRecording)
            {
                float elapsed = Time.time - recordingStartTime;
                float remaining = maxRecordingTime - elapsed;
                
                if (maxRecordingTime > 0 && remaining > 0)
                {
                    // 只在剩余时间变化超过 0.1 秒时更新，避免每帧都更新
                    int remainingInt = Mathf.FloorToInt(remaining * 10);
                    if (remainingInt != lastRemainingTimeInt)
                    {
                        lastRemainingTimeInt = remainingInt;
                    UpdateTip($"正在录音... ({remaining:F1}秒)");
                }
                }
                else if (maxRecordingTime <= 0)
                {
                    // 无限制录音时间，只显示"正在录音..."
                    if (!wasRecordingLastFrame || lastRemainingTimeInt == -1)
                    {
                        UpdateTip("正在录音...");
                        lastRemainingTimeInt = 0;
                    }
                }
            }
            
            // 检查录音状态变化（用于UI更新）
            if (isRecording != wasRecordingLastFrame)
            {
                wasRecordingLastFrame = isRecording;
                if (!isRecording)
                {
                    // 录音刚停止，更新提示
                    UpdateTip("录音已停止，正在识别...");
                }
            }
        }
        
        // ==================== 事件订阅 ====================
        
        /// <summary>
        /// 订阅事件
        /// </summary>
        private void SubscribeToEvents()
        {
            if (isSubscribed) return;
            
            if (voiceInputManager != null)
            {
                voiceInputManager.OnVoiceRecognized += OnVoiceRecognized;
                voiceInputManager.OnCommandReady += OnCommandReady;
                isSubscribed = true;
                
                if (debug)
                    Debug.Log("[VoiceInputUIController] ✅ 已订阅 VoiceInputSystemManager 事件");
            }
            
            if (aiManager != null)
        {
                aiManager.OnCommandParsed += OnCommandParsed;
                
                if (debug)
                    Debug.Log("[VoiceInputUIController] ✅ 已订阅 AIManager 事件");
            }
        }
        
        /// <summary>
        /// 取消订阅事件
        /// </summary>
        private void UnsubscribeFromEvents()
        {
            if (!isSubscribed) return;
            
            if (voiceInputManager != null)
        {
                voiceInputManager.OnVoiceRecognized -= OnVoiceRecognized;
                voiceInputManager.OnCommandReady -= OnCommandReady;
            }
            
            if (aiManager != null)
            {
                aiManager.OnCommandParsed -= OnCommandParsed;
            }
            
            isSubscribed = false;
            
            if (debug)
                Debug.Log("[VoiceInputUIController] 已取消订阅事件");
        }
        
        // ==================== 录音控制 ====================
        
        /// <summary>
        /// 开始录音
        /// </summary>
        private void StartRecording()
        {
            if (isRecording)
            {
                if (debug)
                    Debug.Log("[VoiceInputUIController] ⚠️ 已经在录音中");
                return;
            }
            
            if (voiceInputManager == null)
            {
                Debug.LogError("[VoiceInputUIController] VoiceInputSystemManager 未找到！");
                return;
            }
            
            // 确保输入模式是 Microphone（自动切换）
            if (voiceInputManager.CurrentInputMode != InputMode.Microphone)
            {
                if (debug)
                    Debug.Log($"[VoiceInputUIController] 🔄 自动切换输入模式: {voiceInputManager.CurrentInputMode} -> Microphone");
                voiceInputManager.SwitchInputMode(InputMode.Microphone);
                
                // ✅ 切换模式后检查初始化状态
                if (!voiceInputManager.IsProviderInitialized)
                {
                    UpdateTip("语音模型初始化中，请稍候...");
                    if (debug)
                        Debug.LogWarning("[VoiceInputUIController] ⚠️ 切换模式后，语音模型仍未初始化");
                    return; // 阻止录音
                }
            }
            
            // ✅ 检查语音模型是否已初始化（方案1：在 StartRecording 中检查）
            if (voiceInputManager.CurrentInputMode == InputMode.Microphone)
            {
                if (!voiceInputManager.IsProviderInitialized)
                {
                    // 模型未初始化，显示提示并阻止录音
                    UpdateTip("语音模型初始化中，请稍候...");
                    
                    if (debug)
                        Debug.LogWarning("[VoiceInputUIController] ⚠️ 语音模型未初始化，无法开始录音");
                    
                    return; // 阻止录音
                }
            }
            
            // 先设置状态，再开始监听（避免状态不一致）
            isRecording = true;
            recordingStartTime = Time.time;
            lastRemainingTimeInt = -1;
            
            // 更新UI提示（立即更新，不等待监听启动）
            UpdateTip("正在录音...");
            
            // 清空之前的识别文本
            if (playerText != null)
            {
                playerText.text = "";
            }
            
            // 开始监听（使用VoiceInputSystemManager的统一接口）
            // 注意：如果已经在监听，StartListening 内部会处理
            if (!voiceInputManager.IsListening)
            {
            voiceInputManager.StartListening();
            }
            
            // 启动最长录音时间检测
            if (maxTimeCheckCoroutine != null)
            {
                StopCoroutine(maxTimeCheckCoroutine);
            }
            maxTimeCheckCoroutine = StartCoroutine(CheckMaxRecordingTime());
            
            if (debug)
                Debug.Log("[VoiceInputUIController] 🎤 开始录音");
        }
        
        /// <summary>
        /// 停止录音
        /// </summary>
        private void StopRecording()
        {
            if (!isRecording) return;
            
            isRecording = false;
            
            // 停止最长录音时间检测
            if (maxTimeCheckCoroutine != null)
            {
                StopCoroutine(maxTimeCheckCoroutine);
                maxTimeCheckCoroutine = null;
            }
            
            // 停止监听（使用VoiceInputSystemManager的统一接口）
            if (voiceInputManager != null && voiceInputManager.IsListening)
            {
                voiceInputManager.StopListening();
            }
            
            // 更新提示
            UpdateTip("录音已停止，正在识别...");
            
            if (debug)
                Debug.Log("[VoiceInputUIController] 🛑 停止录音");
        }
        
        /// <summary>
        /// 检测最长录音时间
        /// </summary>
        private IEnumerator CheckMaxRecordingTime()
        {
            while (isRecording)
            {
                yield return new WaitForSeconds(0.1f);
                
                float elapsed = Time.time - recordingStartTime;
                
                if (elapsed >= maxRecordingTime)
                {
                    // 时间到了，自动停止
                    UpdateTip("录音时间已到，自动停止");
                    
                    if (debug)
                        Debug.Log($"[VoiceInputUIController] ⏰ 录音时间已到（{maxRecordingTime}秒），自动停止");
                    
                    StopRecording();
                    yield break;
                }
            }
        }
        
        // ==================== 事件处理 ====================
        
        /// <summary>
        /// 语音识别完成（原始文本）
        /// </summary>
        private void OnVoiceRecognized(string recognizedText)
        {
            if (string.IsNullOrWhiteSpace(recognizedText)) return;
            
            if (playerText != null)
            {
                playerText.text = recognizedText;
                
                if (debug)
                    Debug.Log($"[VoiceInputUIController] 📝 玩家文本: \"{recognizedText}\"");
            }
        }
        
        /// <summary>
        /// AI解析完成（CommandData）
        /// </summary>
        private void OnCommandParsed(CommandData commandData)
        {
            if (commandData == null) return;
            
            // 显示AI解析结果
            if (aiText != null)
            {
                if (string.IsNullOrEmpty(commandData.commandID) || 
                    commandData.commandID.Equals("None", System.StringComparison.OrdinalIgnoreCase))
                {
                    aiText.text = "无有效命令";
                    aiText.color = Color.gray;
                }
                else
                {
                    string displayText = $"{commandData.commandID}";
                    if (commandData.confidence < 1.0f)
                    {
                        displayText += $" ({commandData.confidence:P0})";
                    }
                    aiText.text = displayText;
                    aiText.color = Color.cyan;
                }
            }
            
            // 更新提示
            if (!string.IsNullOrEmpty(commandData.commandID) && 
                !commandData.commandID.Equals("None", System.StringComparison.OrdinalIgnoreCase))
            {
                UpdateTip($"识别完成: {commandData.commandID}");
            }
            else
            {
                UpdateTip("未识别到有效命令");
            }
            
            if (debug)
                Debug.Log($"[VoiceInputUIController] 🤖 AI解析: {commandData.commandID} (置信度: {commandData.confidence:F2}, 方法: {commandData.matchMethod})");
        }
        
        /// <summary>
        /// 命令就绪（最终输出的命令）
        /// </summary>
        private void OnCommandReady(ICommand command)
        {
            if (command == null) return;
            
            if (commandQueueText != null)
            {
                // 添加命令到队列
                string commandInfo = $"{command.Id}";
                commandQueue.Add(commandInfo);
                
                // 限制队列长度
                if (commandQueue.Count > maxCommandDisplayCount)
                {
                    commandQueue.RemoveAt(0);
                }
                
                // 显示所有命令（用逗号分隔）
                string displayText = string.Join(", ", commandQueue);
                commandQueueText.text = displayText;
                commandQueueText.color = Color.green;
                
                // 如果设置了显示时间，自动清除
                if (commandDisplayDuration > 0)
                {
                    if (commandTextClearCoroutine != null)
                    {
                        StopCoroutine(commandTextClearCoroutine);
                    }
                    commandTextClearCoroutine = StartCoroutine(ClearCommandTextAfterDelay());
                }
            }
            
            // 更新提示
            UpdateTip($"命令已执行: {command.Id}");
            
            // 延迟恢复默认提示
            StartCoroutine(RestoreDefaultTipAfterDelay(2.0f));
            
            if (debug)
                Debug.Log($"[VoiceInputUIController] ✅ 命令: {command.Id} | 队列: {string.Join(", ", commandQueue)}");
        }
        
        // ==================== UI更新 ====================
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            UpdateTip("按住空格键开始录音");
            
            if (playerText != null)
                playerText.text = "";
            
            if (aiText != null)
                aiText.text = "";
            
            if (commandQueueText != null)
                commandQueueText.text = "";
            
            commandQueue.Clear();
        }
        
        /// <summary>
        /// 更新提示文本
        /// </summary>
        private void UpdateTip(string message)
        {
            if (tipText != null)
            {
                tipText.text = message;
                
                if (debug)
                    Debug.Log($"[VoiceInputUIController] 💡 提示已更新: {message}");
            }
            else
            {
                if (debug)
                    Debug.LogWarning($"[VoiceInputUIController] ⚠️ tipText 未赋值，无法更新提示: {message}");
            }
        }
        
        /// <summary>
        /// 延迟清除命令文本
        /// </summary>
        private IEnumerator ClearCommandTextAfterDelay()
        {
            yield return new WaitForSeconds(commandDisplayDuration);
            
            if (commandQueueText != null)
            {
                commandQueueText.text = "";
            }
            
            commandQueue.Clear();
        }
        
        /// <summary>
        /// 延迟恢复默认提示
        /// </summary>
        private IEnumerator RestoreDefaultTipAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (!isRecording)
            {
                UpdateTip("按住空格键开始录音");
            }
        }
        
        void OnDestroy()
        {
            UnsubscribeFromEvents();
            
            // 清理协程
            if (maxTimeCheckCoroutine != null)
            {
                StopCoroutine(maxTimeCheckCoroutine);
            }
            if (commandTextClearCoroutine != null)
            {
                StopCoroutine(commandTextClearCoroutine);
            }
        }
    }
}
