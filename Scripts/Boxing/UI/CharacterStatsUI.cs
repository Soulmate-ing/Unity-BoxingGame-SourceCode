using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Boxing.Manager;
using Boxing.Character;
using Boxing.Combat;
using System.Collections.Generic;

namespace Boxing.UI
{
    /// <summary>
    /// 角色属性UI
    /// 
    /// 职责：
    /// - 实时显示角色属性
    /// - 自动更新UI内容
    /// - 支持多个角色显示
    /// </summary>
    public class CharacterStatsUI : MonoBehaviour
    {
        #region UI引用

        [Header("角色引用")]
        [Tooltip("要显示的角色（PlayerCharacterController 或 AICharacterController）")]
        [SerializeField] private MonoBehaviour m_TargetCharacter;

        [Header("生命值条")]
        [Tooltip("生命值条背景")]
        [SerializeField] private Image m_HealthBarBackground;

        [Tooltip("生命值条填充")]
        [SerializeField] private Image m_HealthBarFill;

        [Tooltip("生命值文本")]
        [SerializeField] private TextMeshProUGUI m_HealthText;

        [Header("体力值条")]
        [Tooltip("体力值条背景")]
        [SerializeField] private Image m_StaminaBarBackground;

        [Tooltip("体力值条填充")]
        [SerializeField] private Image m_StaminaBarFill;

        [Tooltip("体力值文本")]
        [SerializeField] private TextMeshProUGUI m_StaminaText;

        [Header("基础属性文本")]
        [Tooltip("最大生命值文本")]
        [SerializeField] private TextMeshProUGUI m_MaxHealthText;

        [Tooltip("最大体力值文本")]
        [SerializeField] private TextMeshProUGUI m_MaxStaminaText;

        [Tooltip("体力恢复速率文本")]
        [SerializeField] private TextMeshProUGUI m_StaminaRecoveryText;

        [Header("战斗属性文本")]
        [Tooltip("基础攻击力文本")]
        [SerializeField] private TextMeshProUGUI m_BaseAttackText;

        [Tooltip("基础防御力文本")]
        [SerializeField] private TextMeshProUGUI m_BaseDefenseText;

        [Tooltip("攻击速度文本")]
        [SerializeField] private TextMeshProUGUI m_AttackSpeedText;

        [Header("移动属性文本")]
        [Tooltip("移动速度文本")]
        [SerializeField] private TextMeshProUGUI m_MoveSpeedText;

        [Tooltip("旋转速度文本")]
        [SerializeField] private TextMeshProUGUI m_RotationSpeedText;

        [Tooltip("移动体力消耗文本")]
        [SerializeField] private TextMeshProUGUI m_MoveStaminaCostText;

        [Header("抗性属性文本")]
        [Tooltip("硬直抗性文本")]
        [SerializeField] private TextMeshProUGUI m_StunResistanceText;

        [Tooltip("击倒抗性文本")]
        [SerializeField] private TextMeshProUGUI m_KnockdownResistanceText;

        [Header("特殊属性文本")]
        [Tooltip("暴击率文本")]
        [SerializeField] private TextMeshProUGUI m_CriticalChanceText;

        [Tooltip("暴击倍率文本")]
        [SerializeField] private TextMeshProUGUI m_CriticalMultiplierText;

        [Header("运行时状态文本")]
        [Tooltip("当前状态文本")]
        [SerializeField] private TextMeshProUGUI m_CurrentStateText;

        [Tooltip("角色名称文本")]
        [SerializeField] private TextMeshProUGUI m_CharacterNameText;

        [Header("更新设置")]
        [Tooltip("更新间隔（秒）。0 = 每帧更新")]
        [Range(0f, 1f)]
        [SerializeField] private float m_UpdateInterval = 0.1f;

        [Tooltip("是否自动查找角色")]
        [SerializeField] private bool m_AutoFindCharacter = true;

        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool m_EnableDebugLog = false;

        #endregion

        #region 私有字段

        private CharacterBase m_CharacterBase;
        private float m_UpdateTimer = 0f;

        #endregion

        #region Unity生命周期

        private void Start()
        {
            InitializeCharacter();
        }

        private void Update()
        {
            m_UpdateTimer -= Time.deltaTime;
            if (m_UpdateTimer <= 0f)
            {
                UpdateUI();
                m_UpdateTimer = m_UpdateInterval;
            }
        }

        #endregion

        #region 初始化

        /// <summary>
        /// 初始化角色引用
        /// </summary>
        private void InitializeCharacter()
        {
            if (m_TargetCharacter == null && m_AutoFindCharacter)
            {
                // 自动查找第一个角色
                PlayerCharacterController player = FindObjectOfType<PlayerCharacterController>();
                if (player != null)
                {
                    m_TargetCharacter = player;
                }
                else
                {
                    AICharacterController ai = FindObjectOfType<AICharacterController>();
                    if (ai != null)
                    {
                        m_TargetCharacter = ai;
                    }
                }
            }

            if (m_TargetCharacter != null)
            {
                m_CharacterBase = GetCharacterBase(m_TargetCharacter);
                if (m_CharacterBase == null && m_EnableDebugLog)
                {
                    Debug.LogWarning("[CharacterStatsUI] ⚠️ 无法获取CharacterBase");
                }
            }
        }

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

        #endregion

        #region UI更新

        /// <summary>
        /// 更新UI
        /// </summary>
        private void UpdateUI()
        {
            if (m_CharacterBase == null)
            {
                return;
            }

            CharacterStats stats = m_CharacterBase.Stats;
            if (stats == null)
            {
                return;
            }

            // 更新角色名称
            if (m_CharacterNameText != null)
            {
                m_CharacterNameText.text = $"角色: {m_CharacterBase.Name}";
            }

            // 更新当前状态
            if (m_CurrentStateText != null)
            {
                string stateName = "未知";
                if (m_CharacterBase.StateMachine != null)
                {
                    var state = m_CharacterBase.StateMachine.GetCurrentState();
                    stateName = state?.GetType().Name ?? "未知";
                }
                m_CurrentStateText.text = $"状态: {stateName}";
            }

            // 更新生命值条
            UpdateHealthBar(stats);

            // 更新体力值条
            UpdateStaminaBar(stats);

            // 更新基础属性
            if (m_MaxHealthText != null)
            {
                m_MaxHealthText.text = $"最大生命值: {stats.MaxHealth:F1}";
            }
            if (m_MaxStaminaText != null)
            {
                m_MaxStaminaText.text = $"最大体力值: {stats.MaxStamina:F1}";
            }
            if (m_StaminaRecoveryText != null)
            {
                m_StaminaRecoveryText.text = $"体力恢复速率: {stats.StaminaRecoveryRate:F1}/秒";
            }

            // 更新战斗属性
            if (m_BaseAttackText != null)
            {
                m_BaseAttackText.text = $"基础攻击力: {stats.BaseAttack:F1}";
            }
            if (m_BaseDefenseText != null)
            {
                m_BaseDefenseText.text = $"基础防御力: {stats.BaseDefense:F1}";
            }
            if (m_AttackSpeedText != null)
            {
                m_AttackSpeedText.text = $"攻击速度: {stats.AttackSpeed:F2}x";
            }

            // 更新移动属性
            if (m_MoveSpeedText != null)
            {
                m_MoveSpeedText.text = $"移动速度: {stats.MoveSpeed:F2} 米/秒";
            }
            if (m_RotationSpeedText != null)
            {
                m_RotationSpeedText.text = $"旋转速度: {stats.RotationSpeed:F0} 度/秒";
            }
            if (m_MoveStaminaCostText != null)
            {
                m_MoveStaminaCostText.text = $"移动体力消耗: {stats.MoveStaminaCost:F1}/米";
            }

            // 更新抗性属性
            if (m_StunResistanceText != null)
            {
                m_StunResistanceText.text = $"硬直抗性: {stats.StunResistance * 100f:F1}%";
            }
            if (m_KnockdownResistanceText != null)
            {
                m_KnockdownResistanceText.text = $"击倒抗性: {stats.KnockdownResistance * 100f:F1}%";
            }

            // 更新特殊属性
            if (m_CriticalChanceText != null)
            {
                m_CriticalChanceText.text = $"暴击率: {stats.CriticalChance * 100f:F1}%";
            }
            if (m_CriticalMultiplierText != null)
            {
                m_CriticalMultiplierText.text = $"暴击倍率: {stats.CriticalMultiplier:F2}x";
            }
        }

        /// <summary>
        /// 更新生命值条
        /// </summary>
        private void UpdateHealthBar(CharacterStats stats)
        {
            if (m_CharacterBase.HealthSystem == null)
            {
                return;
            }

            float healthPercentage = m_CharacterBase.HealthSystem.GetHealthPercentage();
            float currentHealth = m_CharacterBase.HealthSystem.GetCurrentHealth();

            // 更新填充条
            if (m_HealthBarFill != null)
            {
                m_HealthBarFill.fillAmount = healthPercentage;
            }

            // 更新文本
            if (m_HealthText != null)
            {
                m_HealthText.text = $"生命值: {currentHealth:F1} / {stats.MaxHealth:F1} ({healthPercentage * 100f:F1}%)";
            }
        }

        /// <summary>
        /// 更新体力值条
        /// </summary>
        private void UpdateStaminaBar(CharacterStats stats)
        {
            if (m_CharacterBase.StaminaSystem == null)
            {
                return;
            }

            float staminaPercentage = m_CharacterBase.StaminaSystem.GetStaminaPercentage();
            float currentStamina = m_CharacterBase.StaminaSystem.GetCurrentStamina();

            // 更新填充条
            if (m_StaminaBarFill != null)
            {
                m_StaminaBarFill.fillAmount = staminaPercentage;
            }

            // 更新文本
            if (m_StaminaText != null)
            {
                m_StaminaText.text = $"体力值: {currentStamina:F1} / {stats.MaxStamina:F1} ({staminaPercentage * 100f:F1}%)";
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 设置目标角色
        /// </summary>
        /// <param name="character">角色控制器</param>
        public void SetTargetCharacter(MonoBehaviour character)
        {
            m_TargetCharacter = character;
            m_CharacterBase = GetCharacterBase(character);
        }

        #endregion
    }
}

