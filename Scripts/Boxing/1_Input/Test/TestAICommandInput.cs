using UnityEngine;
using System.Collections.Generic;
using Boxing.Commands;
using Boxing.Character;
using Boxing.States;
using Boxing.Data;
using Boxing.Combat;
using BoxingAI.Input.Mapping;

namespace Boxing.Test
{
    /// <summary>
    /// AI 测试命令输入脚本
    /// 
    /// 用途：通过键盘按键快速测试 AI 角色的命令和状态，用于调试和测试
    /// 
    /// 使用方法：
    /// 1. 将此脚本挂载到场景中的任意 GameObject 上
    /// 2. 在 Inspector 中配置 AICharacterController 引用（可自动查找）
    /// 3. 【可选】创建 KeyBindingConfigSO 配置文件并分配，或使用默认按键映射
    /// 4. 运行游戏后，按对应按键即可触发命令或状态改变
    /// 
    /// 按键配置方式：
    /// - 方式1：创建 KeyBindingConfigSO 配置文件（推荐）
    ///   1. 在 Project 窗口中右键 → Create → Boxing → Test → KeyBindingConfig
    ///   2. 在配置文件中自定义按键映射
    ///   3. 在 TestAICommandInput 组件中引用此配置
    /// - 方式2：使用默认按键映射
    ///   1. 保持 KeyBindingConfig 为空
    ///   2. 启用 "Use Default Bindings" 选项
    /// 
    /// 默认按键映射（与玩家相同，但需要鼠标右键修饰）：
    /// - 鼠标右键 + Q: 左勾拳 (LeftHook)
    /// - 鼠标右键 + E: 右勾拳 (RightHook)
    /// - 鼠标右键 + R: 上勾拳 (Uppercut)
    /// - 鼠标右键 + F: 防御 (Block)
    /// - 鼠标右键 + 1: 左前踢 (LeftFrontKick)
    /// - 鼠标右键 + 2: 右前踢 (RightFrontKick)
    /// - 鼠标右键 + 3: 左回旋踢 (LeftRoundhouseKick)
    /// - 鼠标右键 + 4: 右回旋踢 (RightRoundhouseKick)
    /// - 鼠标右键 + H: 打招呼 (Hello)
    /// - 鼠标右键 + D: 街舞跳舞 (HipHopDancing)
    /// - 鼠标右键 + Space: 闪避 (Dodge)
    /// - 鼠标右键 + Tab: 拉开距离 (Reset)
    /// 
    /// 状态切换按键（功能键）：
    /// - F1: 切换到待机状态 (IdleState)
    /// - F2: 切换到攻击状态（需要先选择命令）
    /// - F3: 切换到防御状态 (BlockState)
    /// - F4: 切换到硬直状态 (StunState) - 仅用于测试
    /// </summary>
    public class TestAICommandInput : MonoBehaviour
    {
        #region Private Fields

        [Header("AI 角色引用")]
        [Tooltip("AI 角色控制器（自动查找或手动分配）")]
        [SerializeField] private AICharacterController m_AIController;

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

        [Tooltip("是否显示当前状态信息")]
        [SerializeField] private bool m_ShowStateInfo = true;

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

        /// <summary>
        /// 待发送的攻击命令配置（用于 F2 切换到攻击状态）
        /// </summary>
        private ActionConfigSO m_PendingAttackConfig;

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
            
            // 检查功能键（状态切换）
            HandleFunctionKeys();
        }

        private void OnGUI()
        {
            if (m_ShowKeyHints)
            {
                DrawKeyHints();
            }
            
            if (m_ShowStateInfo)
            {
                DrawStateInfo();
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 初始化组件引用
        /// </summary>
        private void Initialize()
        {
            // 自动查找 AICharacterController
            if (m_AIController == null)
            {
                m_AIController = FindObjectOfType<AICharacterController>();
                
                if (m_AIController == null)
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ 未找到 AICharacterController，请手动分配或在场景中添加");
                }
                else if (m_EnableDebugLog)
                {
                    Debug.Log("[TestAICommandInput] ✅ 自动找到 AICharacterController");
                }
            }

            // 自动查找 CommandFactory
            if (m_CommandFactory == null)
            {
                m_CommandFactory = FindObjectOfType<CommandFactory>();
                
                if (m_CommandFactory == null)
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ 未找到 CommandFactory，将尝试创建命令");
                }
                else if (m_EnableDebugLog)
                {
                    Debug.Log("[TestAICommandInput] ✅ 自动找到 CommandFactory");
                }
            }

            // 初始化按键绑定
            InitializeKeyBindings();

            if (m_EnableDebugLog)
            {
                Debug.Log("[TestAICommandInput] ✅ 初始化完成");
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
                    Debug.Log($"[TestAICommandInput] ✅ 已加载按键配置: {m_CurrentKeyBindings.Count} 个按键绑定");
                }
            }
            else if (m_UseDefaultBindings)
            {
                // 使用默认按键绑定（小键盘）
                m_CurrentKeyBindings = CreateDefaultBindings();
                
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[TestAICommandInput] ✅ 已使用默认按键配置: {m_CurrentKeyBindings.Count} 个按键绑定");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ 未配置按键绑定，且未启用默认配置");
                }
            }
        }

        /// <summary>
        /// 创建默认按键绑定（与玩家相同，但需要鼠标右键修饰）
        /// </summary>
        private List<KeyBinding> CreateDefaultBindings()
        {
            // 使用与玩家相同的按键映射，但需要鼠标右键配合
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
        /// 处理键盘输入（命令）
        /// </summary>
        private void HandleKeyboardInput()
        {
            // 检查鼠标右键是否被按下
            bool isRightMousePressed = UnityEngine.Input.GetMouseButton(1);
            
            if (!isRightMousePressed)
            {
                return; // 如果没有按下鼠标右键，不处理 AI 命令
            }

            // 遍历所有按键绑定，检查是否有按键被按下（需要同时按下鼠标右键）
            foreach (var binding in m_CurrentKeyBindings)
            {
                if (binding.IsEnabled && UnityEngine.Input.GetKeyDown(binding.Key))
                {
                    SendCommand(binding.CommandType);
                    break; // 一次只处理一个按键
                }
            }
        }

        /// <summary>
        /// 处理功能键（状态切换）
        /// </summary>
        private void HandleFunctionKeys()
        {
            // F1: 切换到待机状态
            if (UnityEngine.Input.GetKeyDown(KeyCode.F1))
            {
                ChangeToIdleState();
                m_LastKeyPressTime = Time.time;
            }
            
            // F2: 切换到攻击状态（使用上次选择的命令）
            if (UnityEngine.Input.GetKeyDown(KeyCode.F2))
            {
                if (m_PendingAttackConfig != null)
                {
                    ChangeToAttackState(m_PendingAttackConfig);
                }
                else
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ 未选择攻击命令，请先按命令按键（如小键盘1-8）");
                }
                m_LastKeyPressTime = Time.time;
            }
            
            // F3: 切换到防御状态
            if (UnityEngine.Input.GetKeyDown(KeyCode.F3))
            {
                ChangeToBlockState();
                m_LastKeyPressTime = Time.time;
            }
            
            // F4: 切换到硬直状态（仅用于测试）
            if (UnityEngine.Input.GetKeyDown(KeyCode.F4))
            {
                ChangeToStunState();
                m_LastKeyPressTime = Time.time;
            }
        }

        /// <summary>
        /// 发送命令
        /// </summary>
        /// <param name="commandType">命令类型</param>
        private void SendCommand(string commandType)
        {
            if (m_AIController == null || m_AIController.Character == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ AICharacterController 或 Character 未设置，无法发送命令");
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
                
                // 如果是攻击命令，保存配置用于 F2 切换状态
                if (command != null && IsAttackCommand(commandType))
                {
                    // 尝试从命令中获取 ActionConfigSO
                    // 注意：这需要根据实际的命令实现来调整
                    // 这里假设可以通过反射或其他方式获取
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ CommandFactory 未设置，无法创建命令");
                }
                return;
            }

            if (command == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[TestAICommandInput] ⚠️ 无法创建命令: {commandType}");
                }
                return;
            }

            // 发送命令到 AI 角色
            m_AIController.Character.CommandProcessor?.Enqueue(command);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[TestAICommandInput] ⌨️ 发送命令到 AI: {commandType} (按键触发)");
            }
        }

        /// <summary>
        /// 切换到待机状态
        /// </summary>
        private void ChangeToIdleState()
        {
            if (m_AIController == null || m_AIController.Character == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ AICharacterController 或 Character 未设置");
                return;
            }

            var character = m_AIController.Character;
            if (character.StateMachine == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ StateMachine 未设置");
                return;
            }

            IdleState idleState = new IdleState(character);
            bool changed = character.StateMachine.ChangeState(idleState);

            if (m_EnableDebugLog)
            {
                if (changed)
                {
                    Debug.Log("[TestAICommandInput] ✅ AI 已切换到待机状态");
                }
                else
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ 状态切换失败");
                }
            }
        }

        /// <summary>
        /// 切换到攻击状态
        /// </summary>
        /// <param name="actionConfig">动作配置</param>
        private void ChangeToAttackState(ActionConfigSO actionConfig)
        {
            if (m_AIController == null || m_AIController.Character == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ AICharacterController 或 Character 未设置");
                return;
            }

            if (actionConfig == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ ActionConfigSO 为空");
                return;
            }

            var character = m_AIController.Character;
            if (character.StateMachine == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ StateMachine 未设置");
                return;
            }

            AttackState attackState = new AttackState(character, actionConfig, character.StateMachine);
            bool changed = character.StateMachine.ChangeState(attackState);

            if (m_EnableDebugLog)
            {
                if (changed)
                {
                    Debug.Log($"[TestAICommandInput] ✅ AI 已切换到攻击状态: {actionConfig.name}");
                }
                else
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ 状态切换失败");
                }
            }
        }

        /// <summary>
        /// 切换到防御状态
        /// </summary>
        private void ChangeToBlockState()
        {
            if (m_AIController == null || m_AIController.Character == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ AICharacterController 或 Character 未设置");
                return;
            }

            var character = m_AIController.Character;
            if (character.StateMachine == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ StateMachine 未设置");
                return;
            }

            // 直接发送 Block 命令，让 CommandProcessor 处理状态切换
            SendCommand("Block");
        }

        /// <summary>
        /// 切换到硬直状态（仅用于测试）
        /// </summary>
        private void ChangeToStunState()
        {
            if (m_AIController == null || m_AIController.Character == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ AICharacterController 或 Character 未设置");
                return;
            }

            var character = m_AIController.Character;
            if (character.StateMachine == null)
            {
                Debug.LogWarning("[TestAICommandInput] ⚠️ StateMachine 未设置");
                return;
            }

            // 创建模拟的 HitResult（仅用于测试）
            HitResult testHitResult = new HitResult
            {
                Attacker = null,
                Target = character,
                BaseDamage = 10f,
                HitDirection = Vector3.forward,
                Impulse = 5f,
                IsCriticalHit = false,
                StunDuration = 2f  // 设置硬直持续时间
            };

            StunState stunState = new StunState(testHitResult);
            bool changed = character.StateMachine.ChangeState(stunState);

            if (m_EnableDebugLog)
            {
                if (changed)
                {
                    Debug.Log("[TestAICommandInput] ✅ AI 已切换到硬直状态（测试）");
                }
                else
                {
                    Debug.LogWarning("[TestAICommandInput] ⚠️ 状态切换失败");
                }
            }
        }

        /// <summary>
        /// 检查是否是攻击命令
        /// </summary>
        private bool IsAttackCommand(string commandType)
        {
            return commandType == "LeftHook" || 
                   commandType == "RightHook" || 
                   commandType == "Uppercut" ||
                   commandType == "LeftFrontKick" ||
                   commandType == "RightFrontKick" ||
                   commandType == "LeftRoundhouseKick" ||
                   commandType == "RightRoundhouseKick";
        }

        /// <summary>
        /// 绘制按键提示
        /// </summary>
        private void DrawKeyHints()
        {
            // 检查是否有按键绑定
            if (m_CurrentKeyBindings.Count == 0)
            {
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
            float boxHeight = 80 + (lineCount * 25); // 标题 + ALT提示 + 功能键提示 + 内容行
            float boxWidth = 600;

            // 绘制半透明背景框
            Color oldColor = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.7f);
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

            // 功能键样式
            GUIStyle functionKeyStyle = new GUIStyle(contentStyle);
            functionKeyStyle.normal.textColor = Color.green;
            functionKeyStyle.fontStyle = FontStyle.Bold;

            // 绘制标题
            GUI.Label(new Rect(15, 15, boxWidth - 20, 25), "=== AI 测试命令输入 ===", titleStyle);

            // 绘制鼠标右键提示
            GUIStyle mouseHintStyle = new GUIStyle(contentStyle);
            mouseHintStyle.normal.textColor = Color.magenta;
            mouseHintStyle.fontStyle = FontStyle.Bold;
            GUI.Label(new Rect(15, 40, boxWidth - 20, 20), "⚠️ 需要按住鼠标右键 + 对应按键", mouseHintStyle);

            // 绘制功能键提示
            GUI.Label(new Rect(15, 60, boxWidth - 20, 20), "功能键: F1(待机) F2(攻击) F3(防御) F4(硬直)", functionKeyStyle);

            // 动态生成并绘制按键提示文本
            float yPos = 85;
            float lineHeight = 22;
            float leftMargin = 15;
            float contentWidth = boxWidth - leftMargin * 2;

            for (int i = 0; i < m_CurrentKeyBindings.Count; i++)
            {
                var binding = m_CurrentKeyBindings[i];
                if (!binding.IsEnabled)
                {
                    continue;
                }

                string keyName = GetKeyDisplayName(binding.Key);
                string displayName = string.IsNullOrEmpty(binding.DisplayName) ? binding.CommandType : binding.DisplayName;
                
                // 按键名称样式（高亮，显示 ALT+按键）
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

                // 绘制按键和命令（在同一行，显示 鼠标右键+按键）
                GUI.Label(new Rect(xPos, currentYPos, 150, lineHeight), $"右键+{keyName}:", keyStyle);
                GUI.Label(new Rect(xPos + 150, currentYPos, 120, lineHeight), displayName, cmdStyle);
            }
        }

        /// <summary>
        /// 绘制状态信息
        /// </summary>
        private void DrawStateInfo()
        {
            if (m_AIController == null || m_AIController.Character == null)
            {
                return;
            }

            var character = m_AIController.Character;
            var stateMachine = character.StateMachine;
            
            if (stateMachine == null)
            {
                return;
            }

            IState currentState = stateMachine.GetCurrentState();
            string stateName = currentState != null ? currentState.GetType().Name : "未知";
            
            // 获取角色属性信息
            float health = character.HealthSystem != null ? character.HealthSystem.GetCurrentHealth() : 0f;
            float maxHealth = character.HealthSystem != null ? character.HealthSystem.GetMaxHealth() : 0f;
            float stamina = character.StaminaSystem != null ? character.StaminaSystem.GetCurrentStamina() : 0f;
            float maxStamina = character.StaminaSystem != null ? character.StaminaSystem.GetMaxStamina() : 0f;

            // 计算显示位置（右上角）
            float boxWidth = 250;
            float boxHeight = 120;
            float xPos = Screen.width - boxWidth - 10;
            float yPos = 10;

            // 绘制半透明背景框
            Color oldColor = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.7f);
            GUI.Box(new Rect(xPos, yPos, boxWidth, boxHeight), "");
            GUI.color = oldColor;

            // 样式
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.normal.textColor = Color.cyan;
            titleStyle.fontSize = 14;
            titleStyle.fontStyle = FontStyle.Bold;

            GUIStyle contentStyle = new GUIStyle(GUI.skin.label);
            contentStyle.normal.textColor = Color.white;
            contentStyle.fontSize = 12;

            GUIStyle stateStyle = new GUIStyle(contentStyle);
            stateStyle.normal.textColor = Color.yellow;
            stateStyle.fontStyle = FontStyle.Bold;

            // 绘制信息
            float lineHeight = 20;
            float margin = 5;
            float currentY = yPos + margin;

            GUI.Label(new Rect(xPos + margin, currentY, boxWidth - margin * 2, lineHeight), "=== AI 状态信息 ===", titleStyle);
            currentY += lineHeight;

            GUI.Label(new Rect(xPos + margin, currentY, boxWidth - margin * 2, lineHeight), $"状态: {stateName}", stateStyle);
            currentY += lineHeight;

            GUI.Label(new Rect(xPos + margin, currentY, boxWidth - margin * 2, lineHeight), 
                $"生命值: {health:F1} / {maxHealth:F1}", contentStyle);
            currentY += lineHeight;

            GUI.Label(new Rect(xPos + margin, currentY, boxWidth - margin * 2, lineHeight), 
                $"体力: {stamina:F1} / {maxStamina:F1}", contentStyle);
        }

        /// <summary>
        /// 获取按键的显示名称
        /// </summary>
        private string GetKeyDisplayName(KeyCode key)
        {
            // 特殊按键的显示名称
            switch (key)
            {
                case KeyCode.Keypad0: return "KP0";
                case KeyCode.Keypad1: return "KP1";
                case KeyCode.Keypad2: return "KP2";
                case KeyCode.Keypad3: return "KP3";
                case KeyCode.Keypad4: return "KP4";
                case KeyCode.Keypad5: return "KP5";
                case KeyCode.Keypad6: return "KP6";
                case KeyCode.Keypad7: return "KP7";
                case KeyCode.Keypad8: return "KP8";
                case KeyCode.Keypad9: return "KP9";
                case KeyCode.KeypadPlus: return "KP+";
                case KeyCode.KeypadMinus: return "KP-";
                case KeyCode.KeypadMultiply: return "KP*";
                case KeyCode.KeypadDivide: return "KP/";
                case KeyCode.KeypadEnter: return "KPEnter";
                case KeyCode.KeypadPeriod: return "KP.";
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

        /// <summary>
        /// 设置 AI 控制器引用（供外部调用）
        /// </summary>
        /// <param name="aiController">AI 控制器</param>
        public void SetAIController(AICharacterController aiController)
        {
            m_AIController = aiController;
        }

        #endregion
    }
}

