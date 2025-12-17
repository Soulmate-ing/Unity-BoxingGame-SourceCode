using UnityEngine;

namespace Boxing.Test
{
    /// <summary>
    /// 按键绑定数据
    /// 
    /// 职责：存储单个按键与命令类型的映射关系
    /// </summary>
    [System.Serializable]
    public class KeyBinding
    {
        #region Public Fields

        [Tooltip("按键代码")]
        public KeyCode Key = KeyCode.None;

        [Tooltip("命令类型（如 LeftHook, RightHook 等）")]
        public string CommandType = "";

        [Tooltip("显示名称（用于UI提示）")]
        public string DisplayName = "";

        [Tooltip("是否启用此按键绑定")]
        public bool IsEnabled = true;

        #endregion

        #region Constructors

        public KeyBinding()
        {
        }

        public KeyBinding(KeyCode key, string commandType, string displayName = "", bool isEnabled = true)
        {
            Key = key;
            CommandType = commandType;
            DisplayName = string.IsNullOrEmpty(displayName) ? commandType : displayName;
            IsEnabled = isEnabled;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 检查按键是否被按下
        /// </summary>
        public bool IsKeyDown()
        {
            return IsEnabled && UnityEngine.Input.GetKeyDown(Key);
        }

        /// <summary>
        /// 获取按键显示名称
        /// </summary>
        public string GetKeyDisplayName()
        {
            if (!string.IsNullOrEmpty(DisplayName))
            {
                return DisplayName;
            }

            return Key.ToString();
        }

        #endregion
    }
}

