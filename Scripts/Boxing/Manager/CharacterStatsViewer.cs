using UnityEngine;
using Boxing.Character;
using Boxing.Combat;
using System.Collections.Generic;
using System.Text;

namespace Boxing.Manager
{
    /// <summary>
    /// 角色属性查看器
    /// 
    /// 职责：
    /// - 一键查看角色的所有属性
    /// - 提供属性数据的格式化输出
    /// - 支持多个角色同时查看
    /// - 提供调试和日志功能
    /// </summary>
    public class CharacterStatsViewer : MonoBehaviour
    {
        #region 单例模式

        private static CharacterStatsViewer s_Instance;
        public static CharacterStatsViewer Instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = FindObjectOfType<CharacterStatsViewer>();
                    if (s_Instance == null)
                    {
                        GameObject go = new GameObject("CharacterStatsViewer");
                        s_Instance = go.AddComponent<CharacterStatsViewer>();
                        DontDestroyOnLoad(go);
                    }
                }
                return s_Instance;
            }
        }

        #endregion

        #region 配置字段

        [Header("角色引用")]
        [Tooltip("要查看的角色列表（PlayerCharacterController 或 AICharacterController）")]
        [SerializeField] private List<MonoBehaviour> m_Characters = new List<MonoBehaviour>();

        [Header("显示设置")]
        [Tooltip("是否在控制台输出属性信息")]
        [SerializeField] private bool m_LogToConsole = true;

        [Tooltip("是否显示详细属性（包括运行时状态）")]
        [SerializeField] private bool m_ShowDetailedStats = true;

        [Header("快捷键")]
        [Tooltip("查看所有角色属性的快捷键")]
        [SerializeField] private KeyCode m_ViewAllStatsKey = KeyCode.F1;

        [Tooltip("查看第一个角色属性的快捷键")]
        [SerializeField] private KeyCode m_ViewFirstCharacterKey = KeyCode.F2;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = true;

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

        private void Update()
        {
            // 处理快捷键
            if (Input.GetKeyDown(m_ViewAllStatsKey))
            {
                ViewAllCharactersStats();
            }

            if (Input.GetKeyDown(m_ViewFirstCharacterKey) && m_Characters.Count > 0)
            {
                ViewCharacterStats(m_Characters[0]);
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 查看所有角色的属性
        /// </summary>
        /// <returns>属性信息字符串</returns>
        public string ViewAllCharactersStats()
        {
            if (m_Characters.Count == 0)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[CharacterStatsViewer] ⚠️ 角色列表为空，尝试自动查找...");
                }
                AutoFindCharacters();
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("========== 所有角色属性 ==========");

            for (int i = 0; i < m_Characters.Count; i++)
            {
                if (m_Characters[i] != null)
                {
                    sb.AppendLine($"\n--- 角色 {i + 1}: {m_Characters[i].name} ---");
                    sb.AppendLine(GetCharacterStatsString(m_Characters[i]));
                }
            }

            sb.AppendLine("====================================");

            string result = sb.ToString();
            if (m_LogToConsole)
            {
                Debug.Log(result);
            }

            return result;
        }

        /// <summary>
        /// 查看指定角色的属性
        /// </summary>
        /// <param name="character">角色控制器（PlayerCharacterController 或 AICharacterController）</param>
        /// <returns>属性信息字符串</returns>
        public string ViewCharacterStats(MonoBehaviour character)
        {
            if (character == null)
            {
                if (m_EnableDebugLog)
                {
                    Debug.LogWarning("[CharacterStatsViewer] ⚠️ 角色为null");
                }
                return "";
            }

            string statsString = GetCharacterStatsString(character);
            
            if (m_LogToConsole)
            {
                Debug.Log($"[CharacterStatsViewer] {character.name} 的属性:\n{statsString}");
            }

            return statsString;
        }

        /// <summary>
        /// 获取角色属性字符串
        /// </summary>
        /// <param name="character">角色控制器</param>
        /// <returns>属性信息字符串</returns>
        public string GetCharacterStatsString(MonoBehaviour character)
        {
            CharacterBase charBase = GetCharacterBase(character);
            if (charBase == null)
            {
                return "无法获取角色数据（CharacterBase为null）";
            }

            StringBuilder sb = new StringBuilder();

            // 基础信息
            sb.AppendLine($"角色名称: {charBase.Name}");
            sb.AppendLine($"当前状态: {GetCurrentStateName(charBase)}");

            // 属性配置（从CharacterStats）
            CharacterStats stats = charBase.Stats;
            if (stats != null)
            {
                sb.AppendLine("\n【基础属性】");
                sb.AppendLine($"  最大生命值: {stats.MaxHealth:F1}");
                sb.AppendLine($"  最大体力值: {stats.MaxStamina:F1}");
                sb.AppendLine($"  体力恢复速率: {stats.StaminaRecoveryRate:F1}/秒");
                sb.AppendLine($"  基础攻击力: {stats.BaseAttack:F1}");
                sb.AppendLine($"  基础防御力: {stats.BaseDefense:F1}");
                sb.AppendLine($"  攻击速度倍率: {stats.AttackSpeed:F2}x");
                sb.AppendLine($"  移动速度: {stats.MoveSpeed:F2} 米/秒");
                sb.AppendLine($"  旋转速度: {stats.RotationSpeed:F0} 度/秒");
                sb.AppendLine($"  移动体力消耗: {stats.MoveStaminaCost:F1}/米");
                sb.AppendLine($"  硬直抗性: {stats.StunResistance * 100f:F1}%");
                sb.AppendLine($"  击倒抗性: {stats.KnockdownResistance * 100f:F1}%");
                sb.AppendLine($"  暴击率: {stats.CriticalChance * 100f:F1}%");
                sb.AppendLine($"  暴击倍率: {stats.CriticalMultiplier:F2}x");

                if (m_ShowDetailedStats)
                {
                    sb.AppendLine("\n【运行时状态】");
                    sb.AppendLine($"  当前生命值: {stats.CurrentHealth:F1} / {stats.MaxHealth:F1} ({GetHealthPercentage(charBase) * 100f:F1}%)");
                    sb.AppendLine($"  当前体力值: {GetStaminaValue(charBase):F1} / {stats.MaxStamina:F1} ({GetStaminaPercentage(charBase) * 100f:F1}%)");
                }
            }

            // 系统状态
            if (m_ShowDetailedStats)
            {
                sb.AppendLine("\n【系统状态】");
                
                if (charBase.HealthSystem != null)
                {
                    sb.AppendLine($"  生命值系统: 激活");
                    sb.AppendLine($"    是否KO: {charBase.HealthSystem.IsKO()}");
                    sb.AppendLine($"    生命值百分比: {charBase.HealthSystem.GetHealthPercentage() * 100f:F1}%");
                }

                if (charBase.StaminaSystem != null)
                {
                    sb.AppendLine($"  体力系统: 激活");
                    sb.AppendLine($"    体力百分比: {charBase.StaminaSystem.GetStaminaPercentage() * 100f:F1}%");
                }

                if (charBase.StateMachine != null)
                {
                    var currentState = charBase.StateMachine.GetCurrentState();
                    sb.AppendLine($"  状态机: {currentState?.GetType().Name ?? "未知"}");
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// 添加角色到查看列表
        /// </summary>
        /// <param name="character">角色控制器</param>
        public void AddCharacter(MonoBehaviour character)
        {
            if (character != null && !m_Characters.Contains(character))
            {
                m_Characters.Add(character);
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[CharacterStatsViewer] ✅ 已添加角色: {character.name}");
                }
            }
        }

        /// <summary>
        /// 从查看列表移除角色
        /// </summary>
        /// <param name="character">角色控制器</param>
        public void RemoveCharacter(MonoBehaviour character)
        {
            if (m_Characters.Remove(character))
            {
                if (m_EnableDebugLog)
                {
                    Debug.Log($"[CharacterStatsViewer] ✅ 已移除角色: {character.name}");
                }
            }
        }

        /// <summary>
        /// 自动查找场景中的所有角色
        /// </summary>
        public void AutoFindCharacters()
        {
            m_Characters.Clear();

            // 查找PlayerCharacterController
            PlayerCharacterController[] players = FindObjectsOfType<PlayerCharacterController>();
            foreach (var player in players)
            {
                m_Characters.Add(player);
            }

            // 查找AICharacterController
            AICharacterController[] ais = FindObjectsOfType<AICharacterController>();
            foreach (var ai in ais)
            {
                m_Characters.Add(ai);
            }

            if (m_EnableDebugLog)
            {
                Debug.Log($"[CharacterStatsViewer] ✅ 自动找到 {m_Characters.Count} 个角色");
            }
        }

        #endregion

        #region 私有辅助方法

        /// <summary>
        /// 获取CharacterBase实例
        /// </summary>
        private CharacterBase GetCharacterBase(MonoBehaviour character)
        {
            if (character == null) return null;

            // 尝试从PlayerCharacterController获取
            if (character is PlayerCharacterController playerController)
            {
                var field = typeof(PlayerCharacterController).GetField("m_Character",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    return field.GetValue(playerController) as CharacterBase;
                }
            }

            // 尝试从AICharacterController获取
            if (character is AICharacterController aiController)
            {
                var field = typeof(AICharacterController).GetField("m_Character",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    return field.GetValue(aiController) as CharacterBase;
                }
            }

            return null;
        }

        /// <summary>
        /// 获取当前状态名称
        /// </summary>
        private string GetCurrentStateName(CharacterBase charBase)
        {
            if (charBase?.StateMachine == null)
            {
                return "未知";
            }

            var state = charBase.StateMachine.GetCurrentState();
            return state?.GetType().Name ?? "未知";
        }

        /// <summary>
        /// 获取生命值百分比
        /// </summary>
        private float GetHealthPercentage(CharacterBase charBase)
        {
            if (charBase?.HealthSystem != null)
            {
                return charBase.HealthSystem.GetHealthPercentage();
            }
            return 0f;
        }

        /// <summary>
        /// 获取体力值
        /// </summary>
        private float GetStaminaValue(CharacterBase charBase)
        {
            if (charBase?.StaminaSystem != null)
            {
                return charBase.StaminaSystem.GetCurrentStamina();
            }
            return 0f;
        }

        /// <summary>
        /// 获取体力百分比
        /// </summary>
        private float GetStaminaPercentage(CharacterBase charBase)
        {
            if (charBase?.StaminaSystem != null)
            {
                return charBase.StaminaSystem.GetStaminaPercentage();
            }
            return 0f;
        }

        #endregion

        #region 编辑器辅助方法

#if UNITY_EDITOR
        /// <summary>
        /// 自动查找场景中的所有角色（编辑器专用）
        /// </summary>
        [ContextMenu("自动查找场景中的所有角色")]
        private void AutoFindCharactersInEditor()
        {
            AutoFindCharacters();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        #endregion
    }
}

