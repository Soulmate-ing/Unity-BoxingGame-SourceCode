using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

namespace Boxing.Editor
{
    /// <summary>
    /// 文档整理工具
    /// 
    /// 功能：
    /// 1. 自动整理 Documentation 文件夹中的 Markdown 文件
    /// 2. 根据分类规则将文件移动到对应的子文件夹
    /// 3. 生成整理报告
    /// 
    /// 使用方法：
    /// 1. 在 Unity 菜单栏选择 Tools > BoxingAI > Documentation Organizer
    /// 2. 点击 "整理文档" 按钮
    /// </summary>
    public class DocumentationOrganizer : OdinEditorWindow
    {
        #region Constants

        private const string DOCUMENTATION_ROOT = "Assets/Documentation";
        
        // 分类映射：文件名关键词 -> 目标文件夹
        // 支持新旧文件夹名称的映射
        private static readonly Dictionary<string, string> FILE_CATEGORY_MAP = new Dictionary<string, string>
        {
            // 数据参考 (08_数据参考)
            { "项目常量数据清单", "08_数据参考" },
            { "项目可调参数完整清单", "08_数据参考" },
            
            // 分析报告 (05_分析报告)
            { "代码状态与待开发功能清单", "05_分析报告" },
            { "项目架构设计评估报告", "05_分析报告" },
            { "项目漏洞与问题分析报告", "05_分析报告" },
            { "关键脚本功能清单完成度检查", "05_分析报告" },
            { "1_Input代码审查报告", "05_分析报告" },
            
            // 开发进度 (06_开发进度)
            { "占位方法和占位符清单", "06_开发进度" },
            { "项目开发进度报告", "06_开发进度" },
            { "第一周开发总结", "06_开发进度" },
            { "11.27代码冗余和问题分析", "06_开发进度" },
            { "11.27工作总结", "06_开发进度" },
            { "VoiceCommandSystem_第一周开发总结", "06_开发进度" },
            
            // 修复记录 (07_修复记录)
            { "DamageHandler和HealthSystem修复记录", "07_修复记录" },
            { "架构修复记录", "07_修复记录" },
            
            // 配置指南 (02_配置指南)
            { "BoxingAI系统配置完整指南", "02_配置指南" },
            { "数据计算公式文档", "02_配置指南" },
            { "游戏配置数据完整清单", "02_配置指南" },
            { "CommandRegistry使用说明", "02_配置指南" },
            { "CommandMappingConfig说明", "02_配置指南" },
            { "RagdollCollisionReceiver配置步骤", "02_配置指南" },
            { "正常受击流程和日志说明", "02_配置指南" },
            { "物理碰撞穿透问题排查", "02_配置指南" },
            
            // 新手指南 (03_新手指南)
            { "物理系统核心实现详解", "03_新手指南" },
            { "数据流传输", "03_新手指南" },
            
            // 架构设计 (01_架构设计)
            { "系统概述", "01_架构设计" },
            { "输入与AI系统详细文档", "01_架构设计" },
            { "命令系统详细文档", "01_架构设计" },
            { "状态机系统详细文档", "01_架构设计" },
            { "角色系统详细文档", "01_架构设计" },
            { "战斗系统详细文档", "01_架构设计" },
        };

        // 旧文件夹名称 -> 新文件夹名称的映射
        private static readonly Dictionary<string, string> FOLDER_RENAME_MAP = new Dictionary<string, string>
        {
            { "Architecture", "01_架构设计" },
            { "配置指南", "02_配置指南" },
            { "新手指南", "03_新手指南" },
            { "API", "04_API参考" },
            { "分析报告", "05_分析报告" },
            { "开发进度总结", "06_开发进度" },
            { "修复记录", "07_修复记录" },
        };

        #endregion

        #region Odin Window

        [MenuItem("Tools/BoxingAI/Documentation Organizer")]
        private static void OpenWindow()
        {
            GetWindow<DocumentationOrganizer>("文档整理工具").Show();
        }

        #endregion

        #region UI Fields

        [Title("文档整理工具")]
        [InfoBox("此工具将自动整理 Documentation 文件夹中的 Markdown 文件，根据分类规则将文件移动到对应的子文件夹。", InfoMessageType.Info)]
        
        [Button("整理文档", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1f)]
        [PropertyOrder(1)]
        private void OrganizeDocuments()
        {
            try
            {
                EditorUtility.DisplayProgressBar("整理文档", "正在扫描文件...", 0f);
                
                var result = OrganizeDocumentsInternal();
                
                EditorUtility.ClearProgressBar();
                
                if (result.Success)
                {
                    EditorUtility.DisplayDialog("整理完成", 
                        $"成功整理 {result.MovedCount} 个文件\n\n" +
                        $"详细信息请查看控制台日志。", 
                        "确定");
                    
                    AssetDatabase.Refresh();
                }
                else
                {
                    EditorUtility.DisplayDialog("整理失败", 
                        $"整理过程中发生错误：\n{result.ErrorMessage}", 
                        "确定");
                }
            }
            catch (Exception ex)
            {
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("错误", 
                    $"发生未预期的错误：\n{ex.Message}", 
                    "确定");
                Debug.LogError($"[DocumentationOrganizer] 错误: {ex}");
            }
        }

        [Button("预览整理计划", ButtonSizes.Medium), GUIColor(0.8f, 0.8f, 0.4f)]
        [PropertyOrder(2)]
        private void PreviewOrganization()
        {
            var plan = GenerateOrganizationPlan();
            
            var message = "整理计划预览：\n\n";
            foreach (var item in plan)
            {
                message += $"📄 {item.FileName}\n";
                message += $"   → {item.TargetFolder}\n\n";
            }
            
            EditorUtility.DisplayDialog("整理计划预览", message, "确定");
        }

        [Button("创建缺失的文件夹", ButtonSizes.Medium), GUIColor(0.4f, 1f, 0.4f)]
        [PropertyOrder(3)]
        private void CreateMissingFolders()
        {
            CreateAllCategoryFolders();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("完成", "已创建所有缺失的文件夹", "确定");
        }

        [Title("分类规则")]
        [InfoBox("文件将根据文件名中的关键词自动分类到对应的文件夹。", InfoMessageType.Info)]
        [ReadOnly, ShowInInspector, PropertyOrder(10)]
        private Dictionary<string, string> CategoryRules => FILE_CATEGORY_MAP;

        #endregion

        #region Core Logic

        private struct OrganizationResult
        {
            public bool Success;
            public int MovedCount;
            public int SkippedCount;
            public string ErrorMessage;
        }

        private struct OrganizationPlan
        {
            public string FileName;
            public string CurrentPath;
            public string TargetFolder;
            public string TargetPath;
        }

        private OrganizationResult OrganizeDocumentsInternal()
        {
            var result = new OrganizationResult { Success = true };
            var movedFiles = new List<string>();
            var skippedFiles = new List<string>();

            try
            {
                // 1. 创建所有分类文件夹
                CreateAllCategoryFolders();

                // 2. 获取所有 Markdown 文件
                var allMdFiles = GetAllMarkdownFiles();
                Debug.Log($"[DocumentationOrganizer] 找到 {allMdFiles.Count} 个 Markdown 文件");

                // 3. 处理每个文件
                for (int i = 0; i < allMdFiles.Count; i++)
                {
                    var filePath = allMdFiles[i];
                    EditorUtility.DisplayProgressBar("整理文档", 
                        $"正在处理: {Path.GetFileName(filePath)}", 
                        (float)i / allMdFiles.Count);

                    var fileName = Path.GetFileNameWithoutExtension(filePath);
                    var relativePath = filePath.Replace("Assets/", "");

                    // 跳过 README.md
                    if (fileName.Equals("README", StringComparison.OrdinalIgnoreCase))
                    {
                        skippedFiles.Add(filePath);
                        continue;
                    }

                    // 查找目标文件夹
                    string targetFolder = FindTargetFolder(fileName);
                    
                    if (string.IsNullOrEmpty(targetFolder))
                    {
                        Debug.LogWarning($"[DocumentationOrganizer] ⚠️ 未找到文件 '{fileName}' 的分类规则，跳过");
                        skippedFiles.Add(filePath);
                        continue;
                    }

                    // 检查是否已经在目标文件夹中（支持新旧文件夹名称）
                    var currentFolder = Path.GetDirectoryName(relativePath).Replace("\\", "/");
                    var normalizedCurrentFolder = NormalizeFolderName(currentFolder);
                    var normalizedTargetFolder = NormalizeFolderName(targetFolder);
                    
                    if (normalizedCurrentFolder.Contains(normalizedTargetFolder) || 
                        currentFolder.Contains(targetFolder))
                    {
                        Debug.Log($"[DocumentationOrganizer] ✓ 文件 '{fileName}' 已在目标文件夹中，跳过");
                        skippedFiles.Add(filePath);
                        continue;
                    }

                    // 移动文件
                    var targetPath = $"{DOCUMENTATION_ROOT}/{targetFolder}/{Path.GetFileName(filePath)}";
                    
                    if (File.Exists(targetPath))
                    {
                        Debug.LogWarning($"[DocumentationOrganizer] ⚠️ 目标文件已存在: {targetPath}，跳过");
                        skippedFiles.Add(filePath);
                        continue;
                    }

                    // 执行移动
                    var error = AssetDatabase.MoveAsset(filePath, targetPath);
                    if (string.IsNullOrEmpty(error))
                    {
                        movedFiles.Add(filePath);
                        Debug.Log($"[DocumentationOrganizer] ✓ 已移动: {fileName} → {targetFolder}");
                    }
                    else
                    {
                        Debug.LogError($"[DocumentationOrganizer] ❌ 移动失败: {fileName} - {error}");
                        result.Success = false;
                        result.ErrorMessage = error;
                    }
                }

                EditorUtility.DisplayProgressBar("整理文档", "完成", 1f);

                // 4. 输出报告
                Debug.Log($"[DocumentationOrganizer] ========== 整理完成 ==========");
                Debug.Log($"[DocumentationOrganizer] 已移动: {movedFiles.Count} 个文件");
                Debug.Log($"[DocumentationOrganizer] 已跳过: {skippedFiles.Count} 个文件");
                
                if (movedFiles.Count > 0)
                {
                    Debug.Log($"[DocumentationOrganizer] 移动的文件列表:");
                    foreach (var file in movedFiles)
                    {
                        Debug.Log($"  - {Path.GetFileName(file)}");
                    }
                }

                result.MovedCount = movedFiles.Count;
                result.SkippedCount = skippedFiles.Count;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                Debug.LogError($"[DocumentationOrganizer] 整理过程中发生错误: {ex}");
            }

            return result;
        }

        private List<OrganizationPlan> GenerateOrganizationPlan()
        {
            var plan = new List<OrganizationPlan>();
            var allMdFiles = GetAllMarkdownFiles();

            foreach (var filePath in allMdFiles)
            {
                var fileName = Path.GetFileNameWithoutExtension(filePath);
                var relativePath = filePath.Replace("Assets/", "");

                // 跳过 README.md
                if (fileName.Equals("README", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string targetFolder = FindTargetFolder(fileName);
                
                if (!string.IsNullOrEmpty(targetFolder))
                {
                    var currentFolder = Path.GetDirectoryName(relativePath).Replace("\\", "/");
                    if (!currentFolder.Contains(targetFolder))
                    {
                        plan.Add(new OrganizationPlan
                        {
                            FileName = fileName,
                            CurrentPath = relativePath,
                            TargetFolder = targetFolder,
                            TargetPath = $"{DOCUMENTATION_ROOT}/{targetFolder}/{Path.GetFileName(filePath)}"
                        });
                    }
                }
            }

            return plan;
        }

        private List<string> GetAllMarkdownFiles()
        {
            var files = new List<string>();
            var rootPath = DOCUMENTATION_ROOT.Replace("Assets/", Application.dataPath + "/");
            
            if (!Directory.Exists(rootPath))
            {
                Debug.LogError($"[DocumentationOrganizer] ❌ Documentation 文件夹不存在: {rootPath}");
                return files;
            }

            // 递归查找所有 .md 文件
            var allFiles = Directory.GetFiles(rootPath, "*.md", SearchOption.AllDirectories);
            
            foreach (var file in allFiles)
            {
                var relativePath = "Assets" + file.Replace(Application.dataPath, "").Replace("\\", "/");
                files.Add(relativePath);
            }

            return files;
        }

        private string FindTargetFolder(string fileName)
        {
            // 精确匹配
            foreach (var kvp in FILE_CATEGORY_MAP)
            {
                if (fileName.Contains(kvp.Key))
                {
                    return kvp.Value;
                }
            }

            return null;
        }

        private void CreateAllCategoryFolders()
        {
            var folders = new HashSet<string>();
            
            // 收集所有需要的文件夹
            foreach (var folder in FILE_CATEGORY_MAP.Values)
            {
                folders.Add(folder);
            }

            // 创建文件夹
            foreach (var folder in folders)
            {
                var folderPath = $"{DOCUMENTATION_ROOT}/{folder}";
                if (!AssetDatabase.IsValidFolder(folderPath))
                {
                    var parentPath = DOCUMENTATION_ROOT;
                    var folderName = folder;
                    
                    // 如果文件夹名包含路径分隔符，需要创建父文件夹
                    if (folder.Contains("/"))
                    {
                        var parts = folder.Split('/');
                        folderName = parts[parts.Length - 1];
                        for (int i = 0; i < parts.Length - 1; i++)
                        {
                            parentPath = $"{parentPath}/{parts[i]}";
                            if (!AssetDatabase.IsValidFolder(parentPath))
                            {
                                AssetDatabase.CreateFolder(Path.GetDirectoryName(parentPath).Replace("\\", "/"), parts[i]);
                            }
                        }
                    }

                    var guid = AssetDatabase.CreateFolder(parentPath, folderName);
                    if (!string.IsNullOrEmpty(guid))
                    {
                        Debug.Log($"[DocumentationOrganizer] ✓ 已创建文件夹: {folderPath}");
                    }
                    else
                    {
                        Debug.LogWarning($"[DocumentationOrganizer] ⚠️ 创建文件夹失败: {folderPath}");
                    }
                }
            }
        }

        private string NormalizeFolderName(string folderName)
        {
            // 标准化文件夹名称，用于比较
            // 移除数字前缀和空格
            var normalized = folderName;
            
            // 检查是否是旧文件夹名称
            foreach (var kvp in FOLDER_RENAME_MAP)
            {
                if (normalized.Contains(kvp.Key))
                {
                    normalized = normalized.Replace(kvp.Key, kvp.Value);
                }
            }
            
            return normalized;
        }

        #endregion
    }
}

