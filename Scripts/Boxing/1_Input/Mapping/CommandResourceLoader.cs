using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;

namespace BoxingAI.Input.Mapping
{
    /// <summary>
    /// 命令资源加载器
    /// 
    /// 职责：
    /// - 加载 ActionConfigSO 资源
    /// - 管理资源缓存
    /// - 与 CommandFactory 解耦，专注于资源加载逻辑
    /// </summary>
    public class CommandResourceLoader
    {
        private string _resourcePath;
        private bool _useAssetDatabase;
        private Dictionary<string, ActionConfigSO> _actionConfigCache = new Dictionary<string, ActionConfigSO>();
        
        /// <summary>
        /// 构造函数
        /// </summary>
        public CommandResourceLoader(string resourcePath, bool useAssetDatabase = true)
        {
            _resourcePath = resourcePath;
            _useAssetDatabase = useAssetDatabase;
        }
        
        /// <summary>
        /// 加载 ActionConfigSO
        /// </summary>
        /// <param name="configName">配置名称</param>
        /// <returns>ActionConfigSO 实例，如果未找到返回 null</returns>
        public ActionConfigSO LoadActionConfig(string configName)
        {
            if (string.IsNullOrEmpty(configName))
            {
                return null;
            }
            
            // 检查缓存
            if (_actionConfigCache.ContainsKey(configName))
            {
                return _actionConfigCache[configName];
            }
            
            ActionConfigSO config = null;
            
            #if UNITY_EDITOR
            if (_useAssetDatabase)
            {
                string assetPath = _resourcePath.StartsWith("Assets/")
                    ? $"{_resourcePath}/{configName}.asset"
                    : $"Assets/{_resourcePath}/{configName}.asset";
                
                config = UnityEditor.AssetDatabase.LoadAssetAtPath<ActionConfigSO>(assetPath);
            }
            #endif
            
            // 构建版本使用 Resources.Load
            if (config == null)
            {
                string resourcePath = _resourcePath
                    .Replace("Assets/", "")
                    .Replace("Resources/", "")
                    .TrimStart('/');
                
                if (string.IsNullOrEmpty(resourcePath))
                {
                    resourcePath = configName;
                }
                else
                {
                    resourcePath = $"{resourcePath}/{configName}";
                }
                
                config = Resources.Load<ActionConfigSO>(resourcePath);
            }
            
            if (config != null)
            {
                _actionConfigCache[configName] = config;
            }
            
            return config;
        }
        
        /// <summary>
        /// 清空缓存
        /// </summary>
        public void ClearCache()
        {
            _actionConfigCache.Clear();
        }
        
        /// <summary>
        /// 设置资源路径
        /// </summary>
        public void SetResourcePath(string resourcePath)
        {
            _resourcePath = resourcePath;
        }
    }
}

