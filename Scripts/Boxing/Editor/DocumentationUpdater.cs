using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

namespace Boxing.Editor
{
    /// <summary>
    /// 文档更新工具
    /// 
    /// 功能：
    /// 1. 批量更新文档中的已弃用 API 引用
    /// 2. 同步文档内容到当前代码版本
    /// 
    /// 使用方法：
    /// 1. 在 Unity 菜单栏选择 Tools > BoxingAI > Documentation Updater
    /// 2. 点击 "更新所有文档" 按钮
    /// </summary>
    public class DocumentationUpdater : OdinEditorWindow
    {
        #region Constants

        private const string DOCUMENTATION_ROOT = "Assets/Documentation";

        // API 替换映射
        private static readonly Dictionary<string, string> API_REPLACEMENTS = new Dictionary<string, string>
        {
            // PhysicsWeight 相关
            { @"PhysicsWeight\s*=\s*PhysicsWeightCurve\.Evaluate", "MusclesPower = MusclePowerCurve.Evaluate(NormalizedTime) * MuscleMultiplier" },
            { @"PhysicsWeight\s*=\s*Curve\.Evaluate", "MusclesPower = MusclePowerCurve.Evaluate(NormalizedTime) * MuscleMultiplier" },
            { @"timelineManager\.PhysicsWeight", "timelineManager.NormalizedTime" },
            { @"m_TimelineManager\.PhysicsWeight", "m_TimelineManager.NormalizedTime" },
            { @"PhysicsWeight:", "NormalizedTime:" },
            { @"物理权重（PhysicsWeight）", "归一化时间（NormalizedTime）和肌肉力量（MusclesPower）" },
            { @"物理权重", "归一化时间" },
            { @"PhysicsWeight", "NormalizedTime" },
            
            // PhysicsWeightCurve 相关
            { @"PhysicsWeightCurve", "MusclePowerCurve" },
            { @"物理权重曲线", "肌肉力量曲线" },
            { @"PhysicsWeightCurve\.Evaluate", "MusclePowerCurve.Evaluate" },
            
            // BaseDamage 相关
            { @"BaseDamage\s*=\s*Impulse", "PhysicalDamage = Impulse" },
            { @"BaseDamage\s*=\s*damage", "PhysicalDamage = damage" },
            { @"BaseDamage:", "PhysicalDamage:" },
            { @"基础伤害值", "伤害倍率（乘以物理计算的伤害值）" },
            { @"基础伤害", "物理伤害" },
            { @"BaseDamage", "DamageMultiplier" },
            
            // RagdollBlend 相关
            { @"RagdollBlend\s*=\s*PhysicsWeight", "RagdollBlend = 1.0f  // 始终保持物理驱动，确保碰撞体有效" },
            { @"RagdollBlend\s*=\s*physicsWeight", "RagdollBlend = 1.0f  // 始终保持物理驱动" },
            { @"ragdoll\.RagdollBlend\s*=\s*physicsWeight", "ragdoll.RagdollBlend = 1.0f  // 始终保持物理驱动" },
            { @"同步.*PhysicsWeight.*RagdollBlend", "始终保持 RagdollBlend = 1.0，使用 MusclesPower 控制物理硬度" },
            
            // 系统描述更新
            { @"使用.*PhysicsWeight.*控制.*RagdollBlend", "使用 MusclesPower 控制物理硬度，RagdollBlend 始终保持 1.0" },
            { @"PhysicsWeight.*RagdollBlend.*同步", "RagdollBlend 始终保持 1.0，使用 MusclesPower 动态调整物理硬度" },
        };

        // 需要添加说明的段落
        private static readonly Dictionary<string, string> ADDITIONAL_NOTES = new Dictionary<string, string>
        {
            { "归一化时间", "\n\n**注意**：当前系统使用 `NormalizedTime` 采样 `MusclePowerCurve` 来设置 `MusclesPower`，而不是使用 `PhysicsWeight` 控制 `RagdollBlend`。" },
            { "MusclePowerCurve", "\n\n**当前系统**：使用 `MusclePowerCurve` 定义动作执行期间的肌肉硬度变化曲线（0.0-1.0），通过 `NormalizedTime` 采样并乘以 `MuscleMultiplier` 得到最终的 `MusclesPower`。" },
            { "DamageMultiplier", "\n\n**当前系统**：`DamageMultiplier` 作为伤害倍率，乘以物理计算的伤害值（`Impulse × ImpulseToDamageFactor`）。默认值为 1.0，表示不改变物理伤害。" },
        };

        #endregion

        #region Odin Window

        [MenuItem("Tools/BoxingAI/Documentation Updater")]
        private static void OpenWindow()
        {
            GetWindow<DocumentationUpdater>("文档更新工具").Show();
        }

        #endregion

        #region UI Fields

        [Title("文档更新工具")]
        [InfoBox("此工具将批量更新 Documentation 文件夹中的 Markdown 文件，将已弃用的 API 引用更新为新的 API。", InfoMessageType.Info)]
        
        [Button("更新所有文档", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1f)]
        [PropertyOrder(1)]
        private void UpdateAllDocuments()
        {
            try
            {
                EditorUtility.DisplayProgressBar("更新文档", "正在扫描文件...", 0f);
                
                var result = UpdateDocumentsInternal();
                
                EditorUtility.ClearProgressBar();
                
                if (result.Success)
                {
                    EditorUtility.DisplayDialog("更新完成", 
                        $"成功更新 {result.UpdatedCount} 个文件\n\n" +
                        $"详细信息请查看控制台日志。", 
                        "确定");
                    
                    AssetDatabase.Refresh();
                }
                else
                {
                    EditorUtility.DisplayDialog("更新失败", 
                        $"更新过程中发生错误：\n{result.ErrorMessage}", 
                        "确定");
                }
            }
            catch (Exception ex)
            {
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("错误", 
                    $"发生未预期的错误：\n{ex.Message}", 
                    "确定");
                Debug.LogError($"[DocumentationUpdater] 错误: {ex}");
            }
        }

        [Button("预览更新计划", ButtonSizes.Medium), GUIColor(0.8f, 0.8f, 0.4f)]
        [PropertyOrder(2)]
        private void PreviewUpdates()
        {
            var plan = GenerateUpdatePlan();
            
            var message = "更新计划预览：\n\n";
            foreach (var item in plan)
            {
                message += $"📄 {item.FileName}\n";
                message += $"   替换次数: {item.ReplacementCount}\n\n";
            }
            
            EditorUtility.DisplayDialog("更新计划预览", message, "确定");
        }

        [Title("API 替换规则")]
        [InfoBox("文档中的以下 API 将被更新：\n- PhysicsWeight → NormalizedTime / MusclesPower\n- PhysicsWeightCurve → MusclePowerCurve\n- BaseDamage → DamageMultiplier", InfoMessageType.Info)]
        [ReadOnly, ShowInInspector, PropertyOrder(10)]
        private Dictionary<string, string> ReplacementRules => API_REPLACEMENTS;

        #endregion

        #region Core Logic

        private struct UpdateResult
        {
            public bool Success;
            public int UpdatedCount;
            public string ErrorMessage;
        }

        private struct UpdatePlan
        {
            public string FileName;
            public int ReplacementCount;
        }

        private UpdateResult UpdateDocumentsInternal()
        {
            var result = new UpdateResult { Success = true };
            var updatedFiles = new List<string>();

            try
            {
                // 获取所有 Markdown 文件
                var allMdFiles = GetAllMarkdownFiles();
                Debug.Log($"[DocumentationUpdater] 找到 {allMdFiles.Count} 个 Markdown 文件");

                // 处理每个文件
                for (int i = 0; i < allMdFiles.Count; i++)
                {
                    var filePath = allMdFiles[i];
                    EditorUtility.DisplayProgressBar("更新文档", 
                        $"正在处理: {Path.GetFileName(filePath)}", 
                        (float)i / allMdFiles.Count);

                    var updateCount = UpdateDocumentFile(filePath);
                    if (updateCount > 0)
                    {
                        updatedFiles.Add(filePath);
                        Debug.Log($"[DocumentationUpdater] ✓ 已更新: {Path.GetFileName(filePath)} ({updateCount} 处替换)");
                    }
                }

                EditorUtility.DisplayProgressBar("更新文档", "完成", 1f);

                // 输出报告
                Debug.Log($"[DocumentationUpdater] ========== 更新完成 ==========");
                Debug.Log($"[DocumentationUpdater] 已更新: {updatedFiles.Count} 个文件");
                
                if (updatedFiles.Count > 0)
                {
                    Debug.Log($"[DocumentationUpdater] 更新的文件列表:");
                    foreach (var file in updatedFiles)
                    {
                        Debug.Log($"  - {Path.GetFileName(file)}");
                    }
                }

                result.UpdatedCount = updatedFiles.Count;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                Debug.LogError($"[DocumentationUpdater] 更新过程中发生错误: {ex}");
            }

            return result;
        }

        private List<UpdatePlan> GenerateUpdatePlan()
        {
            var plan = new List<UpdatePlan>();
            var allMdFiles = GetAllMarkdownFiles();

            foreach (var filePath in allMdFiles)
            {
                var content = File.ReadAllText(filePath, Encoding.UTF8);
                int replacementCount = 0;

                foreach (var kvp in API_REPLACEMENTS)
                {
                    var matches = Regex.Matches(content, kvp.Key, RegexOptions.IgnoreCase);
                    replacementCount += matches.Count;
                }

                if (replacementCount > 0)
                {
                    plan.Add(new UpdatePlan
                    {
                        FileName = Path.GetFileName(filePath),
                        ReplacementCount = replacementCount
                    });
                }
            }

            return plan;
        }

        private int UpdateDocumentFile(string filePath)
        {
            var content = File.ReadAllText(filePath, Encoding.UTF8);
            var originalContent = content;
            int totalReplacements = 0;

            // 应用所有替换规则
            foreach (var kvp in API_REPLACEMENTS)
            {
                var pattern = kvp.Key;
                var replacement = kvp.Value;
                
                // 使用正则表达式进行替换
                var regex = new Regex(pattern, RegexOptions.IgnoreCase);
                var matches = regex.Matches(content);
                
                if (matches.Count > 0)
                {
                    content = regex.Replace(content, replacement);
                    totalReplacements += matches.Count;
                }
            }

            // 添加额外的说明（如果内容包含特定关键词）
            foreach (var kvp in ADDITIONAL_NOTES)
            {
                if (content.Contains(kvp.Key) && !content.Contains(kvp.Value))
                {
                    // 在包含关键词的段落后添加说明
                    var notePattern = $@"({Regex.Escape(kvp.Key)}[^\n]*)";
                    var noteRegex = new Regex(notePattern, RegexOptions.IgnoreCase);
                    content = noteRegex.Replace(content, $"$1{kvp.Value}", 1); // 只替换第一个匹配
                }
            }

            // 如果内容有变化，保存文件
            if (content != originalContent)
            {
                File.WriteAllText(filePath, content, Encoding.UTF8);
                return totalReplacements;
            }

            return 0;
        }

        private List<string> GetAllMarkdownFiles()
        {
            var files = new List<string>();
            var rootPath = DOCUMENTATION_ROOT.Replace("Assets/", Application.dataPath + "/");
            
            if (!Directory.Exists(rootPath))
            {
                Debug.LogError($"[DocumentationUpdater] ❌ Documentation 文件夹不存在: {rootPath}");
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

        #endregion
    }
}

