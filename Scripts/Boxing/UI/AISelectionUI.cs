using UnityEngine;
using UnityEngine.UI;
using Boxing.Manager;
using TMPro;

namespace Boxing.UI
{
    /// <summary>
    /// AI选择UI
    /// 
    /// 职责：
    /// - 提供UI界面用于选择玩家和对手的AI类型
    /// - 提供UI界面用于选择角色属性类型
    /// - 提供重启游戏按钮
    /// </summary>
    public class AISelectionUI : MonoBehaviour
    {
        [Header("UI引用")]
        [Tooltip("玩家AI类型下拉菜单")]
        [SerializeField] private TMP_Dropdown m_PlayerAIDropdown;

        [Tooltip("对手AI类型下拉菜单")]
        [SerializeField] private TMP_Dropdown m_OpponentAIDropdown;

        [Tooltip("玩家属性类型下拉菜单")]
        [SerializeField] private TMP_Dropdown m_PlayerStatsDropdown;

        [Tooltip("对手属性类型下拉菜单")]
        [SerializeField] private TMP_Dropdown m_OpponentStatsDropdown;

        [Tooltip("重启游戏按钮")]
        [SerializeField] private Button m_RestartButton;

        [Tooltip("应用配置按钮")]
        [SerializeField] private Button m_ApplyButton;

        [Header("显示文本")]
        [Tooltip("玩家AI类型显示文本")]
        [SerializeField] private TextMeshProUGUI m_PlayerAIText;

        [Tooltip("对手AI类型显示文本")]
        [SerializeField] private TextMeshProUGUI m_OpponentAIText;

        [Tooltip("玩家属性类型显示文本")]
        [SerializeField] private TextMeshProUGUI m_PlayerStatsText;

        [Tooltip("对手属性类型显示文本")]
        [SerializeField] private TextMeshProUGUI m_OpponentStatsText;

        private AIGameManager m_GameManager;

        private void Start()
        {
            m_GameManager = AIGameManager.Instance;
            if (m_GameManager == null)
            {
                Debug.LogError("[AISelectionUI] ❌ 无法找到AIGameManager实例！");
                return;
            }

            InitializeUI();
        }

        private void InitializeUI()
        {
            // 初始化玩家AI下拉菜单
            if (m_PlayerAIDropdown != null)
            {
                m_PlayerAIDropdown.ClearOptions();
                m_PlayerAIDropdown.AddOptions(m_GameManager.AvailableAIPresetNames);
                m_PlayerAIDropdown.value = m_GameManager.SelectedPlayerAIType;
                m_PlayerAIDropdown.onValueChanged.AddListener(OnPlayerAITypeChanged);
            }

            // 初始化对手AI下拉菜单
            if (m_OpponentAIDropdown != null)
            {
                m_OpponentAIDropdown.ClearOptions();
                m_OpponentAIDropdown.AddOptions(m_GameManager.AvailableAIPresetNames);
                m_OpponentAIDropdown.value = m_GameManager.SelectedOpponentAIType;
                m_OpponentAIDropdown.onValueChanged.AddListener(OnOpponentAITypeChanged);
            }

            // 初始化玩家属性下拉菜单
            if (m_PlayerStatsDropdown != null)
            {
                m_PlayerStatsDropdown.ClearOptions();
                m_PlayerStatsDropdown.AddOptions(m_GameManager.AvailableStatsPresetNames);
                m_PlayerStatsDropdown.value = m_GameManager.SelectedPlayerStatsType;
                m_PlayerStatsDropdown.onValueChanged.AddListener(OnPlayerStatsTypeChanged);
            }

            // 初始化对手属性下拉菜单
            if (m_OpponentStatsDropdown != null)
            {
                m_OpponentStatsDropdown.ClearOptions();
                m_OpponentStatsDropdown.AddOptions(m_GameManager.AvailableStatsPresetNames);
                m_OpponentStatsDropdown.value = m_GameManager.SelectedOpponentStatsType;
                m_OpponentStatsDropdown.onValueChanged.AddListener(OnOpponentStatsTypeChanged);
            }

            // 初始化按钮
            if (m_RestartButton != null)
            {
                m_RestartButton.onClick.AddListener(OnRestartButtonClicked);
            }

            if (m_ApplyButton != null)
            {
                m_ApplyButton.onClick.AddListener(OnApplyButtonClicked);
            }

            // 更新显示文本
            UpdateDisplayTexts();
        }

        private void OnPlayerAITypeChanged(int index)
        {
            m_GameManager.SetPlayerAIType(index);
            UpdateDisplayTexts();
        }

        private void OnOpponentAITypeChanged(int index)
        {
            m_GameManager.SetOpponentAIType(index);
            UpdateDisplayTexts();
        }

        private void OnPlayerStatsTypeChanged(int index)
        {
            m_GameManager.SetPlayerStatsType(index);
            UpdateDisplayTexts();
        }

        private void OnOpponentStatsTypeChanged(int index)
        {
            m_GameManager.SetOpponentStatsType(index);
            UpdateDisplayTexts();
        }

        private void OnRestartButtonClicked()
        {
            if (m_GameManager != null)
            {
                m_GameManager.RestartGame();
            }
        }

        private void OnApplyButtonClicked()
        {
            if (m_GameManager != null)
            {
                m_GameManager.ApplyAllConfigs();
                Debug.Log("[AISelectionUI] ✅ 已应用所有配置");
            }
        }

        private void UpdateDisplayTexts()
        {
            if (m_PlayerAIText != null && m_GameManager != null)
            {
                var names = m_GameManager.AvailableAIPresetNames;
                if (m_GameManager.SelectedPlayerAIType >= 0 && m_GameManager.SelectedPlayerAIType < names.Count)
                {
                    m_PlayerAIText.text = $"玩家AI: {names[m_GameManager.SelectedPlayerAIType]}";
                }
            }

            if (m_OpponentAIText != null && m_GameManager != null)
            {
                var names = m_GameManager.AvailableAIPresetNames;
                if (m_GameManager.SelectedOpponentAIType >= 0 && m_GameManager.SelectedOpponentAIType < names.Count)
                {
                    m_OpponentAIText.text = $"对手AI: {names[m_GameManager.SelectedOpponentAIType]}";
                }
            }

            if (m_PlayerStatsText != null && m_GameManager != null)
            {
                var names = m_GameManager.AvailableStatsPresetNames;
                if (m_GameManager.SelectedPlayerStatsType >= 0 && m_GameManager.SelectedPlayerStatsType < names.Count)
                {
                    m_PlayerStatsText.text = $"玩家属性: {names[m_GameManager.SelectedPlayerStatsType]}";
                }
            }

            if (m_OpponentStatsText != null && m_GameManager != null)
            {
                var names = m_GameManager.AvailableStatsPresetNames;
                if (m_GameManager.SelectedOpponentStatsType >= 0 && m_GameManager.SelectedOpponentStatsType < names.Count)
                {
                    m_OpponentStatsText.text = $"对手属性: {names[m_GameManager.SelectedOpponentStatsType]}";
                }
            }
        }
    }
}

