using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using Boxing.Manager;

namespace Boxing.Editor
{
    /// <summary>
    /// 角色属性UI生成器
    /// 一键生成角色属性显示的UI界面
    /// </summary>
    public class CharacterStatsUIGenerator : EditorWindow
    {
        private GameObject m_ParentCanvas;
        private bool m_CreateNewCanvas = true;
        private bool m_IncludeHealthBar = true;
        private bool m_IncludeStaminaBar = true;
        private bool m_IncludeBasicStats = true;
        private bool m_IncludeCombatStats = true;
        private bool m_IncludeMovementStats = true;
        private bool m_IncludeResistanceStats = true;
        private bool m_IncludeSpecialStats = true;
        private bool m_IncludeRuntimeStatus = true;
        private Vector2 m_UIPosition = new Vector2(20, 20);
        private Vector2 m_UISize = new Vector2(400, 600);

        [MenuItem("Boxing/角色/生成角色属性UI")]
        public static void ShowWindow()
        {
            CharacterStatsUIGenerator window = GetWindow<CharacterStatsUIGenerator>("角色属性UI生成器");
            window.minSize = new Vector2(400, 500);
            window.Show();
        }

        private void OnGUI()
        {
            GUILayout.Label("角色属性UI生成器", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            // Canvas设置
            EditorGUILayout.LabelField("Canvas设置", EditorStyles.boldLabel);
            m_CreateNewCanvas = EditorGUILayout.Toggle("创建新Canvas", m_CreateNewCanvas);
            
            if (!m_CreateNewCanvas)
            {
                m_ParentCanvas = (GameObject)EditorGUILayout.ObjectField("父Canvas", m_ParentCanvas, typeof(GameObject), true);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("UI内容选择", EditorStyles.boldLabel);

            m_IncludeHealthBar = EditorGUILayout.Toggle("生命值条", m_IncludeHealthBar);
            m_IncludeStaminaBar = EditorGUILayout.Toggle("体力值条", m_IncludeStaminaBar);
            m_IncludeBasicStats = EditorGUILayout.Toggle("基础属性", m_IncludeBasicStats);
            m_IncludeCombatStats = EditorGUILayout.Toggle("战斗属性", m_IncludeCombatStats);
            m_IncludeMovementStats = EditorGUILayout.Toggle("移动属性", m_IncludeMovementStats);
            m_IncludeResistanceStats = EditorGUILayout.Toggle("抗性属性", m_IncludeResistanceStats);
            m_IncludeSpecialStats = EditorGUILayout.Toggle("特殊属性", m_IncludeSpecialStats);
            m_IncludeRuntimeStatus = EditorGUILayout.Toggle("运行时状态", m_IncludeRuntimeStatus);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("UI位置和大小", EditorStyles.boldLabel);
            m_UIPosition = EditorGUILayout.Vector2Field("位置", m_UIPosition);
            m_UISize = EditorGUILayout.Vector2Field("大小", m_UISize);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("点击下方按钮生成角色属性UI界面。\nUI将自动绑定到CharacterStatsViewer组件。", MessageType.Info);

            if (GUILayout.Button("生成角色属性UI", GUILayout.Height(40)))
            {
                GenerateUI();
            }
        }

        private void GenerateUI()
        {
            // 创建或获取Canvas
            Canvas canvas = null;
            if (m_CreateNewCanvas)
            {
                GameObject canvasObj = new GameObject("CharacterStatsCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObj.AddComponent<CanvasScaler>();
                canvasObj.AddComponent<GraphicRaycaster>();
            }
            else if (m_ParentCanvas != null)
            {
                canvas = m_ParentCanvas.GetComponent<Canvas>();
                if (canvas == null)
                {
                    EditorUtility.DisplayDialog("错误", "选择的GameObject没有Canvas组件！", "确定");
                    return;
                }
            }
            else
            {
                canvas = FindObjectOfType<Canvas>();
                if (canvas == null)
                {
                    EditorUtility.DisplayDialog("错误", "场景中没有Canvas，请创建或选择一个Canvas！", "确定");
                    return;
                }
            }

            // 创建主面板
            GameObject panelObj = new GameObject("CharacterStatsPanel");
            panelObj.transform.SetParent(canvas.transform, false);
            RectTransform panelRect = panelObj.AddComponent<RectTransform>();
            panelRect.anchoredPosition = m_UIPosition;
            panelRect.sizeDelta = m_UISize;

            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0f, 0f, 0f, 0.8f); // 半透明黑色背景

            // 添加VerticalLayoutGroup
            VerticalLayoutGroup layoutGroup = panelObj.AddComponent<VerticalLayoutGroup>();
            layoutGroup.spacing = 10f;
            layoutGroup.padding = new RectOffset(10, 10, 10, 10);
            layoutGroup.childControlHeight = false;
            layoutGroup.childControlWidth = true;

            ContentSizeFitter sizeFitter = panelObj.AddComponent<ContentSizeFitter>();
            sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            float yOffset = -20f;

            // 标题
            CreateTextElement(panelObj, "标题", "角色属性", 24, FontStyles.Bold, new Vector2(0, yOffset));
            yOffset -= 40f;

            // 生命值条
            if (m_IncludeHealthBar)
            {
                CreateHealthBar(panelObj, ref yOffset);
            }

            // 体力值条
            if (m_IncludeStaminaBar)
            {
                CreateStaminaBar(panelObj, ref yOffset);
            }

            // 基础属性
            if (m_IncludeBasicStats)
            {
                CreateSection(panelObj, "基础属性", new string[] { "最大生命值", "最大体力值", "体力恢复速率" }, ref yOffset);
            }

            // 战斗属性
            if (m_IncludeCombatStats)
            {
                CreateSection(panelObj, "战斗属性", new string[] { "基础攻击力", "基础防御力", "攻击速度" }, ref yOffset);
            }

            // 移动属性
            if (m_IncludeMovementStats)
            {
                CreateSection(panelObj, "移动属性", new string[] { "移动速度", "旋转速度", "移动体力消耗" }, ref yOffset);
            }

            // 抗性属性
            if (m_IncludeResistanceStats)
            {
                CreateSection(panelObj, "抗性属性", new string[] { "硬直抗性", "击倒抗性" }, ref yOffset);
            }

            // 特殊属性
            if (m_IncludeSpecialStats)
            {
                CreateSection(panelObj, "特殊属性", new string[] { "暴击率", "暴击倍率" }, ref yOffset);
            }

            // 运行时状态
            if (m_IncludeRuntimeStatus)
            {
                CreateSection(panelObj, "运行时状态", new string[] { "当前状态", "生命值百分比", "体力百分比" }, ref yOffset);
            }

            // 添加CharacterStatsViewer组件（如果不存在）
            CharacterStatsViewer viewer = FindObjectOfType<CharacterStatsViewer>();
            if (viewer == null)
            {
                GameObject viewerObj = new GameObject("CharacterStatsViewer");
                viewer = viewerObj.AddComponent<CharacterStatsViewer>();
            }

            // 标记场景为已修改
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("完成", "角色属性UI已生成！", "确定");
        }

        private void CreateTextElement(GameObject parent, string name, string text, int fontSize, FontStyles style, Vector2 position)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent.transform, false);

            TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
            textComponent.text = text;
            textComponent.fontSize = fontSize;
            textComponent.fontStyle = style;
            textComponent.color = Color.white;
            textComponent.alignment = TextAlignmentOptions.Left;

            RectTransform rect = textObj.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(m_UISize.x - 20, fontSize + 10);
        }

        private void CreateHealthBar(GameObject parent, ref float yOffset)
        {
            GameObject healthBarObj = new GameObject("HealthBar");
            healthBarObj.transform.SetParent(parent.transform, false);

            RectTransform rect = healthBarObj.AddComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0, yOffset);
            rect.sizeDelta = new Vector2(m_UISize.x - 20, 30);

            // 背景
            Image bgImage = healthBarObj.AddComponent<Image>();
            bgImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);

            // 填充条
            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(healthBarObj.transform, false);
            RectTransform fillRect = fillObj.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.sizeDelta = Vector2.zero;
            fillRect.anchoredPosition = Vector2.zero;

            Image fillImage = fillObj.AddComponent<Image>();
            fillImage.color = Color.red;

            // 文本
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(healthBarObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
            textComponent.text = "生命值: 100 / 100 (100%)";
            textComponent.fontSize = 14;
            textComponent.color = Color.white;
            textComponent.alignment = TextAlignmentOptions.Center;

            yOffset -= 40f;
        }

        private void CreateStaminaBar(GameObject parent, ref float yOffset)
        {
            GameObject staminaBarObj = new GameObject("StaminaBar");
            staminaBarObj.transform.SetParent(parent.transform, false);

            RectTransform rect = staminaBarObj.AddComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0, yOffset);
            rect.sizeDelta = new Vector2(m_UISize.x - 20, 30);

            // 背景
            Image bgImage = staminaBarObj.AddComponent<Image>();
            bgImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);

            // 填充条
            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(staminaBarObj.transform, false);
            RectTransform fillRect = fillObj.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.sizeDelta = Vector2.zero;
            fillRect.anchoredPosition = Vector2.zero;

            Image fillImage = fillObj.AddComponent<Image>();
            fillImage.color = Color.yellow;

            // 文本
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(staminaBarObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
            textComponent.text = "体力值: 100 / 100 (100%)";
            textComponent.fontSize = 14;
            textComponent.color = Color.white;
            textComponent.alignment = TextAlignmentOptions.Center;

            yOffset -= 40f;
        }

        private void CreateSection(GameObject parent, string sectionName, string[] statNames, ref float yOffset)
        {
            // 章节标题
            CreateTextElement(parent, $"{sectionName}Title", $"【{sectionName}】", 16, FontStyles.Bold, new Vector2(0, yOffset));
            yOffset -= 30f;

            // 属性项
            foreach (string statName in statNames)
            {
                GameObject statObj = new GameObject(statName);
                statObj.transform.SetParent(parent.transform, false);

                RectTransform rect = statObj.AddComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(0, yOffset);
                rect.sizeDelta = new Vector2(m_UISize.x - 20, 20);

                TextMeshProUGUI textComponent = statObj.AddComponent<TextMeshProUGUI>();
                textComponent.text = $"{statName}: --";
                textComponent.fontSize = 14;
                textComponent.color = Color.white;
                textComponent.alignment = TextAlignmentOptions.Left;

                yOffset -= 25f;
            }

            yOffset -= 10f; // 章节间距
        }
    }
}

