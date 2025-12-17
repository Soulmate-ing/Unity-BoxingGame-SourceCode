using UnityEngine;
using UnityEngine.SceneManagement;
using Boxing.Character;
using Boxing.AI.Config;
using Boxing.Combat;
using System.Collections.Generic;
using System.Linq;

namespace Boxing.Manager
{
    /// <summary>
    /// AI游戏管理器
    /// 
    /// 职责：
    /// - 管理游戏重启
    /// - 管理玩家和对手的AI类型选择
    /// - 动态切换AI配置和行为属性
    /// - 提供UI接口用于选择AI类型
    /// </summary>
    public class AIGameManager : MonoBehaviour
    {
        #region 单例模式

        private static AIGameManager s_Instance;
        public static AIGameManager Instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = FindObjectOfType<AIGameManager>();
                    if (s_Instance == null)
                    {
                        GameObject go = new GameObject("AIGameManager");
                        s_Instance = go.AddComponent<AIGameManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return s_Instance;
            }
        }

        #endregion

        #region 配置字段

        [Header("角色引用")]
        [Tooltip("玩家角色控制器（PlayerCharacterController）")]
        [SerializeField] private PlayerCharacterController m_PlayerController;

        [Tooltip("对手AI角色控制器（AICharacterController）")]
        [SerializeField] private AICharacterController m_OpponentController;

        [Header("AI预设配置")]
        [Tooltip("所有可用的AI预设配置列表")]
        [SerializeField] private List<AIBehaviorConfigSO> m_AvailableAIPresets = new List<AIBehaviorConfigSO>();

        [Header("角色属性预设")]
        [Tooltip("所有可用的角色属性配置列表")]
        [SerializeField] private List<CharacterStatsConfigSO> m_AvailableStatsPresets = new List<CharacterStatsConfigSO>();

        [Header("当前选择")]
        [Tooltip("当前选择的玩家AI类型（索引）")]
        [SerializeField] private int m_SelectedPlayerAIType = 0;

        [Tooltip("当前选择的对手AI类型（索引）")]
        [SerializeField] private int m_SelectedOpponentAIType = 0;

        [Tooltip("当前选择的玩家属性类型（索引）")]
        [SerializeField] private int m_SelectedPlayerStatsType = 0;

        [Tooltip("当前选择的对手属性类型（索引）")]
        [SerializeField] private int m_SelectedOpponentStatsType = 0;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;

        #endregion

        #region 属性

        /// <summary>
        /// 可用的AI预设名称列表（用于UI显示）
        /// </summary>
        public List<string> AvailableAIPresetNames
        {
            get
            {
                return m_AvailableAIPresets.Select(preset => preset != null ? preset.name : "未设置").ToList();
            }
        }

        /// <summary>
        /// 可用的角色属性预设名称列表（用于UI显示）
        /// </summary>
        public List<string> AvailableStatsPresetNames
        {
            get
            {
                return m_AvailableStatsPresets.Select(preset => preset != null ? preset.name : "未设置").ToList();
            }
        }

        /// <summary>
        /// 当前选择的玩家AI类型索引
        /// </summary>
        public int SelectedPlayerAIType
        {
            get => m_SelectedPlayerAIType;
            set
            {
                m_SelectedPlayerAIType = Mathf.Clamp(value, 0, m_AvailableAIPresets.Count - 1);
                ApplyPlayerAIConfig();
            }
        }

        /// <summary>
        /// 当前选择的对手AI类型索引
        /// </summary>
        public int SelectedOpponentAIType
        {
            get => m_SelectedOpponentAIType;
            set
            {
                m_SelectedOpponentAIType = Mathf.Clamp(value, 0, m_AvailableAIPresets.Count - 1);
                ApplyOpponentAIConfig();
            }
        }

        /// <summary>
        /// 当前选择的玩家属性类型索引
        /// </summary>
        public int SelectedPlayerStatsType
        {
            get => m_SelectedPlayerStatsType;
            set
            {
                m_SelectedPlayerStatsType = Mathf.Clamp(value, 0, m_AvailableStatsPresets.Count - 1);
                ApplyPlayerStatsConfig();
            }
        }

        /// <summary>
        /// 当前选择的对手属性类型索引
        /// </summary>
        public int SelectedOpponentStatsType
        {
            get => m_SelectedOpponentStatsType;
            set
            {
                m_SelectedOpponentStatsType = Mathf.Clamp(value, 0, m_AvailableStatsPresets.Count - 1);
                ApplyOpponentStatsConfig();
            }
        }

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
        }

        private void Start()
        {
            // 自动查找角色控制器（如果未设置）
            if (m_PlayerController == null)
            {
                m_PlayerController = FindObjectOfType<PlayerCharacterController>();
            }

            if (m_OpponentController == null)
            {
                m_OpponentController = FindObjectOfType<AICharacterController>();
            }

            // 应用初始配置
            ApplyAllConfigs();
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 重启游戏
        /// </summary>
        public void RestartGame()
        {
            if (m_EnableDebugLog)
            {
                Debug.Log("[AIGameManager] 🔄 重启游戏...");
            }

            // 重新加载当前场景
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// 设置玩家AI类型
        /// </summary>
        /// <param name="index">AI预设索引</param>
        public void SetPlayerAIType(int index)
        {
            SelectedPlayerAIType = index;
        }

        /// <summary>
        /// 设置对手AI类型
        /// </summary>
        /// <param name="index">AI预设索引</param>
        public void SetOpponentAIType(int index)
        {
            SelectedOpponentAIType = index;
        }

        /// <summary>
        /// 设置玩家属性类型
        /// </summary>
        /// <param name="index">属性预设索引</param>
        public void SetPlayerStatsType(int index)
        {
            SelectedPlayerStatsType = index;
        }

        /// <summary>
        /// 设置对手属性类型
        /// </summary>
        /// <param name="index">属性预设索引</param>
        public void SetOpponentStatsType(int index)
        {
            SelectedOpponentStatsType = index;
        }

        /// <summary>
        /// 应用所有配置
        /// </summary>
        public void ApplyAllConfigs()
        {
            ApplyPlayerAIConfig();
            ApplyOpponentAIConfig();
            ApplyPlayerStatsConfig();
            ApplyOpponentStatsConfig();
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 应用玩家AI配置
        /// </summary>
        private void ApplyPlayerAIConfig()
        {
            if (m_PlayerController == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AIGameManager] ⚠️ 玩家控制器未设置，无法应用AI配置");
                }
                return;
            }

            if (m_SelectedPlayerAIType < 0 || m_SelectedPlayerAIType >= m_AvailableAIPresets.Count)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[AIGameManager] ⚠️ 玩家AI类型索引无效: {m_SelectedPlayerAIType}");
                }
                return;
            }

            AIBehaviorConfigSO config = m_AvailableAIPresets[m_SelectedPlayerAIType];
            if (config == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AIGameManager] ⚠️ 玩家AI配置为null");
                }
                return;
            }

            // 使用反射设置PlayerCharacterController的BehaviorConfig
            var field = typeof(PlayerCharacterController).GetField("m_BehaviorConfig", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(m_PlayerController, config);
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[AIGameManager] ✅ 已应用玩家AI配置: {config.name}");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AIGameManager] ⚠️ 无法找到PlayerCharacterController的BehaviorConfig字段");
                }
            }
        }

        /// <summary>
        /// 应用对手AI配置
        /// </summary>
        private void ApplyOpponentAIConfig()
        {
            if (m_OpponentController == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AIGameManager] ⚠️ 对手控制器未设置，无法应用AI配置");
                }
                return;
            }

            if (m_SelectedOpponentAIType < 0 || m_SelectedOpponentAIType >= m_AvailableAIPresets.Count)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning($"[AIGameManager] ⚠️ 对手AI类型索引无效: {m_SelectedOpponentAIType}");
                }
                return;
            }

            AIBehaviorConfigSO config = m_AvailableAIPresets[m_SelectedOpponentAIType];
            if (config == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AIGameManager] ⚠️ 对手AI配置为null");
                }
                return;
            }

            // 使用反射设置AICharacterController的BehaviorConfig
            var field = typeof(AICharacterController).GetField("m_BehaviorConfig", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(m_OpponentController, config);
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[AIGameManager] ✅ 已应用对手AI配置: {config.name}");
                }
            }
            else
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[AIGameManager] ⚠️ 无法找到AICharacterController的BehaviorConfig字段");
                }
            }
        }

        /// <summary>
        /// 应用玩家属性配置
        /// </summary>
        private void ApplyPlayerStatsConfig()
        {
            if (m_PlayerController == null)
            {
                return;
            }

            if (m_SelectedPlayerStatsType < 0 || m_SelectedPlayerStatsType >= m_AvailableStatsPresets.Count)
            {
                return;
            }

            CharacterStatsConfigSO config = m_AvailableStatsPresets[m_SelectedPlayerStatsType];
            if (config == null)
            {
                return;
            }

            // 使用反射设置PlayerCharacterController的StatsConfig
            var field = typeof(PlayerCharacterController).GetField("m_StatsConfig", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(m_PlayerController, config);
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[AIGameManager] ✅ 已应用玩家属性配置: {config.name}");
                }
            }
        }

        /// <summary>
        /// 应用对手属性配置
        /// </summary>
        private void ApplyOpponentStatsConfig()
        {
            if (m_OpponentController == null)
            {
                return;
            }

            if (m_SelectedOpponentStatsType < 0 || m_SelectedOpponentStatsType >= m_AvailableStatsPresets.Count)
            {
                return;
            }

            CharacterStatsConfigSO config = m_AvailableStatsPresets[m_SelectedOpponentStatsType];
            if (config == null)
            {
                return;
            }

            // 使用反射设置AICharacterController的StatsConfig
            var field = typeof(AICharacterController).GetField("m_StatsConfig", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(m_OpponentController, config);
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[AIGameManager] ✅ 已应用对手属性配置: {config.name}");
                }
            }
        }

        #endregion

        #region 编辑器辅助方法

#if UNITY_EDITOR
        /// <summary>
        /// 自动加载所有AI预设（编辑器专用）
        /// </summary>
        [ContextMenu("自动加载AI预设")]
        private void AutoLoadAIPresets()
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:AIBehaviorConfigSO");
            m_AvailableAIPresets.Clear();
            
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                AIBehaviorConfigSO preset = UnityEditor.AssetDatabase.LoadAssetAtPath<AIBehaviorConfigSO>(path);
                if (preset != null)
                {
                    m_AvailableAIPresets.Add(preset);
                }
            }

            Debug.Log($"[AIGameManager] ✅ 已加载 {m_AvailableAIPresets.Count} 个AI预设");
        }

        /// <summary>
        /// 自动加载所有属性预设（编辑器专用）
        /// </summary>
        [ContextMenu("自动加载属性预设")]
        private void AutoLoadStatsPresets()
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:CharacterStatsConfigSO");
            m_AvailableStatsPresets.Clear();
            
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                CharacterStatsConfigSO preset = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterStatsConfigSO>(path);
                if (preset != null)
                {
                    m_AvailableStatsPresets.Add(preset);
                }
            }

            Debug.Log($"[AIGameManager] ✅ 已加载 {m_AvailableStatsPresets.Count} 个属性预设");
        }
#endif

        #endregion
    }
}

