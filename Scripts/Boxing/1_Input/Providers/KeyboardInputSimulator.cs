using UnityEngine;
using System;

namespace BoxingAI.Input.Providers
{
    /// <summary>
    /// 键盘模拟输入提供者（用于测试）
    /// 功能：通过键盘输入模拟语音识别，方便开发测试
    /// </summary>
    public class KeyboardInputSimulator : MonoBehaviour, IVoiceInputProvider
    {
        [Header("按键设置")]
        [Tooltip("触发输入的按键（默认：回车键，建议使用 Return 或 Space）")]
        [SerializeField] private KeyCode triggerKey = KeyCode.Return;
        
        [Tooltip("输入框（推荐使用，如果为空，将使用Unity的Input.inputString，需要输入焦点）")]
        [SerializeField] private UnityEngine.UI.InputField inputField;
        
        [Tooltip("测试文本（用于快速测试，按触发键时会使用此文本）")]
        [SerializeField] private string testText = "";
        
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool enableDebugLog = false;
        
        /// <summary>
        /// 语音识别完成事件
        /// </summary>
        public event Action<string> OnVoiceRecognized;
        
        /// <summary>
        /// 是否正在监听
        /// </summary>
        public bool IsListening { get; private set; }
        
        private string _currentInput = "";
        
        void Start()
        {
            IsListening = true;
        }
        
        void Update()
        {
            if (!IsListening)
            {
                return;
            }
            
            // 收集键盘输入（优先使用输入框）
            if (inputField == null)
            {
                // 使用 Input.inputString 收集输入（需要输入焦点）
                string input = UnityEngine.Input.inputString;
                if (!string.IsNullOrEmpty(input))
                {
                    _currentInput += input;
                    if (enableDebugLog && !string.IsNullOrEmpty(input))
                    {
                        Debug.Log($"[KeyboardInputSimulator] 收集输入: {_currentInput}");
                    }
                }
            }
            
            // 检查是否按下触发键
            if (UnityEngine.Input.GetKeyDown(triggerKey))
            {
                string textToSend = "";
                
                // 优先级1: 如果有输入框，优先使用输入框的文本（输入框优先级高于测试文本）
                if (inputField != null && !string.IsNullOrWhiteSpace(inputField.text))
                {
                    textToSend = inputField.text.Trim();
                    if (enableDebugLog)
                    {
                        Debug.Log($"[KeyboardInputSimulator] 从输入框获取文本: {textToSend}");
                    }
                    // 立即清空输入框（在获取文本之后）
                    inputField.text = "";
                    // 确保输入框失去焦点，避免再次触发
                    inputField.DeactivateInputField();
                }
                // 优先级2: 如果有测试文本，使用测试文本（用于快速测试）
                else if (!string.IsNullOrWhiteSpace(testText))
                {
                    textToSend = testText;
                    if (enableDebugLog)
                    {
                        Debug.Log($"[KeyboardInputSimulator] 使用测试文本: {textToSend}");
                    }
                }
                // 优先级3: 使用当前收集的输入
                else
                {
                    textToSend = _currentInput.Trim();
                    if (enableDebugLog)
                    {
                        Debug.Log($"[KeyboardInputSimulator] 当前输入文本: {textToSend}");
                    }
                    _currentInput = "";
                }
                
                // 如果文本不为空，触发事件
                if (!string.IsNullOrWhiteSpace(textToSend))
                {
                    if (enableDebugLog)
                    {
                        Debug.Log($"[KeyboardInputSimulator] 📝 模拟输入: {textToSend}");
                    }
                    
                    OnVoiceRecognized?.Invoke(textToSend);
                }
                else
                {
                    if (enableDebugLog)
                    {
                        Debug.LogWarning($"[KeyboardInputSimulator] ⚠️ 触发键已按下，但输入文本为空！\n" +
                            "解决方法：\n" +
                            "1. 在 Inspector 中设置 'Test Text' 字段\n" +
                            "2. 或者配置 'Input Field' 并在输入框中输入文本\n" +
                            "3. 或者确保游戏窗口有输入焦点，然后输入文本再按触发键");
                    }
                }
            }
        }
        
        /// <summary>
        /// 开始监听
        /// </summary>
        public void StartListening()
        {
            IsListening = true;
            
            if (enableDebugLog)
            {
                Debug.Log("[KeyboardInputSimulator] 🎤 开始监听键盘输入");
            }
        }
        
        /// <summary>
        /// 停止监听
        /// </summary>
        public void StopListening()
        {
            IsListening = false;
            
            if (enableDebugLog)
            {
                Debug.Log("[KeyboardInputSimulator] 🛑 停止监听键盘输入");
            }
        }
    }
}

