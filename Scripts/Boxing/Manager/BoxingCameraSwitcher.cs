using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using TMPro;

namespace Boxing.Manager
{
    /// <summary>
    /// 游戏相机切换管理器
    /// 
    /// 职责：
    /// - 管理多个相机
    /// - 提供快捷键切换相机功能
    /// - 支持循环切换
    /// - 显示当前相机名称（可选）
    /// - 支持平滑过渡（可选）
    /// 
    /// 注意：为避免与Unity渲染管线包中的CameraSwitcher冲突，使用BoxingCameraSwitcher命名
    /// </summary>
    public class BoxingCameraSwitcher : MonoBehaviour
    {
        #region 单例模式

        private static BoxingCameraSwitcher s_Instance;
        public static BoxingCameraSwitcher Instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = FindObjectOfType<BoxingCameraSwitcher>();
                    if (s_Instance == null)
                    {
                        GameObject go = new GameObject("BoxingCameraSwitcher");
                        s_Instance = go.AddComponent<BoxingCameraSwitcher>();
                        DontDestroyOnLoad(go);
                    }
                }
                return s_Instance;
            }
        }

        #endregion

        #region 配置字段

        [Header("相机列表")]
        [Tooltip("所有可切换的相机列表（按顺序）")]
        [SerializeField] private List<Camera> m_Cameras = new List<Camera>();

        [Header("切换设置")]
        [Tooltip("当前激活的相机索引")]
        [SerializeField] private int m_CurrentCameraIndex = 0;

        [Tooltip("是否循环切换（到达最后一个后回到第一个）")]
        [SerializeField] private bool m_LoopSwitch = true;

        [Tooltip("切换相机时的过渡时间（秒）。0 = 立即切换")]
        [Range(0f, 2f)]
        [SerializeField] private float m_TransitionDuration = 0f;

        [Header("快捷键设置")]
        [Tooltip("切换到下一个相机的快捷键")]
        [SerializeField] private KeyCode m_NextCameraKey = KeyCode.Tab;

        [Tooltip("切换到上一个相机的快捷键")]
        [SerializeField] private KeyCode m_PreviousCameraKey = KeyCode.LeftShift;

        [Tooltip("是否启用数字键快速切换（1-9对应相机1-9）")]
        [SerializeField] private bool m_EnableNumberKeySwitch = true;

        [Header("UI显示")]
        [Tooltip("显示当前相机名称的文本（可选）")]
        [SerializeField] private TextMeshProUGUI m_CameraNameText;

        [Tooltip("相机名称显示持续时间（秒）。0 = 一直显示")]
        [SerializeField] private float m_CameraNameDisplayDuration = 2f;

        [Tooltip("相机名称显示动画时间（秒）")]
        [SerializeField] private float m_CameraNameFadeDuration = 0.3f;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;

        #endregion

        #region 私有字段

        private float m_CameraNameDisplayTimer = 0f;
        private CanvasGroup m_CameraNameCanvasGroup;
        private bool m_IsTransitioning = false;

        #endregion

        #region 属性

        /// <summary>
        /// 当前激活的相机
        /// </summary>
        public Camera CurrentCamera
        {
            get
            {
                if (m_CurrentCameraIndex >= 0 && m_CurrentCameraIndex < m_Cameras.Count)
                {
                    return m_Cameras[m_CurrentCameraIndex];
                }
                return null;
            }
        }

        /// <summary>
        /// 当前相机索引
        /// </summary>
        public int CurrentCameraIndex
        {
            get => m_CurrentCameraIndex;
            set
            {
                if (value >= 0 && value < m_Cameras.Count)
                {
                    SwitchToCamera(value);
                }
            }
        }

        /// <summary>
        /// 相机数量
        /// </summary>
        public int CameraCount => m_Cameras.Count;

        #endregion

        #region Unity生命周期

        private void Awake()
        {
            if (s_Instance != null && s_Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // 确保不会与Unity渲染管线包的CameraSwitcher冲突
            if (GetComponent<UnityEngine.Rendering.CameraSwitcher>() != null)
            {
                Debug.LogWarning("[BoxingCameraSwitcher] ⚠️ 检测到Unity渲染管线包的CameraSwitcher组件，建议移除以避免冲突");
            }
        }

        private void Start()
        {
            // 自动查找场景中的所有相机（如果列表为空）
            if (m_Cameras.Count == 0)
            {
                AutoFindCameras();
            }

            // 初始化相机状态
            InitializeCameras();

            // 初始化UI
            InitializeUI();
        }

        private void Update()
        {
            // 处理快捷键输入
            HandleInput();

            // 更新UI显示
            UpdateUI();
        }

        #endregion

        #region 初始化方法

        /// <summary>
        /// 自动查找场景中的所有相机
        /// </summary>
        private void AutoFindCameras()
        {
            Camera[] allCameras = FindObjectsOfType<Camera>();
            m_Cameras = allCameras.ToList();

            if (m_EnableDebugLog)
            {
                Debug.Log($"[BoxingCameraSwitcher] ✅ 自动找到 {m_Cameras.Count} 个相机");
            }
        }

        /// <summary>
        /// 初始化相机状态
        /// </summary>
        private void InitializeCameras()
        {
            if (m_Cameras.Count == 0)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[BoxingCameraSwitcher] ⚠️ 相机列表为空！");
                }
                return;
            }

            // 确保索引有效
            m_CurrentCameraIndex = Mathf.Clamp(m_CurrentCameraIndex, 0, m_Cameras.Count - 1);

            // 激活第一个相机，禁用其他相机
            for (int i = 0; i < m_Cameras.Count; i++)
            {
                if (m_Cameras[i] != null)
                {
                    m_Cameras[i].enabled = (i == m_CurrentCameraIndex);
                    m_Cameras[i].gameObject.SetActive(m_Cameras[i].enabled);
                }
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[BoxingCameraSwitcher] ✅ 初始化完成，当前相机: {GetCameraName(m_CurrentCameraIndex)}");
            }
        }

        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            if (m_CameraNameText != null)
            {
                // 获取或创建CanvasGroup用于淡入淡出
                m_CameraNameCanvasGroup = m_CameraNameText.GetComponent<CanvasGroup>();
                if (m_CameraNameCanvasGroup == null)
                {
                    m_CameraNameCanvasGroup = m_CameraNameText.gameObject.AddComponent<CanvasGroup>();
                }

                // 初始隐藏
                m_CameraNameCanvasGroup.alpha = 0f;
                m_CameraNameText.text = "";
            }
        }

        #endregion

        #region 输入处理

        /// <summary>
        /// 处理输入
        /// </summary>
        private void HandleInput()
        {
            if (m_IsTransitioning)
            {
                return; // 切换中，忽略输入
            }

            // 切换到下一个相机
            if (Input.GetKeyDown(m_NextCameraKey))
            {
                SwitchToNext();
            }

            // 切换到上一个相机
            if (Input.GetKeyDown(m_PreviousCameraKey) && Input.GetKey(KeyCode.LeftShift))
            {
                SwitchToPrevious();
            }

            // 数字键快速切换
            if (m_EnableNumberKeySwitch)
            {
                for (int i = 0; i < 9 && i < m_Cameras.Count; i++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    {
                        SwitchToCamera(i);
                        break;
                    }
                }
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 切换到下一个相机
        /// </summary>
        public void SwitchToNext()
        {
            if (m_Cameras.Count == 0)
            {
                return;
            }

            int nextIndex = m_CurrentCameraIndex + 1;
            if (nextIndex >= m_Cameras.Count)
            {
                if (m_LoopSwitch)
                {
                    nextIndex = 0;
                }
                else
                {
                    return; // 不循环，到达末尾
                }
            }

            SwitchToCamera(nextIndex);
        }

        /// <summary>
        /// 切换到上一个相机
        /// </summary>
        public void SwitchToPrevious()
        {
            if (m_Cameras.Count == 0)
            {
                return;
            }

            int previousIndex = m_CurrentCameraIndex - 1;
            if (previousIndex < 0)
            {
                if (m_LoopSwitch)
                {
                    previousIndex = m_Cameras.Count - 1;
                }
                else
                {
                    return; // 不循环，到达开头
                }
            }

            SwitchToCamera(previousIndex);
        }

        /// <summary>
        /// 切换到指定索引的相机
        /// </summary>
        /// <param name="index">相机索引</param>
        public void SwitchToCamera(int index)
        {
            if (index < 0 || index >= m_Cameras.Count)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[BoxingCameraSwitcher] ⚠️ 相机索引无效: {index}");
                }
                return;
            }

            if (m_Cameras[index] == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[BoxingCameraSwitcher] ⚠️ 相机索引 {index} 的相机为null");
                }
                return;
            }

            if (index == m_CurrentCameraIndex && CurrentCamera != null && CurrentCamera.enabled)
            {
                return; // 已经是当前相机，无需切换
            }

            // 禁用当前相机
            if (CurrentCamera != null)
            {
                CurrentCamera.enabled = false;
                CurrentCamera.gameObject.SetActive(false);
            }

            // 激活新相机
            m_CurrentCameraIndex = index;
            Camera newCamera = m_Cameras[index];
            newCamera.enabled = true;
            newCamera.gameObject.SetActive(true);

            if (m_EnableDebugLog)
            {
                Debug.Log($"[BoxingCameraSwitcher] 🔄 切换到相机: {GetCameraName(index)}");
            }

            // 显示相机名称
            ShowCameraName();

            // 如果有过渡时间，执行平滑过渡
            if (m_TransitionDuration > 0f)
            {
                StartCoroutine(TransitionCoroutine(newCamera));
            }
        }

        /// <summary>
        /// 添加相机到列表
        /// </summary>
        /// <param name="camera">要添加的相机</param>
        public void AddCamera(Camera camera)
        {
            if (camera != null && !m_Cameras.Contains(camera))
            {
                m_Cameras.Add(camera);
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[BoxingCameraSwitcher] ✅ 已添加相机: {camera.name}");
                }
            }
        }

        /// <summary>
        /// 从列表移除相机
        /// </summary>
        /// <param name="camera">要移除的相机</param>
        public void RemoveCamera(Camera camera)
        {
            if (m_Cameras.Remove(camera))
            {
                // 如果移除的是当前相机，切换到第一个
                if (m_CurrentCameraIndex >= m_Cameras.Count)
                {
                    m_CurrentCameraIndex = 0;
                    if (m_Cameras.Count > 0)
                    {
                        SwitchToCamera(0);
                    }
                }

                if (m_EnableDebugLog)
                {
                    Debug.Log($"[BoxingCameraSwitcher] ✅ 已移除相机: {camera.name}");
                }
            }
        }

        /// <summary>
        /// 获取相机名称
        /// </summary>
        /// <param name="index">相机索引</param>
        /// <returns>相机名称</returns>
        public string GetCameraName(int index)
        {
            if (index >= 0 && index < m_Cameras.Count && m_Cameras[index] != null)
            {
                return m_Cameras[index].name;
            }
            return "未知相机";
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 显示相机名称
        /// </summary>
        private void ShowCameraName()
        {
            if (m_CameraNameText == null)
            {
                return;
            }

            string cameraName = GetCameraName(m_CurrentCameraIndex);
            m_CameraNameText.text = $"相机: {cameraName}";

            // 重置显示计时器
            m_CameraNameDisplayTimer = m_CameraNameDisplayDuration;

            // 淡入动画
            if (m_CameraNameCanvasGroup != null)
            {
                StartCoroutine(FadeInCoroutine());
            }
        }

        /// <summary>
        /// 更新UI
        /// </summary>
        private void UpdateUI()
        {
            if (m_CameraNameText == null || m_CameraNameCanvasGroup == null)
            {
                return;
            }

            // 更新显示计时器
            if (m_CameraNameDisplayTimer > 0f)
            {
                m_CameraNameDisplayTimer -= Time.deltaTime;

                // 如果计时器结束，淡出
                if (m_CameraNameDisplayTimer <= 0f && m_CameraNameDisplayDuration > 0f)
                {
                    StartCoroutine(FadeOutCoroutine());
                }
            }
        }

        /// <summary>
        /// 淡入协程
        /// </summary>
        private System.Collections.IEnumerator FadeInCoroutine()
        {
            float elapsed = 0f;
            while (elapsed < m_CameraNameFadeDuration)
            {
                elapsed += Time.deltaTime;
                m_CameraNameCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / m_CameraNameFadeDuration);
                yield return null;
            }
            m_CameraNameCanvasGroup.alpha = 1f;
        }

        /// <summary>
        /// 淡出协程
        /// </summary>
        private System.Collections.IEnumerator FadeOutCoroutine()
        {
            float elapsed = 0f;
            float startAlpha = m_CameraNameCanvasGroup.alpha;
            while (elapsed < m_CameraNameFadeDuration)
            {
                elapsed += Time.deltaTime;
                m_CameraNameCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / m_CameraNameFadeDuration);
                yield return null;
            }
            m_CameraNameCanvasGroup.alpha = 0f;
        }

        /// <summary>
        /// 过渡协程（平滑切换）
        /// </summary>
        private System.Collections.IEnumerator TransitionCoroutine(Camera targetCamera)
        {
            m_IsTransitioning = true;

            // 这里可以实现更复杂的过渡效果，比如淡入淡出、移动等
            // 目前只是简单的延迟
            yield return new WaitForSeconds(m_TransitionDuration);

            m_IsTransitioning = false;
        }

        #endregion

        #region 编辑器辅助方法

#if UNITY_EDITOR
        /// <summary>
        /// 自动查找场景中的所有相机（编辑器专用）
        /// </summary>
        [ContextMenu("自动查找场景中的所有相机")]
        private void AutoFindCamerasInEditor()
        {
            AutoFindCameras();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        #endregion
    }
}

