#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Boxing.Character;
using Boxing.Combat;
using Boxing.States;
using Boxing.Commands;
using System.Collections.Generic;

namespace Boxing.Character.Editor
{
    /// <summary>
    /// CharacterBase 属性检测器窗口
    /// 
    /// 职责：检测并显示场景中所有角色的完整属性信息，包括状态、体力、生命值等。
    /// 
    /// 此编辑器工具用于测试和调试，可以实时查看所有角色的：
    /// - 基础属性（CharacterStats）
    /// - 运行时属性（当前生命值、体力值）
    /// - 状态机状态（当前状态、上一个状态）
    /// - 体力系统状态
    /// - 冷却系统状态
    /// - 命令处理器状态
    /// </summary>
    public class CharacterBaseInspectorWindow : EditorWindow
    {
        #region Private Fields
        
        /// <summary>
        /// 是否自动刷新（运行时）
        /// </summary>
        private bool m_AutoRefresh = true;
        
        /// <summary>
        /// 刷新间隔（秒）
        /// </summary>
        private float m_RefreshInterval = 0.1f;
        
        /// <summary>
        /// 上次刷新时间
        /// </summary>
        private double m_LastRefreshTime = 0f;
        
        /// <summary>
        /// 滚动位置
        /// </summary>
        private Vector2 m_ScrollPosition = Vector2.zero;
        
        /// <summary>
        /// 是否展开所有角色
        /// </summary>
        private bool m_ExpandAll = false;
        
        /// <summary>
        /// 每个角色的展开状态
        /// </summary>
        private Dictionary<string, bool> m_CharacterExpanded = new Dictionary<string, bool>();
        
        #endregion
        
        #region Menu Item
        
        // [MenuItem("Boxing/角色属性检测器")] // 已禁用：此窗口已被移除
        // public static void ShowWindow()
        // {
        //     CharacterBaseInspectorWindow window = GetWindow<CharacterBaseInspectorWindow>("角色属性检测器");
        //     window.minSize = new Vector2(600, 400);
        //     window.Show();
        // }
        
        #endregion
        
        #region Unity Editor Callbacks
        
        private void OnGUI()
        {
            // 标题
            GUILayout.Label("角色属性检测器", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            
            // 控制面板
            DrawControlPanel();
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            EditorGUILayout.Space();
            
            // 角色列表
            DrawCharacterList();
        }
        
        private void Update()
        {
            // 自动刷新（仅在运行时）
            if (Application.isPlaying && m_AutoRefresh)
            {
                double currentTime = EditorApplication.timeSinceStartup;
                if (currentTime - m_LastRefreshTime >= m_RefreshInterval)
                {
                    m_LastRefreshTime = currentTime;
                    Repaint();
                }
            }
        }
        
        #endregion
        
        #region Draw Methods
        
        /// <summary>
        /// 绘制控制面板
        /// </summary>
        private void DrawControlPanel()
        {
            EditorGUILayout.BeginHorizontal();
            
            // 自动刷新开关
            m_AutoRefresh = EditorGUILayout.Toggle("自动刷新", m_AutoRefresh);
            
            // 刷新间隔
            EditorGUILayout.LabelField("刷新间隔:", GUILayout.Width(80));
            m_RefreshInterval = EditorGUILayout.Slider(m_RefreshInterval, 0.05f, 1.0f);
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            
            // 手动刷新按钮
            if (GUILayout.Button("手动刷新", GUILayout.Height(25)))
            {
                Repaint();
            }
            
            // 展开/折叠所有
            if (GUILayout.Button(m_ExpandAll ? "折叠所有" : "展开所有", GUILayout.Height(25)))
            {
                m_ExpandAll = !m_ExpandAll;
                // 更新所有角色的展开状态
                List<PlayerCharacterController> players = new List<PlayerCharacterController>(FindObjectsByType<PlayerCharacterController>(FindObjectsSortMode.None));
                List<AICharacterController> ais = new List<AICharacterController>(FindObjectsByType<AICharacterController>(FindObjectsSortMode.None));
                
                foreach (var player in players)
                {
                    if (player.Character != null)
                    {
                        m_CharacterExpanded[player.Character.Name] = m_ExpandAll;
                    }
                }
                
                foreach (var ai in ais)
                {
                    if (ai.Character != null)
                    {
                        m_CharacterExpanded[ai.Character.Name] = m_ExpandAll;
                    }
                }
            }
            
            EditorGUILayout.EndHorizontal();
            
            // 提示信息
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("⚠️ 请在运行时使用此工具查看角色属性", MessageType.Warning);
            }
            else
            {
                EditorGUILayout.HelpBox("✅ 运行时模式 - 实时显示角色属性", MessageType.Info);
            }
        }
        
        /// <summary>
        /// 绘制角色列表
        /// </summary>
        private void DrawCharacterList()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("场景中未检测到运行中的角色（需要在运行时查看）", MessageType.Info);
                return;
            }
            
            // 查找所有角色控制器
            PlayerCharacterController[] players = FindObjectsByType<PlayerCharacterController>(FindObjectsSortMode.None);
            AICharacterController[] ais = FindObjectsByType<AICharacterController>(FindObjectsSortMode.None);
            
            if (players.Length == 0 && ais.Length == 0)
            {
                EditorGUILayout.HelpBox("场景中未找到任何角色控制器（PlayerCharacterController 或 AICharacterController）", MessageType.Warning);
                return;
            }
            
            // 开始滚动视图
            m_ScrollPosition = EditorGUILayout.BeginScrollView(m_ScrollPosition);
            
            // 绘制玩家角色
            foreach (var player in players)
            {
                if (player.Character != null)
                {
                    DrawCharacterInfo(player.Character, "玩家", player.gameObject);
                }
            }
            
            // 绘制 AI 角色
            foreach (var ai in ais)
            {
                if (ai.Character != null)
                {
                    DrawCharacterInfo(ai.Character, "AI", ai.gameObject);
                }
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        /// <summary>
        /// 绘制单个角色的信息
        /// </summary>
        private void DrawCharacterInfo(CharacterBase character, string characterType, GameObject gameObject)
        {
            if (character == null)
            {
                return;
            }
            
            string characterName = character.Name;
            bool isExpanded = m_CharacterExpanded.ContainsKey(characterName) ? m_CharacterExpanded[characterName] : false;
            
            // 角色标题（可折叠）
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            EditorGUILayout.BeginHorizontal();
            
            // 折叠/展开按钮
            string foldoutLabel = $"{(isExpanded ? "▼" : "▶")} {characterType}: {characterName}";
            isExpanded = EditorGUILayout.Foldout(isExpanded, foldoutLabel, true);
            m_CharacterExpanded[characterName] = isExpanded;
            
            // GameObject 选择按钮
            if (GUILayout.Button("选择", GUILayout.Width(50)))
            {
                Selection.activeGameObject = gameObject;
                EditorGUIUtility.PingObject(gameObject);
            }
            
            EditorGUILayout.EndHorizontal();
            
            if (isExpanded)
            {
                EditorGUI.indentLevel++;
                
                // 1. 基础信息
                DrawBasicInfo(character);
                
                EditorGUILayout.Space();
                
                // 2. 角色属性（CharacterStats）
                DrawCharacterStats(character);
                
                EditorGUILayout.Space();
                
                // 3. 状态机信息
                DrawStateMachineInfo(character);
                
                EditorGUILayout.Space();
                
                // 4. 体力系统信息
                DrawStaminaSystemInfo(character);
                
                EditorGUILayout.Space();
                
                // 5. 冷却系统信息
                DrawCooldownSystemInfo(character);
                
                EditorGUILayout.Space();
                
                // 6. 命令处理器信息
                DrawCommandProcessorInfo(character);
                
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
        
        /// <summary>
        /// 绘制基础信息
        /// </summary>
        private void DrawBasicInfo(CharacterBase character)
        {
            EditorGUILayout.LabelField("基础信息", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("角色名称:", character.Name);
            EditorGUILayout.LabelField("角色类型:", character.GetType().Name);
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制角色属性（CharacterStats）
        /// </summary>
        private void DrawCharacterStats(CharacterBase character)
        {
            if (character.Stats == null)
            {
                EditorGUILayout.HelpBox("角色属性未初始化", MessageType.Warning);
                return;
            }
            
            CharacterStats stats = character.Stats;
            
            EditorGUILayout.LabelField("角色属性 (CharacterStats)", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 运行时属性
            EditorGUILayout.LabelField("运行时属性", EditorStyles.miniLabel);
            EditorGUI.indentLevel++;
            
            // 生命值（带进度条）- 【修复】使用 HealthSystem
            if (character.HealthSystem != null)
            {
                float currentHealth = character.HealthSystem.GetCurrentHealth();
                float maxHealth = character.HealthSystem.GetMaxHealth();
                float healthPercent = character.HealthSystem.GetHealthPercentage();
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"生命值: {currentHealth:F1} / {maxHealth:F1}", GUILayout.Width(200));
                Rect healthRect = GUILayoutUtility.GetRect(200, 18);
                EditorGUI.ProgressBar(healthRect, healthPercent, $"{healthPercent * 100:F1}%");
                EditorGUILayout.EndHorizontal();
            }
            else
            {
                EditorGUILayout.HelpBox("生命值系统未初始化", MessageType.Warning);
            }
            
            // 体力值（带进度条）- 【修复】使用 StaminaSystem
            if (character.StaminaSystem != null)
            {
                float currentStamina = character.StaminaSystem.GetCurrentStamina();
                float maxStamina = character.StaminaSystem.GetMaxStamina();
                float staminaPercent = character.StaminaSystem.GetStaminaPercentage();
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"体力值: {currentStamina:F1} / {maxStamina:F1}", GUILayout.Width(200));
                Rect staminaRect = GUILayoutUtility.GetRect(200, 18);
                EditorGUI.ProgressBar(staminaRect, staminaPercent, $"{staminaPercent * 100:F1}%");
                EditorGUILayout.EndHorizontal();
            }
            else
            {
                EditorGUILayout.HelpBox("体力系统未初始化", MessageType.Warning);
            }
            
            // KO 状态 - 【修复】使用 HealthSystem
            if (character.HealthSystem != null)
            {
                EditorGUILayout.LabelField("KO 状态:", character.HealthSystem.IsKO() ? "是" : "否");
            }
            else
            {
                EditorGUILayout.LabelField("KO 状态:", "未知");
            }
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
            
            // 基础属性
            EditorGUILayout.LabelField("基础属性", EditorStyles.miniLabel);
            EditorGUI.indentLevel++;
            
            EditorGUILayout.LabelField($"最大生命值: {stats.MaxHealth:F1}");
            EditorGUILayout.LabelField($"最大体力值: {stats.MaxStamina:F1}");
            EditorGUILayout.LabelField($"体力恢复速率: {stats.StaminaRecoveryRate:F1}/秒");
            EditorGUILayout.LabelField($"基础攻击力: {stats.BaseAttack:F1}");
            EditorGUILayout.LabelField($"基础防御力: {stats.BaseDefense:F1}");
            EditorGUILayout.LabelField($"攻击速度: {stats.AttackSpeed:F2}x");
            EditorGUILayout.LabelField($"移动速度: {stats.MovementSpeed:F1}");
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
            
            // 状态抗性
            EditorGUILayout.LabelField("状态抗性", EditorStyles.miniLabel);
            EditorGUI.indentLevel++;
            
            EditorGUILayout.LabelField($"硬直抗性: {stats.StunResistance * 100:F1}%");
            EditorGUILayout.LabelField($"击倒抗性: {stats.KnockdownResistance * 100:F1}%");
            
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
            
            // 特殊属性
            EditorGUILayout.LabelField("特殊属性", EditorStyles.miniLabel);
            EditorGUI.indentLevel++;
            
            EditorGUILayout.LabelField($"暴击率: {stats.CriticalChance * 100:F1}%");
            EditorGUILayout.LabelField($"暴击倍率: {stats.CriticalMultiplier:F1}x");
            
            EditorGUI.indentLevel--;
            
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制状态机信息
        /// </summary>
        private void DrawStateMachineInfo(CharacterBase character)
        {
            if (character.StateMachine == null)
            {
                EditorGUILayout.HelpBox("状态机未初始化", MessageType.Warning);
                return;
            }
            
            EditorGUILayout.LabelField("状态机 (StateMachine)", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            IState currentState = character.StateMachine.GetCurrentState();
            string currentStateName = currentState != null ? currentState.GetType().Name : "null";
            
            EditorGUILayout.LabelField("当前状态:", currentStateName);
            
            // 如果是 AttackState，显示额外信息
            if (currentState is AttackState attackState)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.LabelField($"动作配置: {attackState.Config?.name ?? "null"}");
                EditorGUILayout.LabelField($"已执行时间: {attackState.ElapsedTime:F2}秒");
                EditorGUILayout.LabelField($"动作进度: {attackState.Progress * 100:F1}%");
                EditorGUI.indentLevel--;
            }
            
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制体力系统信息
        /// </summary>
        private void DrawStaminaSystemInfo(CharacterBase character)
        {
            if (character.StaminaSystem == null)
            {
                EditorGUILayout.HelpBox("体力系统未初始化", MessageType.Warning);
                return;
            }
            
            EditorGUILayout.LabelField("体力系统 (StaminaSystem)", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            float currentStamina = character.StaminaSystem.GetCurrentStamina();
            float maxStamina = character.StaminaSystem.GetMaxStamina();
            float staminaPercent = maxStamina > 0 ? currentStamina / maxStamina : 0f;
            
            EditorGUILayout.LabelField($"当前体力: {currentStamina:F1} / {maxStamina:F1}");
            
            // 体力进度条
            Rect rect = GUILayoutUtility.GetRect(200, 18);
            EditorGUI.ProgressBar(rect, staminaPercent, $"{staminaPercent * 100:F1}%");
            
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制冷却系统信息
        /// </summary>
        private void DrawCooldownSystemInfo(CharacterBase character)
        {
            if (character.CooldownSystem == null)
            {
                EditorGUILayout.HelpBox("冷却系统未初始化", MessageType.Warning);
                return;
            }
            
            EditorGUILayout.LabelField("冷却系统 (CooldownSystem)", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 使用反射获取冷却字典（仅编辑器模式）
            var cooldownSystemType = character.CooldownSystem.GetType();
            var cooldownsField = cooldownSystemType.GetField("_cooldowns", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (cooldownsField != null)
            {
                var cooldowns = cooldownsField.GetValue(character.CooldownSystem) as System.Collections.Generic.Dictionary<string, float>;
                
                if (cooldowns != null && cooldowns.Count > 0)
                {
                    EditorGUILayout.LabelField($"冷却中的动作数量: {cooldowns.Count}", EditorStyles.miniLabel);
                    EditorGUI.indentLevel++;
                    
                    float currentTime = Time.time;
                    foreach (var kvp in cooldowns)
                    {
                        float remaining = Mathf.Max(0f, kvp.Value - currentTime);
                        if (remaining > 0f)
                        {
                            EditorGUILayout.LabelField($"{kvp.Key}: {remaining:F2}秒");
                        }
                    }
                    
                    EditorGUI.indentLevel--;
                }
                else
                {
                    EditorGUILayout.LabelField("当前无冷却中的动作", EditorStyles.miniLabel);
                }
            }
            else
            {
                EditorGUILayout.LabelField("冷却系统已初始化", EditorStyles.miniLabel);
            }
            
            EditorGUILayout.EndVertical();
        }
        
        /// <summary>
        /// 绘制命令处理器信息
        /// </summary>
        private void DrawCommandProcessorInfo(CharacterBase character)
        {
            if (character.CommandProcessor == null)
            {
                EditorGUILayout.HelpBox("命令处理器未初始化", MessageType.Warning);
                return;
            }
            
            EditorGUILayout.LabelField("命令处理器 (CommandProcessor)", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            // 使用反射获取命令处理器内部状态（仅编辑器模式）
            var processorType = character.CommandProcessor.GetType();
            
            // 获取当前命令
            var currentActionField = processorType.GetField("_currentAction", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (currentActionField != null)
            {
                var currentCommand = currentActionField.GetValue(character.CommandProcessor) as ICommand;
                if (currentCommand != null)
                {
                    EditorGUILayout.LabelField("当前执行命令:", currentCommand.Id);
                    EditorGUILayout.LabelField($"优先级: {currentCommand.Priority}");
                    EditorGUILayout.LabelField($"体力消耗: {currentCommand.StaminaCost}");
                    EditorGUILayout.LabelField($"冷却时间: {currentCommand.Cooldown}秒");
                }
                else
                {
                    EditorGUILayout.LabelField("当前执行命令: 无", EditorStyles.miniLabel);
                }
            }
            
            EditorGUILayout.Space();
            
            // 获取命令队列
            var queueField = processorType.GetField("_commandQueue", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (queueField != null)
            {
                var queue = queueField.GetValue(character.CommandProcessor);
                if (queue != null)
                {
                    var queueType = queue.GetType();
                    var isEmptyProperty = queueType.GetProperty("IsEmpty");
                    var countProperty = queueType.GetProperty("Count");
                    var getCommandIdsMethod = queueType.GetMethod("GetCommandIds");
                    
                    if (isEmptyProperty != null)
                    {
                        bool isEmpty = (bool)isEmptyProperty.GetValue(queue);
                        EditorGUILayout.LabelField($"命令队列: {(isEmpty ? "空" : "有命令等待")}", EditorStyles.miniLabel);
                        
                        if (!isEmpty && countProperty != null)
                        {
                            int count = (int)countProperty.GetValue(queue);
                            EditorGUILayout.LabelField($"队列中命令数量: {count}", EditorStyles.miniLabel);
                            
                            // 显示队列中的命令ID
                            if (getCommandIdsMethod != null)
                            {
                                var commandIds = getCommandIdsMethod.Invoke(queue, null) as List<string>;
                                if (commandIds != null && commandIds.Count > 0)
                                {
                                    EditorGUI.indentLevel++;
                                    foreach (var commandId in commandIds)
                                    {
                                        EditorGUILayout.LabelField($"- {commandId}", EditorStyles.miniLabel);
                                    }
                                    EditorGUI.indentLevel--;
                                }
                            }
                        }
                    }
                }
            }
            
            EditorGUILayout.EndVertical();
        }
        
        #endregion
    }
}
#endif

