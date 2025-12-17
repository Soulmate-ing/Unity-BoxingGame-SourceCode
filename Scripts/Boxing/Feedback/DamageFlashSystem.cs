using UnityEngine;
using System.Collections;
using Boxing.Events;
using Boxing.Character;

namespace Boxing.Feedback
{
    /// <summary>
    /// 受击闪光系统 (Layer IV - Presentation Layer)
    /// 
    /// 职责：监听受击事件，通过操作材质的 Emission 属性，让角色短暂变红发光。
    /// 
    /// 核心原理：
    /// - 使用 MaterialPropertyBlock (MPB) 技术高效修改材质属性，避免创建材质实例
    /// - 通过修改 Shader 的 _EmissionColor 属性实现发光效果
    /// - 受击时短暂变红发光，提升打击感（Juice）
    /// 
    /// 注意事项：
    /// - 角色材质必须支持 Emission 属性（Standard 或 URP Lit Shader）
    /// - 材质球的 Emission 颜色应设置为黑色（RGB 0,0,0），代码会动态修改
    /// - 使用 HDR 颜色可以获得更强的发光效果
    /// </summary>
    public class DamageFlashSystem : MonoBehaviour
    {
        #region Private Fields

        [Header("核心引用")]
        [Tooltip("需要变色的角色引用（用于过滤事件）")]
        [SerializeField] private CharacterBase m_Character;

        [Tooltip("需要变色的渲染器列表（把角色的 MeshRenderer/SkinnedMeshRenderer 拖进来）")]
        [SerializeField] private Renderer[] m_TargetRenderers;

        [Header("闪光配置")]
        [Tooltip("闪光颜色（建议使用 HDR 颜色以获得更强的发光效果）")]
        [ColorUsage(false, true)] // 启用 HDR 颜色拾取器
        [SerializeField] private Color m_FlashColor = new Color(1f, 0.2f, 0.2f, 3f); // 默认带高强度的红色

        [Tooltip("闪光持续时间（秒）")]
        [SerializeField, Range(0.01f, 1.0f)]
        private float m_FlashDuration = 0.15f;

        [Tooltip("最小伤害阈值：太小的伤害不闪光")]
        [SerializeField, Range(0f, 10f)]
        private float m_MinDamageThreshold = 1.0f;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = false;

        /// <summary>
        /// 用于高效修改材质属性的代码块
        /// 使用 MPB 可以在不创建新材质实例的情况下修改渲染属性
        /// </summary>
        private MaterialPropertyBlock m_PropBlock;

        /// <summary>
        /// Shader 中 Emission 颜色的属性 ID
        /// 标准 Shader 通常使用 "_EmissionColor"
        /// </summary>
        private int m_EmissionColorID;

        /// <summary>
        /// 当前是否正在闪光的标记
        /// 用于管理协程，防止重复触发
        /// </summary>
        private Coroutine m_FlashRoutine;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // 初始化 MPB 和属性 ID
            m_PropBlock = new MaterialPropertyBlock();
            // 大多数标准 Shader 使用这个名字，如果是自定义 Shader 需要确认属性名
            m_EmissionColorID = Shader.PropertyToID("_EmissionColor");
        }

        private void Start()
        {
            Initialize();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<HitEvent>(OnHitReceived);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HitEvent>(OnHitReceived);
        }

        #endregion

        #region Initialization

        /// <summary>
        /// 初始化组件
        /// </summary>
        private void Initialize()
        {
            // 1. 自动查找 CharacterBase（如果未分配）
            if (m_Character == null)
            {
                var playerController = GetComponent<PlayerCharacterController>();
                if (playerController != null)
                {
                    m_Character = playerController.Character;
                }
                else
                {
                    var aiController = GetComponent<AICharacterController>();
                    if (aiController != null)
                    {
                        m_Character = aiController.Character;
                    }
                }

                if (m_Character == null && m_EnableDebugLog)
                {
                    Debug.LogWarning("[DamageFlashSystem] ⚠️ 未找到 CharacterBase，请手动分配");
                }
            }

            // 2. 自动查找渲染器（如果未分配）
            if (m_TargetRenderers == null || m_TargetRenderers.Length == 0)
            {
                // 尝试自动查找所有 SkinnedMeshRenderer 和 MeshRenderer
                var skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();
                var meshRenderers = GetComponentsInChildren<MeshRenderer>();

                int totalCount = skinnedRenderers.Length + meshRenderers.Length;
                if (totalCount > 0)
                {
                    m_TargetRenderers = new Renderer[totalCount];
                    int index = 0;
                    foreach (var renderer in skinnedRenderers)
                    {
                        m_TargetRenderers[index++] = renderer;
                    }
                    foreach (var renderer in meshRenderers)
                    {
                        m_TargetRenderers[index++] = renderer;
                    }

                    if (m_EnableDebugLog)
                    {
                        Debug.Log($"[DamageFlashSystem] ✅ 自动找到 {totalCount} 个渲染器");
                    }
                }
                else if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[DamageFlashSystem] ⚠️ 未找到任何渲染器，请手动分配 Target Renderers");
                }
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// 受击事件处理器
        /// </summary>
        /// <param name="e">受击事件</param>
        private void OnHitReceived(HitEvent e)
        {
            // 1. 过滤：只处理自己的受击
            if (m_Character == null || e.Target != m_Character)
            {
                return;
            }

            // 2. 过滤：检查 HitResult 是否存在
            if (e.HitResult == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[DamageFlashSystem] ⚠️ HitEvent.HitResult 为空，无法执行闪光");
                }
                return;
            }

            // 3. 过滤：伤害太小不处理
            if (e.HitResult.BaseDamage < m_MinDamageThreshold)
            {
                return;
            }

            // 4. 触发闪光
            Flash();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 手动触发闪光效果（用于测试或特殊场景）
        /// </summary>
        public void Flash()
        {
            // 如果上一次闪光还没结束，先停止它，重新开始新的闪光
            if (m_FlashRoutine != null)
            {
                StopCoroutine(m_FlashRoutine);
            }
            m_FlashRoutine = StartCoroutine(FlashProcess());
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 闪光处理协程
        /// </summary>
        private IEnumerator FlashProcess()
        {
            // --- 阶段 A: 开启发光 ---

            // 设置 MPB 的颜色属性
            m_PropBlock.SetColor(m_EmissionColorID, m_FlashColor);

            // 将 MPB 应用到所有目标渲染器上
            foreach (var renderer in m_TargetRenderers)
            {
                if (renderer != null)
                {
                    renderer.SetPropertyBlock(m_PropBlock);
                }
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[DamageFlashSystem] ✨ 开始闪光 - 颜色: {m_FlashColor}, 持续时间: {m_FlashDuration:F2}秒");
            }

            // 等待指定时间（使用 Realtime 确保不受时间暂停/慢放影响）
            yield return new WaitForSecondsRealtime(m_FlashDuration);

            // --- 阶段 B: 关闭发光 ---

            // 将颜色设置回黑色（不发光）
            m_PropBlock.SetColor(m_EmissionColorID, Color.black);

            // 重新应用 MPB
            foreach (var renderer in m_TargetRenderers)
            {
                if (renderer != null)
                {
                    renderer.SetPropertyBlock(m_PropBlock);
                }
            }

            if (m_EnableDebugLog)
            {
                Debug.Log("[DamageFlashSystem] ✨ 闪光结束");
            }

            m_FlashRoutine = null;
        }

        #endregion

        #region Editor Validation

        /// <summary>
        /// 在编辑器中验证属性 ID（用于调试）
        /// </summary>
        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                m_EmissionColorID = Shader.PropertyToID("_EmissionColor");
            }
        }

        #endregion
    }
}

