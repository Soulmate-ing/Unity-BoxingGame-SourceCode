using System.IO;
using UnityEditor;
using UnityEngine;

namespace Boxing.Editor
{
    /// <summary>
    /// 清理孤立的 .meta 文件工具
    /// 
    /// 功能：
    /// 1. 扫描 Documentation 文件夹
    /// 2. 查找所有 .meta 文件
    /// 3. 检查对应的资源文件是否存在
    /// 4. 删除孤立的 .meta 文件
    /// 
    /// 使用方法：
    /// 在 Unity 菜单栏选择 Tools > BoxingAI > Cleanup Orphaned Meta Files
    /// </summary>
    public class CleanupOrphanedMetaFiles
    {
        [MenuItem("Tools/BoxingAI/Cleanup Orphaned Meta Files")]
        private static void CleanupOrphanedMetaFilesInDocumentation()
        {
            string documentationPath = "Assets/Documentation";
            
            if (!Directory.Exists(documentationPath))
            {
                Debug.LogWarning($"[CleanupOrphanedMetaFiles] Documentation 文件夹不存在: {documentationPath}");
                return;
            }

            int cleanedCount = 0;
            var orphanedMetaFiles = new System.Collections.Generic.List<string>();

            // 递归查找所有 .meta 文件
            var allMetaFiles = Directory.GetFiles(documentationPath, "*.meta", SearchOption.AllDirectories);

            foreach (var metaFilePath in allMetaFiles)
            {
                // 获取对应的资源文件路径（移除 .meta 扩展名）
                string assetPath = metaFilePath.Substring(0, metaFilePath.Length - 5); // 移除 ".meta"

                // 检查资源文件是否存在
                if (!File.Exists(assetPath) && !Directory.Exists(assetPath))
                {
                    orphanedMetaFiles.Add(metaFilePath);
                }
            }

            if (orphanedMetaFiles.Count == 0)
            {
                Debug.Log("[CleanupOrphanedMetaFiles] ✓ 没有发现孤立的 .meta 文件");
                return;
            }

            // 显示确认对话框
            string message = $"发现 {orphanedMetaFiles.Count} 个孤立的 .meta 文件：\n\n";
            foreach (var file in orphanedMetaFiles)
            {
                message += $"  - {file}\n";
            }
            message += "\n是否删除这些文件？";

            if (EditorUtility.DisplayDialog("清理孤立的 .meta 文件", message, "删除", "取消"))
            {
                foreach (var metaFile in orphanedMetaFiles)
                {
                    try
                    {
                        File.Delete(metaFile);
                        cleanedCount++;
                        Debug.Log($"[CleanupOrphanedMetaFiles] ✓ 已删除: {metaFile}");
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[CleanupOrphanedMetaFiles] ✗ 删除失败: {metaFile}\n错误: {ex.Message}");
                    }
                }

                // 刷新资源数据库
                AssetDatabase.Refresh();

                Debug.Log($"[CleanupOrphanedMetaFiles] ========== 清理完成 ==========");
                Debug.Log($"[CleanupOrphanedMetaFiles] 已删除 {cleanedCount} 个孤立的 .meta 文件");
            }
        }
    }
}

