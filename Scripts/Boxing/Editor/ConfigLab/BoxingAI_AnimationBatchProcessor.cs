#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Boxing.Editor.ConfigLab
{
    /// <summary>
    /// BoxingAI 动画批量处理器
    /// 
    /// 功能：
    /// 1. 批量将动画文件修改为人形（Humanoid）Rig
    /// 2. 批量复制骨骼（Avatar）设置
    /// </summary>
    public class BoxingAI_AnimationBatchProcessor : OdinEditorWindow
    {
        #region Menu Item

        [MenuItem("BoxingAI/动画批量处理器")]
        private static void OpenWindow() => GetWindow<BoxingAI_AnimationBatchProcessor>("动画批量处理器").Show();

        #endregion

        #region 批量处理动画

        [TabGroup("批量处理", "选择动画文件")]
        [Title("动画批量处理工具", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("批量处理/选择动画文件/文件选择", false)]
        [LabelText("动画文件列表"), LabelWidth(140)]
        [InfoBox("选择要批量处理的动画文件（FBX、动画文件等）", InfoMessageType.Info)]
        [GUIColor(0.97f, 0.98f, 1.0f, 0.6f)]
        [ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "GetAnimationFileName")]
        public List<Object> SelectedAnimationFiles = new List<Object>();

        [BoxGroup("批量处理/选择动画文件/文件选择")]
        [PropertySpace(8)]
        [Button("从 Project 窗口选择", ButtonSizes.Medium)]
        [GUIColor(0.4f, 0.6f, 0.8f)]
        private void SelectFromProjectWindow()
        {
            var selected = Selection.objects.Where(obj => 
                obj is GameObject || 
                AssetDatabase.GetAssetPath(obj).EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) ||
                AssetDatabase.GetAssetPath(obj).EndsWith(".anim", System.StringComparison.OrdinalIgnoreCase)
            ).ToList();

            if (selected.Count > 0)
            {
                SelectedAnimationFiles = selected;
                EditorUtility.DisplayDialog("选择完成", $"已选择 {selected.Count} 个文件", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("提示", "请在 Project 窗口中选择动画文件（FBX 或 .anim）", "确定");
            }
        }

        [BoxGroup("批量处理/选择动画文件/文件选择")]
        [PropertySpace(5)]
        [Button("清空列表", ButtonSizes.Small)]
        [GUIColor(0.8f, 0.4f, 0.4f)]
        private void ClearFileList()
        {
            SelectedAnimationFiles.Clear();
        }

        [PropertySpace(15)]
        [BoxGroup("批量处理/选择动画文件/文件信息", false)]
        [Title("文件信息", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(5)]
        [InfoBox("当前选择的文件信息", InfoMessageType.Info)]
        [GUIColor(0.98f, 0.98f, 0.98f, 0.6f)]
        private string FileListInfo => GetFileListInfo();

        #endregion

        #region 骨骼源设置

        [TabGroup("批量处理", "骨骼源设置")]
        [Title("骨骼源设置", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("批量处理/骨骼源设置/源骨骼", false)]
        [LabelText("源骨骼文件"), LabelWidth(140)]
        [AssetSelector(Paths = "Assets")]
        [InfoBox("选择一个已配置好人形骨骼的模型文件作为源，将复制其骨骼设置到所有选中的动画文件", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.98f, 0.92f, 0.6f)]
        public GameObject SourceSkeletonAsset;

        [PropertySpace(15)]
        [BoxGroup("批量处理/骨骼源设置/源骨骼信息", false)]
        [Title("源骨骼信息", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(5)]
        [ShowIf("@SourceSkeletonAsset != null")]
        [InfoBox("源骨骼文件信息", InfoMessageType.Info)]
        [GUIColor(0.98f, 0.98f, 0.98f, 0.6f)]
        private string SourceSkeletonInfo => GetSourceSkeletonInfo();

        #endregion

        #region 处理选项

        [TabGroup("批量处理", "处理选项")]
        [Title("处理选项", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("批量处理/处理选项/基本选项", false)]
        [Title("基本选项", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [LabelText("设置为 Humanoid"), LabelWidth(160)]
        [InfoBox("将所有选中的动画文件设置为 Humanoid Rig 类型", InfoMessageType.Info)]
        public bool SetToHumanoid = true;

        [BoxGroup("批量处理/处理选项/基本选项")]
        [PropertySpace(10)]
        [LabelText("复制骨骼设置"), LabelWidth(160)]
        [ShowIf("@SourceSkeletonAsset != null")]
        [InfoBox("从源骨骼文件复制 Avatar 设置到所有选中的动画文件", InfoMessageType.Info)]
        public bool CopySkeletonSettings = true;

        [PropertySpace(20)]
        [BoxGroup("批量处理/处理选项/高级选项", false)]
        [Title("高级选项", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [LabelText("优化游戏对象"), LabelWidth(160)]
        [InfoBox("优化动画中的游戏对象层级结构", InfoMessageType.Info)]
        public bool OptimizeGameObjects = true;

        [BoxGroup("批量处理/处理选项/高级选项")]
        [PropertySpace(10)]
        [LabelText("导入动画"), LabelWidth(160)]
        [InfoBox("是否导入动画数据", InfoMessageType.Info)]
        public bool ImportAnimation = true;

        [BoxGroup("批量处理/处理选项/高级选项")]
        [PropertySpace(10)]
        [LabelText("动画压缩"), LabelWidth(160)]
        [ValueDropdown("GetAnimationCompressionOptions")]
        [InfoBox("动画压缩方式", InfoMessageType.Info)]
        public ModelImporterAnimationCompression AnimationCompression = ModelImporterAnimationCompression.KeyframeReductionAndCompression;

        #endregion

        #region 执行处理

        [TabGroup("批量处理", "执行处理")]
        [Title("执行批量处理", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("批量处理/执行处理/处理按钮", false)]
        [Title("处理操作", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [Button("执行批量处理", ButtonSizes.Large)]
        [EnableIf("@SelectedAnimationFiles.Count > 0 && (SetToHumanoid || (CopySkeletonSettings && SourceSkeletonAsset != null))")]
        [InfoBox("执行批量处理操作。请确保已选择动画文件和设置选项。", InfoMessageType.Info)]
        [GUIColor(0.3f, 0.7f, 0.3f)]
        private void ExecuteBatchProcess()
        {
            if (SelectedAnimationFiles.Count == 0)
            {
                EditorUtility.DisplayDialog("错误", "请先选择要处理的动画文件！", "确定");
                return;
            }

            if (CopySkeletonSettings && SourceSkeletonAsset == null)
            {
                EditorUtility.DisplayDialog("错误", "复制骨骼设置需要先选择源骨骼文件！", "确定");
                return;
            }

            if (!SetToHumanoid && !CopySkeletonSettings)
            {
                EditorUtility.DisplayDialog("错误", "请至少选择一个处理选项！", "确定");
                return;
            }

            // 获取源骨骼的 Avatar 设置
            Avatar sourceAvatar = null;
            if (CopySkeletonSettings && SourceSkeletonAsset != null)
            {
                var sourcePath = AssetDatabase.GetAssetPath(SourceSkeletonAsset);
                var sourceImporter = AssetImporter.GetAtPath(sourcePath) as ModelImporter;
                if (sourceImporter != null && sourceImporter.animationType == ModelImporterAnimationType.Human)
                {
                    sourceAvatar = sourceImporter.sourceAvatar;
                }
            }

            int successCount = 0;
            int failCount = 0;
            List<string> failedFiles = new List<string>();

            // 处理每个文件
            foreach (var obj in SelectedAnimationFiles)
            {
                string assetPath = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(assetPath))
                {
                    failCount++;
                    failedFiles.Add(obj.name + " (无法获取路径)");
                    continue;
                }

                ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (importer == null)
                {
                    failCount++;
                    failedFiles.Add(assetPath + " (不是模型文件)");
                    continue;
                }

                try
                {
                    bool modified = false;

                    // 设置为 Humanoid
                    if (SetToHumanoid && importer.animationType != ModelImporterAnimationType.Human)
                    {
                        importer.animationType = ModelImporterAnimationType.Human;
                        modified = true;
                    }

                    // 复制骨骼设置
                    if (CopySkeletonSettings && sourceAvatar != null)
                    {
                        importer.sourceAvatar = sourceAvatar;
                        modified = true;
                    }

                    // 应用高级选项
                    if (OptimizeGameObjects)
                    {
                        importer.optimizeGameObjects = true;
                        modified = true;
                    }

                    if (ImportAnimation)
                    {
                        importer.importAnimation = true;
                        modified = true;
                    }

                    importer.animationCompression = AnimationCompression;
                    modified = true;

                    if (modified)
                    {
                        EditorUtility.SetDirty(importer);
                        importer.SaveAndReimport();
                        successCount++;
                    }
                }
                catch (System.Exception ex)
                {
                    failCount++;
                    failedFiles.Add(assetPath + $" (错误: {ex.Message})");
                }
            }

            // 显示结果
            string resultMessage = $"处理完成！\n\n成功: {successCount} 个\n失败: {failCount} 个";
            if (failedFiles.Count > 0)
            {
                resultMessage += "\n\n失败的文件：\n" + string.Join("\n", failedFiles.Take(10));
                if (failedFiles.Count > 10)
                {
                    resultMessage += $"\n... 还有 {failedFiles.Count - 10} 个文件失败";
                }
            }

            EditorUtility.DisplayDialog("批量处理完成", resultMessage, "确定");
            AssetDatabase.Refresh();
        }

        [BoxGroup("批量处理/执行处理/处理按钮")]
        [PropertySpace(8)]
        [Button("预览处理结果", ButtonSizes.Medium)]
        [EnableIf("@SelectedAnimationFiles.Count > 0")]
        [InfoBox("预览处理后的结果，不会实际修改文件", InfoMessageType.Info)]
        [GUIColor(0.5f, 0.7f, 0.9f)]
        private void PreviewProcessResult()
        {
            if (SelectedAnimationFiles.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "请先选择要处理的动画文件！", "确定");
                return;
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("预览处理结果：");
            sb.AppendLine("");

            foreach (var obj in SelectedAnimationFiles)
            {
                string assetPath = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(assetPath))
                {
                    sb.AppendLine($"{obj.name}: ❌ 无法获取路径");
                    continue;
                }

                ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (importer == null)
                {
                    sb.AppendLine($"{assetPath}: ❌ 不是模型文件");
                    continue;
                }

                sb.AppendLine($"{Path.GetFileName(assetPath)}:");
                sb.AppendLine($"  当前 Rig 类型: {importer.animationType}");
                
                if (SetToHumanoid)
                {
                    sb.AppendLine($"  → 将设置为: Humanoid");
                }

                if (CopySkeletonSettings && SourceSkeletonAsset != null)
                {
                    sb.AppendLine($"  → 将复制骨骼设置");
                }

                sb.AppendLine("");
            }

            EditorUtility.DisplayDialog("预览结果", sb.ToString(), "确定");
        }

        #endregion

        #region Helper Methods

        private string GetAnimationFileName(int index)
        {
            if (index < 0 || index >= SelectedAnimationFiles.Count)
                return "未知";
            
            var obj = SelectedAnimationFiles[index];
            if (obj == null)
                return "空引用";

            string path = AssetDatabase.GetAssetPath(obj);
            return string.IsNullOrEmpty(path) ? obj.name : Path.GetFileName(path);
        }

        private string GetFileListInfo()
        {
            if (SelectedAnimationFiles.Count == 0)
                return "未选择任何文件";

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine($"已选择 {SelectedAnimationFiles.Count} 个文件：");
            sb.AppendLine("");

            int validCount = 0;
            foreach (var obj in SelectedAnimationFiles.Take(10))
            {
                if (obj == null) continue;

                string path = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(path))
                {
                    sb.AppendLine($"  • {obj.name} (无效路径)");
                    continue;
                }

                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null)
                {
                    validCount++;
                    sb.AppendLine($"  • {Path.GetFileName(path)} (当前: {importer.animationType})");
                }
                else
                {
                    sb.AppendLine($"  • {Path.GetFileName(path)} (不是模型文件)");
                }
            }

            if (SelectedAnimationFiles.Count > 10)
            {
                sb.AppendLine($"  ... 还有 {SelectedAnimationFiles.Count - 10} 个文件");
            }

            sb.AppendLine("");
            sb.AppendLine($"有效模型文件: {validCount} 个");

            return sb.ToString();
        }

        private string GetSourceSkeletonInfo()
        {
            if (SourceSkeletonAsset == null)
                return "未选择源骨骼文件";

            string path = AssetDatabase.GetAssetPath(SourceSkeletonAsset);
            if (string.IsNullOrEmpty(path))
                return "无法获取文件路径";

            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return "不是模型文件";

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine($"文件: {Path.GetFileName(path)}");
            sb.AppendLine($"Rig 类型: {importer.animationType}");
            sb.AppendLine($"Avatar: {(importer.sourceAvatar != null ? importer.sourceAvatar.name : "无")}");
            sb.AppendLine($"优化游戏对象: {importer.optimizeGameObjects}");
            sb.AppendLine($"导入动画: {importer.importAnimation}");

            return sb.ToString();
        }

        private IEnumerable<ModelImporterAnimationCompression> GetAnimationCompressionOptions()
        {
            return new[]
            {
                ModelImporterAnimationCompression.Off,
                ModelImporterAnimationCompression.KeyframeReduction,
                ModelImporterAnimationCompression.KeyframeReductionAndCompression,
                ModelImporterAnimationCompression.Optimal
            };
        }

        #endregion
    }
}
#endif

