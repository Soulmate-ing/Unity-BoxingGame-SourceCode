using UnityEngine;
using System.Collections.Generic;

namespace Boxing.Test
{
    /// <summary>
    /// 按键绑定配置 ScriptableObject
    /// 
    /// 职责：存储所有按键与命令的映射关系，支持在 Inspector 中配置
    /// 
    /// 使用方法：
    /// 1. 在 Project 窗口中右键 → Create → Boxing → Test → KeyBindingConfig
    /// 2. 配置按键映射
    /// 3. 在 TestCommandInput 组件中引用此配置
    /// </summary>
    [CreateAssetMenu(fileName = "NewKeyBindingConfig", menuName = "Boxing/Test/KeyBindingConfig", order = 1)]
    public class KeyBindingConfigSO : ScriptableObject
    {
        #region Serialized Fields

        [Header("按键绑定配置")]
        [Tooltip("按键与命令的映射列表")]
        [SerializeField] private List<KeyBinding> m_KeyBindings = new List<KeyBinding>();

        [Header("默认配置")]
        [Tooltip("是否使用默认按键配置（如果启用，会在 Awake 时自动填充默认按键）")]
        [SerializeField] private bool m_UseDefaultBindings = true;

        #endregion

        #region Public Properties

        /// <summary>
        /// 获取所有按键绑定
        /// </summary>
        public IReadOnlyList<KeyBinding> KeyBindings => m_KeyBindings;

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            // 如果使用默认配置且列表为空，则填充默认值
            if (m_UseDefaultBindings && m_KeyBindings.Count == 0)
            {
                InitializeDefaultBindings();
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 初始化默认按键绑定
        /// </summary>
        private void InitializeDefaultBindings()
        {
            m_KeyBindings.Clear();

            // 默认按键映射
            m_KeyBindings.Add(new KeyBinding(KeyCode.Q, "LeftHook", "左勾拳"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.E, "RightHook", "右勾拳"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.R, "Uppercut", "上勾拳"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.F, "Block", "防御"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.Alpha1, "LeftFrontKick", "左前踢"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.Alpha2, "RightFrontKick", "右前踢"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.Alpha3, "LeftRoundhouseKick", "左回旋踢"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.Alpha4, "RightRoundhouseKick", "右回旋踢"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.H, "Hello", "打招呼"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.D, "HipHopDancing", "街舞跳舞"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.Space, "Dodge", "闪避"));
            m_KeyBindings.Add(new KeyBinding(KeyCode.Tab, "Reset", "拉开距离"));

            Debug.Log($"[KeyBindingConfigSO] ✅ 已初始化默认按键绑定配置: {m_KeyBindings.Count} 个");
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 根据按键代码获取命令类型
        /// </summary>
        /// <param name="key">按键代码</param>
        /// <returns>命令类型，如果未找到则返回 null</returns>
        public string GetCommandType(KeyCode key)
        {
            foreach (var binding in m_KeyBindings)
            {
                if (binding.IsEnabled && binding.Key == key)
                {
                    return binding.CommandType;
                }
            }

            return null;
        }

        /// <summary>
        /// 根据命令类型获取按键代码
        /// </summary>
        /// <param name="commandType">命令类型</param>
        /// <returns>按键代码，如果未找到则返回 KeyCode.None</returns>
        public KeyCode GetKeyCode(string commandType)
        {
            foreach (var binding in m_KeyBindings)
            {
                if (binding.IsEnabled && binding.CommandType == commandType)
                {
                    return binding.Key;
                }
            }

            return KeyCode.None;
        }

        /// <summary>
        /// 获取所有启用的按键绑定
        /// </summary>
        /// <returns>启用的按键绑定列表</returns>
        public List<KeyBinding> GetEnabledBindings()
        {
            List<KeyBinding> enabledBindings = new List<KeyBinding>();
            
            foreach (var binding in m_KeyBindings)
            {
                if (binding.IsEnabled)
                {
                    enabledBindings.Add(binding);
                }
            }

            return enabledBindings;
        }

        /// <summary>
        /// 检查按键是否已绑定
        /// </summary>
        /// <param name="key">按键代码</param>
        /// <returns>是否已绑定</returns>
        public bool IsKeyBound(KeyCode key)
        {
            return GetCommandType(key) != null;
        }

        /// <summary>
        /// 添加按键绑定
        /// </summary>
        /// <param name="binding">按键绑定</param>
        public void AddBinding(KeyBinding binding)
        {
            if (binding != null && !IsKeyBound(binding.Key))
            {
                m_KeyBindings.Add(binding);
            }
        }

        /// <summary>
        /// 移除按键绑定
        /// </summary>
        /// <param name="key">按键代码</param>
        public void RemoveBinding(KeyCode key)
        {
            m_KeyBindings.RemoveAll(b => b.Key == key);
        }

        #endregion

        #if UNITY_EDITOR
        /// <summary>
        /// 编辑器方法：重置为默认配置
        /// </summary>
        [ContextMenu("重置为默认配置")]
        private void ResetToDefault()
        {
            InitializeDefaultBindings();
            UnityEditor.EditorUtility.SetDirty(this);
        }
        #endif
    }
}

