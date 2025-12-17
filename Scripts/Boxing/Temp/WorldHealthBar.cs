using UnityEngine;
using UnityEngine.UI;
using Boxing.Character;
using Boxing.Combat;

namespace Boxing.Temp
{
    /// <summary>
    /// 世界空间血条和体力条（临时脚本）
    /// 
    /// 用途：在角色头顶显示血条，在角色身旁显示竖立的体力条，用于快速测试和展示
    /// 
    /// 使用方法：
    /// 1. 将此脚本挂载到 PlayerCharacterController 或 AICharacterController 上
    /// 2. 脚本会自动创建世界空间的Canvas和血条/体力条UI
    /// 3. 血条和体力条会跟随角色移动并实时更新
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        #region Private Fields

        [Header("血条配置")]
        [Tooltip("血条在角色头顶的偏移高度")]
        [SerializeField] private float m_HeightOffset = 2.5f;

        [Tooltip("血条宽度")]
        [SerializeField] private float m_BarWidth = 2f;

        [Tooltip("血条高度")]
        [SerializeField] private float m_BarHeight = 0.2f;

        [Tooltip("是否显示血条数值")]
        [SerializeField] private bool m_ShowHealthValue = true;

        [Header("体力条配置")]
        [Tooltip("是否显示体力条")]
        [SerializeField] private bool m_ShowStaminaBar = true;

        [Tooltip("体力条在角色右侧的偏移距离")]
        [SerializeField] private float m_StaminaBarOffsetX = 1.5f;

        [Tooltip("体力条在角色头顶的偏移高度（与血条对齐）")]
        [SerializeField] private float m_StaminaBarHeightOffset = 2.5f;

        [Tooltip("体力条宽度")]
        [SerializeField] private float m_StaminaBarWidth = 0.15f;

        [Tooltip("体力条高度")]
        [SerializeField] private float m_StaminaBarHeight = 1.5f;

        [Tooltip("是否显示体力条数值")]
        [SerializeField] private bool m_ShowStaminaValue = true;

        [Header("颜色设置")]
        [Tooltip("满血时的颜色")]
        [SerializeField] private Color m_FullHealthColor = Color.green;

        [Tooltip("半血时的颜色")]
        [SerializeField] private Color m_HalfHealthColor = Color.yellow;

        [Tooltip("低血时的颜色")]
        [SerializeField] private Color m_LowHealthColor = Color.red;

        [Tooltip("背景颜色")]
        [SerializeField] private Color m_BackgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);

        /// <summary>
        /// 角色控制器引用
        /// </summary>
        private PlayerCharacterController m_PlayerController;
        private AICharacterController m_AIController;

        /// <summary>
        /// 角色逻辑引用
        /// </summary>
        private CharacterBase m_Character;

        /// <summary>
        /// 世界空间Canvas
        /// </summary>
        private Canvas m_WorldCanvas;

        /// <summary>
        /// 血条背景
        /// </summary>
        private Image m_BackgroundImage;

        /// <summary>
        /// 血条填充
        /// </summary>
        private Image m_FillImage;

        /// <summary>
        /// 血条文本
        /// </summary>
        private Text m_HealthValueText;

        /// <summary>
        /// 血条RectTransform
        /// </summary>
        private RectTransform m_HealthBarRectTransform;

        /// <summary>
        /// 体力条Canvas
        /// </summary>
        private Canvas m_StaminaCanvas;

        /// <summary>
        /// 体力条背景
        /// </summary>
        private Image m_StaminaBackgroundImage;

        /// <summary>
        /// 体力条填充
        /// </summary>
        private Image m_StaminaFillImage;

        /// <summary>
        /// 体力条文本
        /// </summary>
        private Text m_StaminaValueText;

        /// <summary>
        /// 体力条RectTransform
        /// </summary>
        private RectTransform m_StaminaBarRectTransform;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // 获取角色控制器
            m_PlayerController = GetComponent<PlayerCharacterController>();
            if (m_PlayerController == null)
            {
                m_AIController = GetComponent<AICharacterController>();
            }

            if (m_PlayerController == null && m_AIController == null)
            {
                Debug.LogError($"[WorldHealthBar] ❌ 未找到 PlayerCharacterController 或 AICharacterController！组件: {gameObject.name}");
                enabled = false;
                return;
            }

            // 获取CharacterBase
            m_Character = m_PlayerController != null ? m_PlayerController.Character : m_AIController.Character;
            if (m_Character == null)
            {
                Debug.Log($"[WorldHealthBar] CharacterBase 未初始化，将在 Start 中重试");
            }
        }

        private void Start()
        {
            // 如果Awake中未获取到，再次尝试
            if (m_Character == null)
            {
                m_Character = m_PlayerController != null ? m_PlayerController.Character : m_AIController.Character;
            }

            if (m_Character == null)
            {
                Debug.LogError($"[WorldHealthBar] ❌ 无法获取 CharacterBase！组件: {gameObject.name}");
                enabled = false;
                return;
            }

            // 创建血条UI
            CreateHealthBar();

            // 创建体力条UI
            if (m_ShowStaminaBar)
            {
                CreateStaminaBar();
            }
        }

        private void LateUpdate()
        {
            if (m_Character == null)
            {
                return;
            }

            // 更新血条位置和数值
            if (m_WorldCanvas != null)
            {
                UpdateHealthBarPosition();
                UpdateHealthBarValue();
            }

            // 更新体力条位置和数值
            if (m_ShowStaminaBar && m_StaminaCanvas != null)
            {
                UpdateStaminaBarPosition();
                UpdateStaminaBarValue();
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 创建血条UI
        /// </summary>
        private void CreateHealthBar()
        {
            // 1. 创建世界空间Canvas
            GameObject canvasObj = new GameObject("WorldHealthBarCanvas");
            canvasObj.transform.SetParent(transform);
            canvasObj.transform.localPosition = Vector3.zero;

            m_WorldCanvas = canvasObj.AddComponent<Canvas>();
            m_WorldCanvas.renderMode = RenderMode.WorldSpace;
            m_WorldCanvas.worldCamera = Camera.main;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            GraphicRaycaster raycaster = canvasObj.AddComponent<GraphicRaycaster>();

            // 2. 设置Canvas大小
            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(m_BarWidth, m_BarHeight);
            canvasRect.localScale = Vector3.one * 0.01f; // 世界空间需要缩放

            // 3. 创建背景
            GameObject backgroundObj = new GameObject("Background");
            backgroundObj.transform.SetParent(canvasObj.transform, false);

            m_BackgroundImage = backgroundObj.AddComponent<Image>();
            m_BackgroundImage.color = m_BackgroundColor;

            RectTransform backgroundRect = backgroundObj.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.sizeDelta = Vector2.zero;
            backgroundRect.anchoredPosition = Vector2.zero;

            // 4. 创建填充条
            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(backgroundObj.transform, false);

            m_FillImage = fillObj.AddComponent<Image>();
            m_FillImage.color = m_FullHealthColor;
            m_FillImage.type = Image.Type.Filled;
            m_FillImage.fillMethod = Image.FillMethod.Horizontal;

            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            fillRect.anchoredPosition = Vector2.zero;

            m_HealthBarRectTransform = canvasRect;

            // 5. 创建文本（可选）
            if (m_ShowHealthValue)
            {
                GameObject textObj = new GameObject("HealthValueText");
                textObj.transform.SetParent(canvasObj.transform, false);

                m_HealthValueText = textObj.AddComponent<Text>();
                // 【修复】Unity 不再支持 Arial.ttf，使用 LegacyRuntime.ttf
                m_HealthValueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                m_HealthValueText.fontSize = 20;
                m_HealthValueText.color = Color.white;
                m_HealthValueText.alignment = TextAnchor.MiddleCenter;
                m_HealthValueText.horizontalOverflow = HorizontalWrapMode.Overflow;
                m_HealthValueText.verticalOverflow = VerticalWrapMode.Overflow;

                RectTransform textRect = textObj.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;
                textRect.anchoredPosition = Vector2.zero;
            }

            Debug.Log($"[WorldHealthBar] ✅ 血条UI已创建 - {m_Character.Name}");
        }

        /// <summary>
        /// 创建体力条UI
        /// </summary>
        private void CreateStaminaBar()
        {
            // 1. 创建世界空间Canvas
            GameObject canvasObj = new GameObject("WorldStaminaBarCanvas");
            canvasObj.transform.SetParent(transform);
            canvasObj.transform.localPosition = Vector3.zero;

            m_StaminaCanvas = canvasObj.AddComponent<Canvas>();
            m_StaminaCanvas.renderMode = RenderMode.WorldSpace;
            m_StaminaCanvas.worldCamera = Camera.main;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            GraphicRaycaster raycaster = canvasObj.AddComponent<GraphicRaycaster>();

            // 2. 设置Canvas大小（竖立方向：高度 > 宽度）
            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(m_StaminaBarWidth, m_StaminaBarHeight);
            canvasRect.localScale = Vector3.one * 0.01f; // 世界空间需要缩放

            // 3. 创建背景
            GameObject backgroundObj = new GameObject("StaminaBackground");
            backgroundObj.transform.SetParent(canvasObj.transform, false);

            m_StaminaBackgroundImage = backgroundObj.AddComponent<Image>();
            m_StaminaBackgroundImage.color = m_BackgroundColor;

            RectTransform backgroundRect = backgroundObj.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.sizeDelta = Vector2.zero;
            backgroundRect.anchoredPosition = Vector2.zero;

            // 4. 创建填充条（竖立方向，从下往上填充）
            GameObject fillObj = new GameObject("StaminaFill");
            fillObj.transform.SetParent(backgroundObj.transform, false);

            m_StaminaFillImage = fillObj.AddComponent<Image>();
            m_StaminaFillImage.color = new Color(0.2f, 0.6f, 1f, 1f); // 蓝色，表示体力
            m_StaminaFillImage.type = Image.Type.Filled;
            m_StaminaFillImage.fillMethod = Image.FillMethod.Vertical; // 竖立填充
            m_StaminaFillImage.fillOrigin = 0; // 从下往上填充

            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            fillRect.anchoredPosition = Vector2.zero;

            m_StaminaBarRectTransform = canvasRect;

            // 5. 创建文本（可选）
            if (m_ShowStaminaValue)
            {
                GameObject textObj = new GameObject("StaminaValueText");
                textObj.transform.SetParent(canvasObj.transform, false);

                m_StaminaValueText = textObj.AddComponent<Text>();
                m_StaminaValueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                m_StaminaValueText.fontSize = 16;
                m_StaminaValueText.color = Color.white;
                m_StaminaValueText.alignment = TextAnchor.MiddleCenter;
                m_StaminaValueText.horizontalOverflow = HorizontalWrapMode.Overflow;
                m_StaminaValueText.verticalOverflow = VerticalWrapMode.Overflow;

                RectTransform textRect = textObj.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;
                textRect.anchoredPosition = Vector2.zero;
            }

            Debug.Log($"[WorldHealthBar] ✅ 体力条UI已创建 - {m_Character.Name}");
        }

        /// <summary>
        /// 更新血条位置（跟随角色头顶）
        /// </summary>
        private void UpdateHealthBarPosition()
        {
            if (m_HealthBarRectTransform == null)
            {
                return;
            }

            // 计算头顶位置
            Vector3 headPosition = transform.position + Vector3.up * m_HeightOffset;

            // 设置Canvas位置
            m_HealthBarRectTransform.position = headPosition;

            // 面向摄像机
            if (Camera.main != null)
            {
                m_HealthBarRectTransform.LookAt(Camera.main.transform);
                m_HealthBarRectTransform.Rotate(0, 180, 0); // 翻转180度，让文字正面朝向摄像机
            }
        }

        /// <summary>
        /// 更新体力条位置（跟随角色身旁）
        /// </summary>
        private void UpdateStaminaBarPosition()
        {
            if (m_StaminaBarRectTransform == null)
            {
                return;
            }

            // 计算角色右侧位置（使用角色的右方向）
            Vector3 rightOffset = transform.right * m_StaminaBarOffsetX;
            Vector3 staminaPosition = transform.position + rightOffset + Vector3.up * m_StaminaBarHeightOffset;

            // 设置Canvas位置
            m_StaminaBarRectTransform.position = staminaPosition;

            // 面向摄像机
            if (Camera.main != null)
            {
                m_StaminaBarRectTransform.LookAt(Camera.main.transform);
                m_StaminaBarRectTransform.Rotate(0, 180, 0); // 翻转180度，让文字正面朝向摄像机
            }
        }

        /// <summary>
        /// 更新血条数值
        /// </summary>
        private void UpdateHealthBarValue()
        {
            if (m_Character == null || m_Character.HealthSystem == null)
            {
                return;
            }

            HealthSystem healthSystem = m_Character.HealthSystem;
            float currentHealth = healthSystem.GetCurrentHealth();
            float maxHealth = healthSystem.GetMaxHealth();
            float healthPercentage = healthSystem.GetHealthPercentage();

            // 更新填充条
            if (m_FillImage != null)
            {
                m_FillImage.fillAmount = healthPercentage;

                // 根据生命值百分比改变颜色
                if (healthPercentage > 0.5f)
                {
                    m_FillImage.color = Color.Lerp(m_HalfHealthColor, m_FullHealthColor, (healthPercentage - 0.5f) * 2f);
                }
                else
                {
                    m_FillImage.color = Color.Lerp(m_LowHealthColor, m_HalfHealthColor, healthPercentage * 2f);
                }
            }

            // 更新文本
            if (m_HealthValueText != null)
            {
                m_HealthValueText.text = $"{currentHealth:F0}/{maxHealth:F0}";
            }
        }

        /// <summary>
        /// 更新体力条数值
        /// </summary>
        private void UpdateStaminaBarValue()
        {
            if (m_Character == null || m_Character.StaminaSystem == null)
            {
                return;
            }

            StaminaSystem staminaSystem = m_Character.StaminaSystem;
            float currentStamina = staminaSystem.GetCurrentStamina();
            float maxStamina = staminaSystem.GetMaxStamina();
            float staminaPercentage = staminaSystem.GetStaminaPercentage();

            // 更新填充条（竖立方向，从下往上填充）
            if (m_StaminaFillImage != null)
            {
                m_StaminaFillImage.fillAmount = staminaPercentage;

                // 根据体力值百分比改变颜色
                // 满体力：蓝色，半体力：黄色，低体力：红色
                if (staminaPercentage > 0.5f)
                {
                    // 从黄色渐变到蓝色
                    Color fullColor = new Color(0.2f, 0.6f, 1f, 1f); // 蓝色
                    Color halfColor = new Color(1f, 0.8f, 0.2f, 1f); // 黄色
                    m_StaminaFillImage.color = Color.Lerp(halfColor, fullColor, (staminaPercentage - 0.5f) * 2f);
                }
                else
                {
                    // 从红色渐变到黄色
                    Color lowColor = new Color(1f, 0.2f, 0.2f, 1f); // 红色
                    Color halfColor = new Color(1f, 0.8f, 0.2f, 1f); // 黄色
                    m_StaminaFillImage.color = Color.Lerp(lowColor, halfColor, staminaPercentage * 2f);
                }
            }

            // 更新文本
            if (m_StaminaValueText != null)
            {
                m_StaminaValueText.text = $"{currentStamina:F0}/{maxStamina:F0}";
            }
        }

        #endregion

        #region Editor

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 在编辑器中实时更新颜色（如果UI已创建）
            if (Application.isPlaying)
            {
                if (m_FillImage != null)
                {
                    UpdateHealthBarValue();
                }
                if (m_StaminaFillImage != null)
                {
                    UpdateStaminaBarValue();
                }
            }
        }
#endif

        #endregion
    }
}

