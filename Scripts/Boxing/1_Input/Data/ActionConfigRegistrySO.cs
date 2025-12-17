using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BoxingAI.Input.Data
{
    /// <summary>
    /// ActionConfig 注册表 ScriptableObject
    /// 
    /// 职责：
    /// - 集中管理所有 ActionConfigSO 的引用
    /// - 提供快速查表接口，解决 Resources 路径依赖问题
    /// - 支持编辑器一键扫描填充功能
    /// 
    /// 优势：
    /// - 不依赖 Resources 路径，支持任意文件夹结构
    /// - 编辑器自动扫描，无需手动维护
    /// - 运行时快速查表，性能优异
    /// </summary>
    [CreateAssetMenu(fileName = "ActionConfigRegistry", menuName = "BoxingAI/ActionConfig Registry")]
    public class ActionConfigRegistrySO : ScriptableObject
    {
        [Header("配置列表")]
        [Tooltip("所有 ActionConfigSO 的引用列表")]
        [SerializeField] private List<ActionConfigSO> actionConfigs = new List<ActionConfigSO>();
        
        // 运行时查表缓存（按名称索引）
        private Dictionary<string, ActionConfigSO> _configCache;
        private bool _isCacheDirty = true;
        
        /// <summary>
        /// 获取配置数量
        /// </summary>
        public int Count => actionConfigs != null ? actionConfigs.Count : 0;
        
        /// <summary>
        /// 根据配置名称获取 ActionConfigSO
        /// </summary>
        /// <param name="configName">配置名称（支持多种格式：LeftHookConfig, LeftHook, NewPlayer/LeftHookConfig）</param>
        /// <returns>ActionConfigSO 实例，如果未找到返回 null</returns>
        public ActionConfigSO GetConfig(string configName)
        {
            if (string.IsNullOrEmpty(configName) || actionConfigs == null || actionConfigs.Count == 0)
            {
                return null;
            }
            
            // 初始化或刷新缓存
            if (_isCacheDirty || _configCache == null)
            {
                RefreshCache();
            }
            
            // 尝试多种匹配方式
            ActionConfigSO config = null;
            
            // 1. 精确匹配（完整名称）
            if (_configCache.TryGetValue(configName, out config))
            {
                return config;
            }
            
            // 2. 不区分大小写匹配
            string lowerName = configName.ToLower();
            foreach (var kvp in _configCache)
            {
                if (kvp.Key.ToLower() == lowerName)
                {
                    return kvp.Value;
                }
            }
            
            // 3. 处理路径格式（如 "NewPlayer/LeftHookConfig"）
            if (configName.Contains("/"))
            {
                string fileName = System.IO.Path.GetFileName(configName);
                if (_configCache.TryGetValue(fileName, out config))
                {
                    return config;
                }
                
                // 也尝试去掉扩展名
                string nameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(fileName);
                if (_configCache.TryGetValue(nameWithoutExt, out config))
                {
                    return config;
                }
            }
            
            // 4. 尝试去掉 "Config" 后缀
            if (configName.EndsWith("Config", System.StringComparison.OrdinalIgnoreCase))
            {
                string nameWithoutConfig = configName.Substring(0, configName.Length - 6);
                if (_configCache.TryGetValue(nameWithoutConfig, out config))
                {
                    return config;
                }
            }
            else
            {
                // 5. 尝试添加 "Config" 后缀
                string nameWithConfig = configName + "Config";
                if (_configCache.TryGetValue(nameWithConfig, out config))
                {
                    return config;
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 刷新查表缓存
        /// </summary>
        private void RefreshCache()
        {
            if (_configCache == null)
            {
                _configCache = new Dictionary<string, ActionConfigSO>();
            }
            else
            {
                _configCache.Clear();
            }
            
            if (actionConfigs != null)
            {
                foreach (var config in actionConfigs)
                {
                    if (config != null)
                    {
                        // 使用资源名称作为键（不包含路径）
                        string key = config.name;
                        if (!_configCache.ContainsKey(key))
                        {
                            _configCache[key] = config;
                        }
                    }
                }
            }
            
            _isCacheDirty = false;
        }
        
        #if UNITY_EDITOR
        /// <summary>
        /// 【编辑器专用】一键扫描项目所有 ActionConfigSO 并填充列表
        /// 在 Inspector 中右键点击此 ScriptableObject，选择 "自动填充配置列表"
        /// </summary>
        [ContextMenu("自动填充配置列表")]
        private void AutoFillConfigs()
        {
            actionConfigs.Clear();
            
            // 使用 AssetDatabase.FindAssets 扫描所有 ActionConfigSO
            string[] guids = AssetDatabase.FindAssets("t:ActionConfigSO");
            
            if (guids.Length == 0)
            {
                Debug.LogWarning("[ActionConfigRegistrySO] 未找到任何 ActionConfigSO 资源");
                return;
            }
            
            HashSet<ActionConfigSO> uniqueConfigs = new HashSet<ActionConfigSO>();
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ActionConfigSO config = AssetDatabase.LoadAssetAtPath<ActionConfigSO>(path);
                
                if (config != null && !uniqueConfigs.Contains(config))
                {
                    uniqueConfigs.Add(config);
                    actionConfigs.Add(config);
                }
            }
            
            // 标记为脏，需要刷新缓存
            _isCacheDirty = true;
            
            // 标记资源为已修改，需要保存
            EditorUtility.SetDirty(this);
            
            Debug.Log($"[ActionConfigRegistrySO] ✅ 自动填充完成！找到 {actionConfigs.Count} 个 ActionConfigSO 资源");
        }
        
        /// <summary>
        /// 【编辑器专用】清空配置列表
        /// </summary>
        [ContextMenu("清空配置列表")]
        private void ClearConfigs()
        {
            actionConfigs.Clear();
            _isCacheDirty = true;
            EditorUtility.SetDirty(this);
            Debug.Log("[ActionConfigRegistrySO] 配置列表已清空");
        }
        #endif
        
        /// <summary>
        /// 在 Unity 序列化时刷新缓存
        /// </summary>
        private void OnEnable()
        {
            _isCacheDirty = true;
        }
    }
}

