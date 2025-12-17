#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Boxing.Editor
{
    /// <summary>
    /// 资源后处理器
    /// 用于监听资源导入和变化，自动清除 AssetCache 缓存
    /// </summary>
    public class ParameterEditorAssetPostprocessor : AssetPostprocessor
    {
        /// <summary>
        /// 资源导入后调用
        /// </summary>
        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            // 如果有资源变化，清除相关缓存
            if (importedAssets.Length > 0 || deletedAssets.Length > 0 || movedAssets.Length > 0)
            {
                // 检查是否有 ScriptableObject 资源变化
                bool hasScriptableObjectChange = false;
                
                foreach (var assetPath in importedAssets)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
                    if (asset != null)
                    {
                        hasScriptableObjectChange = true;
                        AssetCache.InvalidateCacheForPath(assetPath);
                    }
                }
                
                foreach (var assetPath in deletedAssets)
                {
                    // 删除的资源无法加载，直接清除所有缓存
                    hasScriptableObjectChange = true;
                }
                
                foreach (var assetPath in movedAssets)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
                    if (asset != null)
                    {
                        hasScriptableObjectChange = true;
                        AssetCache.InvalidateCacheForPath(assetPath);
                    }
                }
                
                // 如果有 ScriptableObject 变化，可以选择清除所有缓存以确保一致性
                if (hasScriptableObjectChange)
                {
                    // 注意：这里不清除所有缓存，只清除相关类型的缓存
                    // 如果需要更激进的缓存清除策略，可以调用 AssetCache.ClearAllCache()
                }
            }
        }
    }
}
#endif

