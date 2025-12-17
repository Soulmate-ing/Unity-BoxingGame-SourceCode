using UnityEngine;
using System.Collections.Generic;
using Boxing.Commands;
using Boxing.Character;
using BoxingAI.Input.Mapping;


namespace Boxing.Test
{
    /// <summary>
    /// 测试命令输入脚本
    /// 
    /// 用途：通过键盘按键快速测试各种命令，无需语音输入
    /// 
    /// 使用方法：
    /// 1. 将此脚本挂载到场景中的任意 GameObject 上
    /// 2. 在 Inspector 中配置 PlayerCharacterController 引用
    /// 3. 【可选】创建 KeyBindingConfigSO 配置文件并分配，或使用默认按键映射
    /// 4. 运行游戏后，按对应按键即可触发命令
    /// 
    /// 按键配置方式：
    /// - 方式1：创建 KeyBindingConfigSO 配置文件（推荐）
    ///   1. 在 Project 窗口中右键 → Create → Boxing → Test → KeyBindingConfig
    ///   2. 在配置文件中自定义按键映射
    ///   3. 在 TestCommandInput 组件中引用此配置
    /// - 方式2：使用默认按键映射
    ///   1. 保持 KeyBindingConfig 为空
    ///   2. 启用 "Use Default Bindings" 选项
    /// 
    /// 默认按键映射：
    /// - Q: 左勾拳 (LeftHook)
    /// - E: 右勾拳 (RightHook)
    /// - R: 上勾拳 (Uppercut)
    /// - F: 防御 (Block)
    /// - 1: 左前踢 (LeftFrontKick)
    /// - 2: 右前踢 (RightFrontKick)
    /// - 3: 左回旋踢 (LeftRoundhouseKick)
    /// - 4: 右回旋踢 (RightRoundhouseKick)
    /// - H: 打招呼 (Hello)
    /// - D: 街舞跳舞 (HipHopDancing)
    /// - Space: 闪避 (Dodge)
    /// - Tab: 拉开距离 (Reset)
    /// </summary>
    public class TestCommandInput : MonoBehaviour
    {
        #region Private Fields

        [Header("角色引用")]
        [Tooltip("玩家角色控制器（自动查找或手动分配）")]
        [SerializeField] private PlayerCharacterController m_PlayerController;

        [Header("命令工厂")]
        [Tooltip("命令工厂（自动查找或手动分配）")]
        [SerializeField] private CommandFactory m_CommandFactory;

        [Header("按键配置")]
        [Tooltip("按键绑定配置（如果为空，将使用默认按键映射）")]
        [SerializeField] private KeyBindingConfigSO m_KeyBindingConfig;

        [Tooltip("是否使用默认按键配置（当 KeyBindingConfig 为空时）")]
        [SerializeField] private bool m_UseDefaultBindings = true;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;

        [Tooltip("是否显示按键提示")]
        [SerializeField] private bool m_ShowKeyHints = true;

        /// <summary>
        /// 按键防抖时间（秒）
        /// </summary>
        private float m_KeyCooldown = 0.1f;

        /// <summary>
        /// 上次按键时间记录
        /// </summary>
        private float m_LastKeyPressTime = 0f;

        /// <summary>
        /// 当前使用的按键绑定列表
        /// </summary>
        private List<KeyBinding> m_CurrentKeyBindings = new List<KeyBinding>();

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            Initialize();
        }

        private void Update()
        {
            // 按键防抖检查
            if (Time.time - m_LastKeyPressTime < m_KeyCooldown)
            {
                return;
            }

            // 检查并处理按键输入
            HandleKeyboardInput();
        }

        private void OnGUI()
        {
            if (m_ShowKeyHints)
            {
                DrawKeyHints();
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 初始化组件引用
        /// </summary>
        private void Initialize()
        {
            // 自动查找 PlayerCharacterController
            if (m_PlayerController == null)
            {
                m_PlayerController = FindObjectOfType<PlayerCharacterController>();
                
                if (m_PlayerController == null)
                {
                    Debug.LogWarning("[TestCommandInput] ⚠️ 未找到 PlayerCharacterController，请手动分配或在场景中添加");
                }
                else if (m_EnableDebugLog)
                {
                    Debug.Log("[TestCommandInput] ✅ 自动找到 PlayerCharacterController");
                }
            }

            // 自动查找 CommandFactory
            if (m_CommandFactory == null)
            {
                m_CommandFactory = FindObjectOfType<CommandFactory>();
                
                if (m_CommandFactory == null)
                {
                    Debug.LogWarning("[TestCommandInput] ⚠️ 未找到 CommandFactory，将尝试创建命令");
                }
                else if (m_EnableDebugLog)
                {
                    Debug.Log("[TestCommandInput] ✅ 自动找到 CommandFactory");
                }
            }

            // 初始化按键绑定
            InitializeKeyBindings();

            if (m_EnableDebugLog)
            {
                Debug.Log("[TestCommandInput] ✅ 初始化完成");
            }
        }

        /// <summary>
        /// 初始化按键绑定
        /// </summary>
        private void InitializeKeyBindings()
        {
            m_CurrentKeyBindings.Clear();

            if (m_KeyBindingConfig != null)
            {
                // 使用配置的按键绑定
                m_CurrentKeyBindings = m_KeyBindingConfig.GetEnabledBindings();
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[TestCommandInput] ✅ 已加载按键配置: {m_CurrentKeyBindings.Count} 个按键绑定");
                }
            }
            else if (m_UseDefaultBindings)
            {
                // 使用默认按键绑定
                m_CurrentKeyBindings = CreateDefaultBindings();
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[TestCommandInput] ✅ 已使用默认按键配置: {m_CurrentKeyBindings.Count} 个按键绑定");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[TestCommandInput] ⚠️ 未配置按键绑定，且未启用默认配置");
                }
            }
        }

        /// <summary>
        /// 创建默认按键绑定
        /// </summary>
        private List<KeyBinding> CreateDefaultBindings()
        {
            List<KeyBinding> defaultBindings = new List<KeyBinding>
            {
                new KeyBinding(KeyCode.Q, "LeftHook", "左勾拳"),
                new KeyBinding(KeyCode.E, "RightHook", "右勾拳"),
                new KeyBinding(KeyCode.R, "Uppercut", "上勾拳"),
                new KeyBinding(KeyCode.F, "Block", "防御"),
                new KeyBinding(KeyCode.Alpha1, "LeftFrontKick", "左前踢"),
                new KeyBinding(KeyCode.Alpha2, "RightFrontKick", "右前踢"),
                new KeyBinding(KeyCode.Alpha3, "LeftRoundhouseKick", "左回旋踢"),
                new KeyBinding(KeyCode.Alpha4, "RightRoundhouseKick", "右回旋踢"),
                new KeyBinding(KeyCode.H, "Hello", "打招呼"),
                new KeyBinding(KeyCode.D, "HipHopDancing", "街舞跳舞"),
                new KeyBinding(KeyCode.Space, "Dodge", "闪避"),
                new KeyBinding(KeyCode.Tab, "Reset", "拉开距离")
            };

            return defaultBindings;
        }

        /// <summary>
        /// 处理键盘输入
        /// </summary>
        private void HandleKeyboardInput()
        {
            // 遍历所有按键绑定，检查是否有按键被按下
            foreach (var binding in m_CurrentKeyBindings)
            {
                if (binding.IsKeyDown())
                {
                    SendCommand(binding.CommandType);
                    break; // 一次只处理一个按键
                }
            }
        }

        /// <summary>
        /// 发送命令
        /// </summary>
        /// <param name="commandType">命令类型</param>
        private void SendCommand(string commandType)
        {
            if (m_PlayerController == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[TestCommandInput] ⚠️ PlayerCharacterController 未设置，无法发送命令");
                }
                return;
            }

            // 更新按键时间
            m_LastKeyPressTime = Time.time;

            // 创建命令
            ICommand command = null;

            if (m_CommandFactory != null)
            {
                // 使用 CommandFactory 创建命令
                command = m_CommandFactory.CreateCommand(commandType);
            }
            else
            {
                // 如果没有 CommandFactory，尝试直接创建（需要 ActionConfigSO）
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[TestCommandInput] ⚠️ CommandFactory 未设置，无法创建命令");
                }
                return;
            }

            if (command == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[TestCommandInput] ⚠️ 无法创建命令: {commandType}");
                }
                return;
            }

            // 发送命令
            m_PlayerController.SendCommand(command);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[TestCommandInput] ⌨️ 发送命令: {commandType} (按键触发)");
            }
        }

        /// <summary>
        /// 绘制按键提示
        /// </summary>
        private void DrawKeyHints()
        {
            // 检查是否有按键绑定
            if (m_CurrentKeyBindings.Count == 0)
            {
                // 即使没有按键绑定，也显示提示信息
                GUIStyle warningStyle = new GUIStyle(GUI.skin.label);
                warningStyle.normal.textColor = Color.yellow;
                warningStyle.fontSize = 14;
                warningStyle.fontStyle = FontStyle.Bold;
                
                GUI.Box(new Rect(10, 10, 400, 50), "");
                GUI.Label(new Rect(15, 15, 390, 40), "⚠️ 未配置按键绑定\n请检查 KeyBindingConfig 或启用 Use Default Bindings", warningStyle);
                return;
            }

            // 计算需要的显示区域大小
            int itemsPerLine = 3;
            int lineCount = Mathf.CeilToInt((float)m_CurrentKeyBindings.Count / itemsPerLine);
            float boxHeight = 40 + (lineCount * 25); // 标题 + 内容行
            float boxWidth = 600;

            // 绘制半透明背景框
            Color oldColor = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.7f); // 半透明黑色背景
            GUI.Box(new Rect(10, 10, boxWidth, boxHeight), "");
            GUI.color = oldColor;

            // 标题样式
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.normal.textColor = Color.cyan;
            titleStyle.fontSize = 16;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.alignment = TextAnchor.UpperLeft;

            // 内容样式
            GUIStyle contentStyle = new GUIStyle(GUI.skin.label);
            contentStyle.normal.textColor = Color.white;
            contentStyle.fontSize = 14;
            contentStyle.fontStyle = FontStyle.Normal;
            contentStyle.alignment = TextAnchor.UpperLeft;

            // 绘制标题
            GUI.Label(new Rect(15, 15, boxWidth - 20, 25), "=== 测试命令输入 ===", titleStyle);

            // 动态生成并绘制按键提示文本
            float yPos = 40;
            float lineHeight = 22;
            float leftMargin = 15;
            float contentWidth = boxWidth - leftMargin * 2;

            for (int i = 0; i < m_CurrentKeyBindings.Count; i++)
            {
                var binding = m_CurrentKeyBindings[i];
                if (!binding.IsEnabled)
                {
                    continue; // 跳过禁用的按键绑定
                }

                string keyName = GetKeyDisplayName(binding.Key);
                string displayName = string.IsNullOrEmpty(binding.DisplayName) ? binding.CommandType : binding.DisplayName;
                
                // 按键名称样式（高亮）
                GUIStyle keyStyle = new GUIStyle(contentStyle);
                keyStyle.normal.textColor = Color.yellow;
                keyStyle.fontStyle = FontStyle.Bold;
                
                // 命令名称样式
                GUIStyle cmdStyle = new GUIStyle(contentStyle);
                cmdStyle.normal.textColor = Color.white;

                // 计算当前行和列
                int row = i / itemsPerLine;
                int col = i % itemsPerLine;
                float xPos = leftMargin + (col * (contentWidth / itemsPerLine));
                float currentYPos = yPos + (row * lineHeight);

                // 绘制按键和命令（在同一行）
                GUI.Label(new Rect(xPos, currentYPos, 80, lineHeight), $"{keyName}:", keyStyle);
                GUI.Label(new Rect(xPos + 80, currentYPos, 120, lineHeight), displayName, cmdStyle);
            }
        }

        /// <summary>
        /// 获取按键的显示名称
        /// </summary>
        private string GetKeyDisplayName(KeyCode key)
        {
            // 特殊按键的显示名称
            switch (key)
            {
                case KeyCode.Alpha0: return "0";
                case KeyCode.Alpha1: return "1";
                case KeyCode.Alpha2: return "2";
                case KeyCode.Alpha3: return "3";
                case KeyCode.Alpha4: return "4";
                case KeyCode.Alpha5: return "5";
                case KeyCode.Alpha6: return "6";
                case KeyCode.Alpha7: return "7";
                case KeyCode.Alpha8: return "8";
                case KeyCode.Alpha9: return "9";
                case KeyCode.Space: return "Space";
                case KeyCode.Tab: return "Tab";
                case KeyCode.Return: return "Enter";
                case KeyCode.Escape: return "Esc";
                default: return key.ToString();
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 手动发送命令（供外部调用）
        /// </summary>
        /// <param name="commandType">命令类型</param>
        public void SendCommandManually(string commandType)
        {
            SendCommand(commandType);
        }

        #endregion
    }
}

