#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Boxing.Editor
{
    /// <summary>
    /// AssetDatabase 缓存系统
    /// 用于缓存 ScriptableObject 配置的扫描结果，减少重复扫描开销
    /// </summary>
    public static class AssetCache
    {
        #region Private Fields

        private static readonly Dictionary<Type, CachedAssetList> s_AssetCache = 
            new Dictionary<Type, CachedAssetList>();

        private static bool s_IsInitialized = false;

        #endregion

        #region Nested Types

        /// <summary>
        /// 缓存的资源列表
        /// </summary>
        private class CachedAssetList
        {
            public List<ScriptableObject> Assets { get; set; }
            public float CacheTime { get; set; }
            public bool IsValid => Time.realtimeSinceStartup - CacheTime < ParameterEditorConstants.ASSET_CACHE_EXPIRE_TIME;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 初始化缓存系统
        /// </summary>
        public static void Initialize()
        {
            if (s_IsInitialized) return;

            try
            {
                // 注意：Unity 的 AssetDatabase 没有直接的事件监听机制
                // 缓存会在过期时自动刷新（通过 IsValid 检查）
                // 如果需要立即刷新，可以调用 ClearAllCache() 或 RefreshCache<T>()

                s_IsInitialized = true;
                Debug.Log("[AssetCache] AssetDatabase 缓存系统初始化完成");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AssetCache] 初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取指定类型的所有 ScriptableObject 配置（带缓存）
        /// </summary>
        public static IEnumerable<T> GetConfigs<T>() where T : ScriptableObject
        {
            var type = typeof(T);
            
            try
            {
                // 确保已初始化
                if (!s_IsInitialized)
                {
                    Initialize();
                }

                // 检查缓存
                if (s_AssetCache.TryGetValue(type, out var cachedList) && cachedList.IsValid)
                {
                    return cachedList.Assets.OfType<T>();
                }

                // 缓存未命中或已过期，重新扫描
                var configs = ScanAssets<T>();
                
                // 更新缓存
                s_AssetCache[type] = new CachedAssetList
                {
                    Assets = configs.Cast<ScriptableObject>().ToList(),
                    CacheTime = Time.realtimeSinceStartup
                };

                return configs;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AssetCache] 获取配置失败: {type.Name}, 错误: {ex.Message}");
                return Enumerable.Empty<T>();
            }
        }

        /// <summary>
        /// 清除指定类型的缓存
        /// </summary>
        public static void ClearCache<T>() where T : ScriptableObject
        {
            s_AssetCache.Remove(typeof(T));
        }

        /// <summary>
        /// 清除所有缓存
        /// </summary>
        public static void ClearAllCache()
        {
            s_AssetCache.Clear();
            Debug.Log("[AssetCache] 所有缓存已清除");
        }

        /// <summary>
        /// 手动刷新指定类型的缓存
        /// </summary>
        public static void RefreshCache<T>() where T : ScriptableObject
        {
            ClearCache<T>();
            GetConfigs<T>(); // 触发重新扫描
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 扫描指定类型的资源
        /// </summary>
        private static IEnumerable<T> ScanAssets<T>() where T : ScriptableObject
        {
            try
            {
                string typeName = typeof(T).Name;
                var guids = AssetDatabase.FindAssets($"t:{typeName}");
                
                var configs = guids
                    .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                    .Where(config => config != null)
                    .ToList();

                return configs;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AssetCache] 扫描资源失败: {typeof(T).Name}, 错误: {ex.Message}");
                return Enumerable.Empty<T>();
            }
        }

        /// <summary>
        /// 根据资源路径使相关缓存失效（手动调用）
        /// </summary>
        public static void InvalidateCacheForPath(string assetPath)
        {
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
                if (asset != null)
                {
                    var type = asset.GetType();
                    if (s_AssetCache.ContainsKey(type))
                    {
                        s_AssetCache.Remove(type);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AssetCache] 使缓存失效失败: {assetPath}, 错误: {ex.Message}");
            }
        }

        #endregion
    }
}
#endif


