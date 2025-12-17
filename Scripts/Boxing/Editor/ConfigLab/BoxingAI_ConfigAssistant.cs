#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Boxing.Data;
using Boxing.Combat;
using Boxing.Physics;
using Boxing.Character;
using Boxing.Animation;
using FIMSpace.FProceduralAnimation;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Boxing.Editor.ConfigLab
{
    /// <summary>
    /// BoxingAI 配置辅助器
    /// 
    /// 职责：提供完整的配置管理、预览、验证和对比功能
    /// 
    /// 功能列表：
    /// 1. 配置管理（创建、选择、编辑）
    /// 2. 动作预览（Scene视图预览、速度控制、进度条）
    /// 3. 实时数值预览（伤害、硬直时间等计算结果）
    /// 4. 计算公式显示（Tooltip、InfoBox、公式面板）
    /// 5. 配置对比（并排对比两个配置）
    /// 6. 批量编辑（同时编辑多个配置）
    /// 7. 配置验证（检查动画名称、数值范围等）
    /// 8. 预设管理（保存和加载配置预设）
    /// </summary>
    public class BoxingAI_ConfigAssistant : OdinEditorWindow
    {
        #region Menu Item

        [MenuItem("BoxingAI/配置辅助器")]
        private static void OpenWindow() => GetWindow<BoxingAI_ConfigAssistant>("BoxingAI 配置辅助器").Show();

        #endregion

        #region 配置管理

        [TabGroup("配置管理", "动作配置")]
        [Title("动作配置管理", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("配置管理/动作配置/选择或创建", false)]
        [LabelText("选择动作配置"), LabelWidth(140)]
        [ValueDropdown("GetActionConfigs"), OnValueChanged("OnActionConfigSelected")]
        [InfoBox("选择现有的动作配置，或创建新的配置", InfoMessageType.Info)]
        [GUIColor(0.95f, 1.0f, 0.95f, 0.6f)]
        public ActionConfigSO SelectedActionConfig;

        [BoxGroup("配置管理/动作配置/选择或创建")]
        [PropertySpace(8)]
        [Button("创建新动作配置", ButtonSizes.Medium)]
        [GUIColor(0.4f, 0.8f, 0.4f)]
        private void CreateNewActionConfig()
        {
            ShowActionConfigTemplateMenu();
        }

        [PropertySpace(20)]
        [BoxGroup("配置管理/动作配置/配置操作", false)]
        [Title("配置操作", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowIf("@SelectedActionConfig != null")]
        [HorizontalGroup("配置管理/动作配置/配置操作/操作按钮")]
        [Button("复制配置", ButtonSizes.Medium)]
        [GUIColor(0.4f, 0.6f, 0.8f)]
        private void DuplicateActionConfig()
        {
            if (SelectedActionConfig == null) return;
            DuplicateConfig(SelectedActionConfig, "动作配置");
        }

        [HorizontalGroup("配置管理/动作配置/配置操作/操作按钮")]
        [Button("删除配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.3f, 0.3f)]
        private void DeleteActionConfig()
        {
            if (SelectedActionConfig == null) return;
            DeleteConfig(SelectedActionConfig, "动作配置");
        }

        [HorizontalGroup("配置管理/动作配置/配置操作/操作按钮")]
        [Button("重命名配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.6f, 0.3f)]
        private void RenameActionConfig()
        {
            if (SelectedActionConfig == null) return;
            RenameConfig(SelectedActionConfig);
        }

        [HorizontalGroup("配置管理/动作配置/配置操作/操作按钮")]
        [Button("定位到资产", ButtonSizes.Medium)]
        [GUIColor(0.5f, 0.7f, 0.9f)]
        private void PingActionConfig()
        {
            if (SelectedActionConfig == null) return;
            EditorGUIUtility.PingObject(SelectedActionConfig);
            Selection.activeObject = SelectedActionConfig;
        }

        [PropertySpace(15)]
        [BoxGroup("配置管理/动作配置/编辑配置", false)]
        [Title("动作配置编辑器", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true)]
        [ShowIf("@SelectedActionConfig != null")]
        [InfoBox("实时编辑动作配置的所有字段 - 修改会立即保存到资产文件", InfoMessageType.Info)]
        [OnValueChanged("OnActionConfigChanged")]
        [GUIColor(0.97f, 1.0f, 0.97f, 0.5f)]
        private ActionConfigSO ActionConfigEditor => SelectedActionConfig;

        [TabGroup("配置管理", "角色配置")]
        [Title("角色配置管理", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("配置管理/角色配置/选择或创建", false)]
        [LabelText("选择角色配置"), LabelWidth(140)]
        [ValueDropdown("GetCharacterStatsConfigs"), OnValueChanged("OnCharacterStatsConfigSelected")]
        [InfoBox("选择现有的角色属性配置，或创建新的配置", InfoMessageType.Info)]
        [GUIColor(0.95f, 0.95f, 1.0f, 0.6f)]
        public CharacterStatsConfigSO SelectedCharacterStatsConfig;

        [BoxGroup("配置管理/角色配置/选择或创建")]
        [PropertySpace(8)]
        [Button("创建新角色配置", ButtonSizes.Medium)]
        [GUIColor(0.4f, 0.4f, 0.8f)]
        private void CreateNewCharacterStatsConfig()
        {
            ShowCharacterStatsConfigTemplateMenu();
        }

        [PropertySpace(20)]
        [BoxGroup("配置管理/角色配置/配置操作", false)]
        [Title("配置操作", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowIf("@SelectedCharacterStatsConfig != null")]
        [HorizontalGroup("配置管理/角色配置/配置操作/操作按钮")]
        [Button("复制配置", ButtonSizes.Medium)]
        [GUIColor(0.4f, 0.6f, 0.8f)]
        private void DuplicateCharacterStatsConfig()
        {
            if (SelectedCharacterStatsConfig == null) return;
            DuplicateConfig(SelectedCharacterStatsConfig, "角色配置");
        }

        [HorizontalGroup("配置管理/角色配置/配置操作/操作按钮")]
        [Button("删除配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.3f, 0.3f)]
        private void DeleteCharacterStatsConfig()
        {
            if (SelectedCharacterStatsConfig == null) return;
            DeleteConfig(SelectedCharacterStatsConfig, "角色配置");
        }

        [HorizontalGroup("配置管理/角色配置/配置操作/操作按钮")]
        [Button("重命名配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.6f, 0.3f)]
        private void RenameCharacterStatsConfig()
        {
            if (SelectedCharacterStatsConfig == null) return;
            RenameConfig(SelectedCharacterStatsConfig);
        }

        [HorizontalGroup("配置管理/角色配置/配置操作/操作按钮")]
        [Button("定位到资产", ButtonSizes.Medium)]
        [GUIColor(0.5f, 0.7f, 0.9f)]
        private void PingCharacterStatsConfig()
        {
            if (SelectedCharacterStatsConfig == null) return;
            EditorGUIUtility.PingObject(SelectedCharacterStatsConfig);
            Selection.activeObject = SelectedCharacterStatsConfig;
        }

        [PropertySpace(15)]
        [BoxGroup("配置管理/角色配置/编辑配置", false)]
        [Title("角色配置编辑器", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true)]
        [ShowIf("@SelectedCharacterStatsConfig != null")]
        [InfoBox("实时编辑角色配置的所有字段 - 修改会立即保存到资产文件", InfoMessageType.Info)]
        [OnValueChanged("OnCharacterStatsConfigChanged")]
        [GUIColor(0.97f, 0.97f, 1.0f, 0.5f)]
        private CharacterStatsConfigSO CharacterStatsConfigEditor => SelectedCharacterStatsConfig;

        [TabGroup("配置管理", "碰撞配置")]
        [Title("碰撞配置管理", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("配置管理/碰撞配置/选择或创建", false)]
        [LabelText("选择碰撞配置"), LabelWidth(140)]
        [ValueDropdown("GetCollisionEvaluatorConfigs"), OnValueChanged("OnCollisionEvaluatorConfigSelected")]
        [InfoBox("选择现有的碰撞评估配置，或创建新的配置", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.95f, 0.92f, 0.6f)]
        public DynamicCollisionEvaluatorConfigSO SelectedCollisionEvaluatorConfig;

        [BoxGroup("配置管理/碰撞配置/选择或创建")]
        [PropertySpace(8)]
        [Button("创建新碰撞配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.6f, 0.4f)]
        private void CreateNewCollisionEvaluatorConfig()
        {
            CreateCollisionEvaluatorConfig();
        }

        [PropertySpace(20)]
        [BoxGroup("配置管理/碰撞配置/配置操作", false)]
        [Title("配置操作", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowIf("@SelectedCollisionEvaluatorConfig != null")]
        [HorizontalGroup("配置管理/碰撞配置/配置操作/操作按钮")]
        [Button("复制配置", ButtonSizes.Medium)]
        [GUIColor(0.4f, 0.6f, 0.8f)]
        private void DuplicateCollisionEvaluatorConfig()
        {
            if (SelectedCollisionEvaluatorConfig == null) return;
            DuplicateConfig(SelectedCollisionEvaluatorConfig, "碰撞配置");
        }

        [HorizontalGroup("配置管理/碰撞配置/配置操作/操作按钮")]
        [Button("删除配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.3f, 0.3f)]
        private void DeleteCollisionEvaluatorConfig()
        {
            if (SelectedCollisionEvaluatorConfig == null) return;
            DeleteConfig(SelectedCollisionEvaluatorConfig, "碰撞配置");
        }

        [HorizontalGroup("配置管理/碰撞配置/配置操作/操作按钮")]
        [Button("重命名配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.6f, 0.3f)]
        private void RenameCollisionEvaluatorConfig()
        {
            if (SelectedCollisionEvaluatorConfig == null) return;
            RenameConfig(SelectedCollisionEvaluatorConfig);
        }

        [HorizontalGroup("配置管理/碰撞配置/配置操作/操作按钮")]
        [Button("定位到资产", ButtonSizes.Medium)]
        [GUIColor(0.5f, 0.7f, 0.9f)]
        private void PingCollisionEvaluatorConfig()
        {
            if (SelectedCollisionEvaluatorConfig == null) return;
            EditorGUIUtility.PingObject(SelectedCollisionEvaluatorConfig);
            Selection.activeObject = SelectedCollisionEvaluatorConfig;
        }

        [PropertySpace(15)]
        [BoxGroup("配置管理/碰撞配置/编辑配置", false)]
        [Title("碰撞配置编辑器", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true)]
        [ShowIf("@SelectedCollisionEvaluatorConfig != null")]
        [InfoBox("实时编辑碰撞配置的所有字段 - 修改会立即保存到资产文件", InfoMessageType.Info)]
        [OnValueChanged("OnCollisionEvaluatorConfigChanged")]
        [GUIColor(1.0f, 0.98f, 0.95f, 0.5f)]
        private DynamicCollisionEvaluatorConfigSO CollisionEvaluatorConfigEditor => SelectedCollisionEvaluatorConfig;

        [TabGroup("配置管理", "伤害计算配置")]
        [Title("伤害计算配置管理", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("配置管理/伤害计算配置/选择或创建", false)]
        [LabelText("选择伤害计算配置"), LabelWidth(140)]
        [ValueDropdown("GetDamageCalculationConfigs"), OnValueChanged("OnDamageCalculationConfigSelected")]
        [InfoBox("全局伤害计算配置（所有角色共享）", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.92f, 0.92f, 0.6f)]
        public DamageCalculationConfigSO SelectedDamageCalculationConfig;

        [BoxGroup("配置管理/伤害计算配置/选择或创建")]
        [PropertySpace(8)]
        [Button("创建新伤害计算配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.4f, 0.4f)]
        private void CreateNewDamageCalculationConfig()
        {
            CreateDamageCalculationConfig();
        }

        [PropertySpace(20)]
        [BoxGroup("配置管理/伤害计算配置/配置操作", false)]
        [Title("配置操作", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowIf("@SelectedDamageCalculationConfig != null")]
        [HorizontalGroup("配置管理/伤害计算配置/配置操作/操作按钮")]
        [Button("复制配置", ButtonSizes.Medium)]
        [GUIColor(0.4f, 0.6f, 0.8f)]
        private void DuplicateDamageCalculationConfig()
        {
            if (SelectedDamageCalculationConfig == null) return;
            DuplicateConfig(SelectedDamageCalculationConfig, "伤害计算配置");
        }

        [HorizontalGroup("配置管理/伤害计算配置/配置操作/操作按钮")]
        [Button("删除配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.3f, 0.3f)]
        private void DeleteDamageCalculationConfig()
        {
            if (SelectedDamageCalculationConfig == null) return;
            DeleteConfig(SelectedDamageCalculationConfig, "伤害计算配置");
        }

        [HorizontalGroup("配置管理/伤害计算配置/配置操作/操作按钮")]
        [Button("重命名配置", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.6f, 0.3f)]
        private void RenameDamageCalculationConfig()
        {
            if (SelectedDamageCalculationConfig == null) return;
            RenameConfig(SelectedDamageCalculationConfig);
        }

        [HorizontalGroup("配置管理/伤害计算配置/配置操作/操作按钮")]
        [Button("定位到资产", ButtonSizes.Medium)]
        [GUIColor(0.5f, 0.7f, 0.9f)]
        private void PingDamageCalculationConfig()
        {
            if (SelectedDamageCalculationConfig == null) return;
            EditorGUIUtility.PingObject(SelectedDamageCalculationConfig);
            Selection.activeObject = SelectedDamageCalculationConfig;
        }

        [PropertySpace(15)]
        [BoxGroup("配置管理/伤害计算配置/编辑配置", false)]
        [Title("伤害计算配置编辑器", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true)]
        [ShowIf("@SelectedDamageCalculationConfig != null")]
        [InfoBox("实时编辑伤害计算配置的所有字段 - 修改会立即保存到资产文件", InfoMessageType.Info)]
        [OnValueChanged("OnDamageCalculationConfigChanged")]
        [GUIColor(1.0f, 0.96f, 0.96f, 0.5f)]
        private DamageCalculationConfigSO DamageCalculationConfigEditor => SelectedDamageCalculationConfig;

        #endregion

        #region 预览功能

        [TabGroup("预览", "动作预览")]
        [Title("动作预览系统", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("预览/动作预览/角色选择", false)]
        [LabelText("角色预制体"), LabelWidth(140)]
        [AssetSelector(Paths = "Assets/Prefabs"), OnValueChanged("OnCharacterPrefabSelected")]
        [InfoBox("从Project窗口选择角色预制体，将在当前场景中实例化进行预览", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.98f, 0.9f, 0.85f)]
        public GameObject CharacterPrefab;

        [BoxGroup("预览/动作预览/动画编辑", false)]
        [Title("Animator Controller 编辑", TitleAlignment = TitleAlignments.Left, Bold = false)]
        [LabelText("Animator Controller"), LabelWidth(120)]
        [AssetSelector(Paths = "Assets"), OnValueChanged("OnAnimatorControllerSelected")]
        [InfoBox("选择要编辑的 Animator Controller，将在下方显示完整编辑器", InfoMessageType.Info)]
        public RuntimeAnimatorController PreviewAnimatorController;

        [BoxGroup("预览/动作预览/动画编辑")]
        [Title("Animator Controller 编辑器", TitleAlignment = TitleAlignments.Left, Bold = false)]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true)]
        [ShowIf("@PreviewAnimatorController != null")]
        [InfoBox("Animator Controller 完整编辑器 - 可以编辑所有动画状态、过渡、参数等。\n注意：Animator Controller 的编辑需要在 Unity 的 Animator 窗口中完成，这里显示的是资产引用。", InfoMessageType.Info)]
        [OnValueChanged("OnAnimatorControllerChanged")]
        private RuntimeAnimatorController AnimatorControllerEditor => PreviewAnimatorController;

        [BoxGroup("预览/动作预览/动画编辑")]
        [Button("在 Animator 窗口中打开", ButtonSizes.Medium)]
        [ShowIf("@PreviewAnimatorController != null")]
        [InfoBox("点击此按钮在 Unity 的 Animator 窗口中打开选中的 Animator Controller 进行编辑", InfoMessageType.Info)]
        private void OpenAnimatorWindow()
        {
            if (PreviewAnimatorController != null)
            {
                // 选中资产
                Selection.activeObject = PreviewAnimatorController;
                EditorGUIUtility.PingObject(PreviewAnimatorController);
                
                // 打开 Animator 窗口
                var animatorWindowType = typeof(UnityEditor.Animations.AnimatorController).Assembly.GetType("UnityEditor.AnimatorControllerWindow");
                if (animatorWindowType != null)
                {
                    EditorWindow.GetWindow(animatorWindowType);
                }
                else
                {
                    // 备用方法：使用菜单项
                    EditorApplication.ExecuteMenuItem("Window/Animation/Animator");
                }
            }
        }

        [PropertySpace(15)]
        [BoxGroup("预览/动作预览/动作选择", false)]
        [Title("动作配置选择", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [LabelText("配置文件夹"), LabelWidth(140)]
        [FolderPath(RequireExistingPath = true), OnValueChanged("OnActionConfigFolderChanged")]
        [InfoBox("选择要读取动作配置的文件夹路径（留空则读取所有文件夹）", InfoMessageType.Info)]
        [GUIColor(1.0f, 1.0f, 0.95f, 0.8f)]
        public string ActionConfigFolderPath = "Assets/Resources/Configs/1_ActionConfigs/NewPlayer";

        [BoxGroup("预览/动作预览/动作选择")]
        [PropertySpace(8)]
        [Button("选择 NewPlayer 文件夹", ButtonSizes.Medium)]
        [GUIColor(0.5f, 0.8f, 0.5f)]
        private void SelectNewPlayerFolder()
        {
            ActionConfigFolderPath = "Assets/Resources/Configs/1_ActionConfigs/NewPlayer";
        }

        [BoxGroup("预览/动作预览/动作选择")]
        [PropertySpace(8)]
        [Button("清除文件夹筛选", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.8f, 0.8f)]
        private void ClearFolderFilter()
        {
            ActionConfigFolderPath = "";
        }

        [BoxGroup("预览/动作预览/动作选择")]
        [PropertySpace(15)]
        [LabelText("预览动作配置"), LabelWidth(140)]
        [ValueDropdown("GetActionConfigs"), OnValueChanged("OnPreviewActionSelected")]
        [InfoBox("从选定的文件夹中选择要预览的动作配置", InfoMessageType.Info)]
        [GUIColor(0.98f, 1.0f, 0.98f, 1.0f)]
        public ActionConfigSO PreviewActionConfig;

        [PropertySpace(20)]
        [BoxGroup("预览/动作预览/速度控制", false)]
        [Title("速度控制", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [LabelText("Animator速度"), LabelWidth(140)]
        [Range(0.1f, 3.0f), OnValueChanged("OnPreviewSpeedChanged")]
        [InfoBox("控制Animator播放速度（1.0 = 正常速度）", InfoMessageType.Info)]
        [GUIColor(1.0f, 1.0f, 0.95f, 0.9f)]
        public float AnimatorSpeed = 1.0f;

        [BoxGroup("预览/动作预览/速度控制")]
        [LabelText("物理模拟速度"), LabelWidth(140)]
        [Range(0.1f, 3.0f), OnValueChanged("OnPhysicsSpeedChanged")]
        [InfoBox("控制物理模拟速度（1.0 = 正常速度）", InfoMessageType.Info)]
        [GUIColor(1.0f, 1.0f, 0.95f, 0.9f)]
        public float PhysicsSpeed = 1.0f;

        [PropertySpace(20)]
        [BoxGroup("预览/动作预览/进度控制", false)]
        [Title("动作进度", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [LabelText("动作进度"), LabelWidth(140)]
        [ProgressBar(0, 1, ColorGetter = "GetProgressBarColor"), OnValueChanged("OnProgressChanged")]
        [InfoBox("手动拖拽时间轴进度（0.0 = 开始，1.0 = 结束）", InfoMessageType.Info)]
        [GUIColor(1.0f, 1.0f, 0.95f, 0.9f)]
        public float ActionProgress = 0f;

        [PropertySpace(20)]
        [BoxGroup("预览/动作预览/控制按钮", false)]
        [Title("预览控制", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [Button("播放预览", ButtonSizes.Large)]
        [GUIColor(0.3f, 0.8f, 0.3f)]
        private void PlayPreview()
        {
            if (CharacterPrefab == null)
            {
                EditorUtility.DisplayDialog("错误", "请先选择角色预制体！", "确定");
                return;
            }

            if (PreviewActionConfig == null)
            {
                EditorUtility.DisplayDialog("错误", "请先选择动作配置！", "确定");
                return;
            }

            StartPreview();
        }

        [BoxGroup("预览/动作预览/控制按钮")]
        [Button("停止预览", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.3f, 0.3f)]
        private void StopPreview()
        {
            StopPreviewInternal();
        }

        [BoxGroup("预览/动作预览/控制按钮")]
        [Button("重置预览", ButtonSizes.Medium)]
        [GUIColor(0.8f, 0.6f, 0.3f)]
        private void ResetPreview()
        {
            ResetPreviewInternal();
        }

        #endregion

        #region 实时数值预览

        [TabGroup("数值预览", "计算结果")]
        [Title("实时数值预览", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [FoldoutGroup("数值预览/计算结果/伤害计算", Expanded = true)]
        [Title("最终伤害预览", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(8)]
        [InfoBox("基于当前配置计算的最终伤害值", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.85f, 0.85f, 0.6f)]
        private string FinalDamagePreview => CalculateFinalDamagePreview();

        [PropertySpace(20)]
        [FoldoutGroup("数值预览/计算结果/硬直时间", Expanded = true)]
        [Title("硬直时间预览", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(8)]
        [InfoBox("基于当前配置计算的硬直持续时间", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.95f, 0.85f, 0.6f)]
        private string StunDurationPreview => CalculateStunDurationPreview();

        [PropertySpace(20)]
        [FoldoutGroup("数值预览/计算结果/体力消耗", Expanded = true)]
        [Title("体力消耗预览", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(8)]
        [InfoBox("执行动作后的剩余体力", InfoMessageType.Info)]
        [GUIColor(0.85f, 1.0f, 0.85f, 0.6f)]
        private string StaminaAfterActionPreview => CalculateStaminaAfterActionPreview();

        [PropertySpace(20)]
        [FoldoutGroup("数值预览/计算结果/暴击概率", Expanded = true)]
        [Title("暴击概率预览", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(8)]
        [InfoBox("基于当前配置的暴击触发概率", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.85f, 1.0f, 0.6f)]
        private string CriticalChancePreview => CalculateCriticalChancePreview();

        #endregion

        #region 计算公式显示

        [TabGroup("公式说明", "伤害计算公式")]
        [Title("伤害计算公式说明", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [FoldoutGroup("公式说明/伤害计算公式/物理层伤害", Expanded = true)]
        [Title("物理层伤害计算公式", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(12)]
        [InfoBox("物理层伤害计算公式", InfoMessageType.Info)]
        [GUIColor(0.95f, 0.97f, 1.0f, 0.6f)]
        private string PhysicalDamageFormula => "公式：BaseDamage = Impulse × ImpulseToDamageFactor\n\n" +
            "参数说明：\n" +
            "• Impulse: 碰撞冲量大小（Collision.impulse.magnitude）\n" +
            "• ImpulseToDamageFactor: 冲量到伤害的转换系数\n" +
            "  来源：DynamicCollisionEvaluatorConfigSO.ImpulseToDamageFactor\n" +
            "  默认值：0.3\n\n" +
            "示例：\n" +
            "如果 Impulse = 10.0，ImpulseToDamageFactor = 0.3\n" +
            "则 BaseDamage = 10.0 × 0.3 = 3.0";

        [PropertySpace(20)]
        [FoldoutGroup("公式说明/伤害计算公式/攻击力修正", Expanded = true)]
        [Title("攻击力修正计算公式", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(12)]
        [InfoBox("攻击力修正计算公式", InfoMessageType.Info)]
        [GUIColor(0.95f, 0.97f, 1.0f, 0.6f)]
        private string AttackModifierFormula => "公式：AttackMultiplier = 1.0 + (BaseAttack / AttackModifierDivisor)\n\n" +
            "参数说明：\n" +
            "• BaseAttack: 攻击者的基础攻击力\n" +
            "  来源：CharacterStatsConfigSO.BaseAttack\n" +
            "• AttackModifierDivisor: 攻击力修正系数\n" +
            "  来源：DamageCalculationConfigSO.AttackModifierDivisor\n" +
            "  默认值：100.0\n\n" +
            "示例：\n" +
            "如果 BaseAttack = 50，AttackModifierDivisor = 100\n" +
            "则 AttackMultiplier = 1.0 + (50 / 100) = 1.5 (50% 攻击力加成)";

        [PropertySpace(20)]
        [FoldoutGroup("公式说明/伤害计算公式/防御力修正", Expanded = true)]
        [Title("防御力修正计算公式", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(12)]
        [InfoBox("防御力修正计算公式", InfoMessageType.Info)]
        [GUIColor(0.95f, 0.97f, 1.0f, 0.6f)]
        private string DefenseModifierFormula => "公式：DefenseReduction = BaseDefense / (BaseDefense + DefenseModifierDivisor)\n\n" +
            "参数说明：\n" +
            "• BaseDefense: 防御者的基础防御力\n" +
            "  来源：CharacterStatsConfigSO.BaseDefense\n" +
            "• DefenseModifierDivisor: 防御力修正系数\n" +
            "  来源：DamageCalculationConfigSO.DefenseModifierDivisor\n" +
            "  默认值：100.0\n\n" +
            "示例：\n" +
            "如果 BaseDefense = 30，DefenseModifierDivisor = 100\n" +
            "则 DefenseReduction = 30 / (30 + 100) = 0.2308 (23.08% 减伤)";

        [PropertySpace(20)]
        [FoldoutGroup("公式说明/伤害计算公式/最终伤害", Expanded = true)]
        [Title("最终伤害计算公式", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(15)]
        [InfoBox("最终伤害计算公式", InfoMessageType.Info)]
        [GUIColor(0.95f, 0.97f, 1.0f, 0.6f)]
        private string FinalDamageFormula => "公式：FinalDamage = BaseDamage × AttackMultiplier × (1.0 - DefenseReduction)\n\n" +
            "然后应用以下修正：\n" +
            "1. 最小伤害保证：FinalDamage = Max(MinDamage, FinalDamage)\n" +
            "   MinDamage 来自：DamageCalculationConfigSO.MinDamage（默认 1.0）\n\n" +
            "2. 暴击倍率（如果触发）：FinalDamage = FinalDamage × CriticalMultiplier\n" +
            "   触发条件：Random.value < CriticalChance\n" +
            "   CriticalMultiplier 来自：CharacterStatsConfigSO.CriticalMultiplier（默认 2.0）\n\n" +
            "3. 要害命中倍率（如果标记）：FinalDamage = FinalDamage × CriticalHitMultiplier\n" +
            "   CriticalHitMultiplier 来自：DamageCalculationConfigSO.CriticalHitMultiplier（默认 1.5）";

        [TabGroup("公式说明", "硬直计算公式")]
        [Title("硬直计算公式说明", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [FoldoutGroup("公式说明/硬直计算公式/硬直触发判定", Expanded = true)]
        [Title("硬直触发判定公式", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(12)]
        [InfoBox("硬直触发判定公式", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.95f, 0.9f, 0.6f)]
        private string StunTriggerFormula => "公式：ShouldTriggerStun = (FinalDamage >= StunThreshold) && (StunResistance < 1.0)\n\n" +
            "参数说明：\n" +
            "• FinalDamage: 最终伤害值（经过所有修正后的伤害）\n" +
            "• StunThreshold: 硬直触发阈值\n" +
            "  来源：DamageCalculationConfigSO.StunThreshold\n" +
            "  默认值：20.0\n" +
            "• StunResistance: 硬直抗性\n" +
            "  来源：CharacterStatsConfigSO.StunResistance\n" +
            "  范围：0.0-1.0（1.0 = 完全免疫硬直）\n\n" +
            "说明：只有当最终伤害达到阈值且目标没有完全免疫硬直时，才会触发硬直状态";

        [PropertySpace(20)]
        [FoldoutGroup("公式说明/硬直计算公式/硬直持续时间", Expanded = true)]
        [Title("硬直持续时间计算公式", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(15)]
        [InfoBox("硬直持续时间计算公式", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.95f, 0.9f, 0.6f)]
        private string StunDurationFormula => "公式：\n" +
            "1. BaseDuration = BaseStunDuration × (Damage / StunThreshold)\n" +
            "2. FinalDuration = BaseDuration × (1.0 - StunResistance)\n" +
            "3. FinalDuration = Max(0.1, FinalDuration)\n\n" +
            "参数说明：\n" +
            "• BaseStunDuration: 基础硬直持续时间\n" +
            "  来源：DamageCalculationConfigSO.BaseStunDuration\n" +
            "  默认值：1.0秒\n" +
            "• Damage: 最终伤害值\n" +
            "• StunThreshold: 硬直触发阈值（默认 20.0）\n" +
            "• StunResistance: 硬直抗性（范围 0.0-1.0）\n\n" +
            "示例：\n" +
            "假设 BaseStunDuration = 1.0，Damage = 25.0，StunThreshold = 20.0，StunResistance = 0.2\n" +
            "计算：BaseDuration = 1.0 × (25.0 / 20.0) = 1.25\n" +
            "     FinalDuration = 1.25 × (1.0 - 0.2) = 1.0秒";

        #endregion

        #region 配置对比

        [TabGroup("配置对比", "动作配置对比")]
        [Title("动作配置对比", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("配置对比/动作配置对比/配置A", false)]
        [LabelText("配置 A"), LabelWidth(140)]
        [ValueDropdown("GetActionConfigs")]
        [GUIColor(0.97f, 0.98f, 1.0f, 0.6f)]
        public ActionConfigSO CompareActionConfigA;

        [PropertySpace(10)]
        [BoxGroup("配置对比/动作配置对比/配置B", false)]
        [LabelText("配置 B"), LabelWidth(140)]
        [ValueDropdown("GetActionConfigs")]
        [GUIColor(0.98f, 0.97f, 1.0f, 0.6f)]
        public ActionConfigSO CompareActionConfigB;

        [PropertySpace(20)]
        [FoldoutGroup("配置对比/动作配置对比/对比结果", Expanded = true)]
        [Title("对比结果", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(20)]
        [InfoBox("两个动作配置的差异对比", InfoMessageType.Info)]
        [GUIColor(0.95f, 0.97f, 1.0f, 0.6f)]
        private string ActionConfigComparison => CompareActionConfigs();

        [TabGroup("配置对比", "角色配置对比")]
        [Title("角色配置对比", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [BoxGroup("配置对比/角色配置对比/配置A", false)]
        [LabelText("配置 A"), LabelWidth(140)]
        [ValueDropdown("GetCharacterStatsConfigs")]
        [GUIColor(0.97f, 0.98f, 1.0f, 0.6f)]
        public CharacterStatsConfigSO CompareCharacterStatsConfigA;

        [PropertySpace(10)]
        [BoxGroup("配置对比/角色配置对比/配置B", false)]
        [LabelText("配置 B"), LabelWidth(140)]
        [ValueDropdown("GetCharacterStatsConfigs")]
        [GUIColor(0.98f, 0.97f, 1.0f, 0.6f)]
        public CharacterStatsConfigSO CompareCharacterStatsConfigB;

        [PropertySpace(20)]
        [FoldoutGroup("配置对比/角色配置对比/对比结果", Expanded = true)]
        [Title("对比结果", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(20)]
        [InfoBox("两个角色配置的差异对比", InfoMessageType.Info)]
        [GUIColor(0.95f, 0.97f, 1.0f, 0.6f)]
        private string CharacterStatsConfigComparison => CompareCharacterStatsConfigs();

        #endregion

        #region 批量编辑

        [TabGroup("批量编辑", "动作配置批量编辑")]
        [Title("批量编辑系统", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [BoxGroup("批量编辑/动作配置批量编辑/选择配置", false)]
        [LabelText("选择配置（可多选）"), LabelWidth(150)]
        [ValueDropdown("GetActionConfigs", IsUniqueList = true, DrawDropdownForListElements = false)]
        [InfoBox("选择要批量编辑的动作配置（可多选）", InfoMessageType.Info)]
        public List<ActionConfigSO> SelectedActionConfigsForBatch = new List<ActionConfigSO>();

        [BoxGroup("批量编辑/动作配置批量编辑/批量操作")]
        [InfoBox("在下方输入框中输入数值，然后点击批量设置按钮")]
        [Range(0f, 1000f)]
        public float BatchStaminaCost = 15f;

        [BoxGroup("批量编辑/动作配置批量编辑/批量操作")]
        [Button("批量设置体力消耗", ButtonSizes.Medium)]
        private void BatchSetStaminaCost()
        {
            if (SelectedActionConfigsForBatch.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "请先选择要编辑的配置！", "确定");
                return;
            }

            foreach (var config in SelectedActionConfigsForBatch)
            {
                if (config != null)
                {
                    config.StaminaCost = BatchStaminaCost;
                    EditorUtility.SetDirty(config);
                }
            }

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("完成", $"已批量设置 {SelectedActionConfigsForBatch.Count} 个配置的体力消耗为 {BatchStaminaCost}", "确定");
        }

        [BoxGroup("批量编辑/动作配置批量编辑/批量操作")]
        [Range(0f, 10f)]
        public float BatchCooldownDuration = 1.5f;

        [BoxGroup("批量编辑/动作配置批量编辑/批量操作")]
        [Button("批量设置冷却时间", ButtonSizes.Medium)]
        private void BatchSetCooldownDuration()
        {
            if (SelectedActionConfigsForBatch.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "请先选择要编辑的配置！", "确定");
                return;
            }

            foreach (var config in SelectedActionConfigsForBatch)
            {
                if (config != null)
                {
                    config.CooldownDuration = BatchCooldownDuration;
                    EditorUtility.SetDirty(config);
                }
            }

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("完成", $"已批量设置 {SelectedActionConfigsForBatch.Count} 个配置的冷却时间为 {BatchCooldownDuration}秒", "确定");
        }

        #endregion

        #region 配置验证

        [TabGroup("配置验证", "验证结果")]
        [Title("配置验证系统", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [PropertySpace(15)]
        [FoldoutGroup("配置验证/验证结果/动作配置验证", Expanded = true)]
        [Title("动作配置验证", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(15)]
        [InfoBox("验证当前选中的动作配置", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.98f, 0.92f, 0.6f)]
        private string ActionConfigValidation => ValidateActionConfig();

        [PropertySpace(20)]
        [FoldoutGroup("配置验证/验证结果/角色配置验证", Expanded = true)]
        [Title("角色配置验证", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [ShowInInspector, ReadOnly, MultiLineProperty(15)]
        [InfoBox("验证当前选中的角色配置", InfoMessageType.Info)]
        [GUIColor(1.0f, 0.98f, 0.92f, 0.6f)]
        private string CharacterStatsConfigValidation => ValidateCharacterStatsConfig();

        [BoxGroup("配置验证/验证结果/验证按钮")]
        [Button("验证所有配置", ButtonSizes.Large)]
        private void ValidateAllConfigs()
        {
            ValidateAllConfigsInternal();
        }

        #endregion

        #region 预设管理

        [TabGroup("预设管理", "预设操作")]
        [Title("预设管理系统", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [BoxGroup("预设管理/预设操作/保存预设", false)]
        [Title("保存预设", TitleAlignment = TitleAlignments.Left, Bold = false)]
        [LabelText("预设名称"), LabelWidth(120)]
        [InfoBox("在下方输入预设名称，然后点击保存按钮", InfoMessageType.Info)]
        public string PresetNameToSave = "MyPreset";

        [BoxGroup("预设管理/预设操作/保存预设")]
        [Button("保存当前配置为预设", ButtonSizes.Medium)]
        private void SaveCurrentConfigAsPreset()
        {
            SaveConfigPreset();
        }

        [BoxGroup("预设管理/预设操作/加载预设", false)]
        [Title("加载预设", TitleAlignment = TitleAlignments.Left, Bold = false)]
        [LabelText("选择预设"), LabelWidth(120)]
        [ValueDropdown("GetPresetNames")]
        public string SelectedPresetName;

        [BoxGroup("预设管理/预设操作/加载预设")]
        [Button("加载预设", ButtonSizes.Medium)]
        private void LoadPreset()
        {
            LoadConfigPreset(SelectedPresetName);
        }

        #endregion

        #region Private Fields

        private GameObject m_PreviewCharacterInstance;
        private HybridAnimationPhysicsController m_PreviewHybridController;
        private bool m_IsPreviewPlaying = false;
        private float m_PreviewElapsedTime = 0f;
        private bool m_IsManuallyScrubbing = false;

        #endregion

        #region ValueDropdown Methods

        private IEnumerable<ActionConfigSO> GetActionConfigs()
        {
            var allConfigs = AssetDatabase.FindAssets("t:ActionConfigSO")
                .Select(guid => AssetDatabase.LoadAssetAtPath<ActionConfigSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(config => config != null);

            // 如果指定了文件夹路径，则只返回该文件夹下的配置
            if (!string.IsNullOrEmpty(ActionConfigFolderPath))
            {
                // 标准化路径（确保使用统一的分隔符）
                string normalizedFolderPath = ActionConfigFolderPath.Replace('\\', '/').TrimEnd('/');
                
                return allConfigs.Where(config =>
                {
                    string configPath = AssetDatabase.GetAssetPath(config);
                    string normalizedConfigPath = configPath.Replace('\\', '/');
                    
                    // 检查配置是否在指定文件夹或其子文件夹中
                    return normalizedConfigPath.StartsWith(normalizedFolderPath + "/", System.StringComparison.OrdinalIgnoreCase) ||
                           normalizedConfigPath.Equals(normalizedFolderPath, System.StringComparison.OrdinalIgnoreCase);
                });
            }

            // 如果没有指定文件夹，返回所有配置
            return allConfigs;
        }

        private IEnumerable<CharacterStatsConfigSO> GetCharacterStatsConfigs()
        {
            return AssetDatabase.FindAssets("t:CharacterStatsConfigSO")
                .Select(guid => AssetDatabase.LoadAssetAtPath<CharacterStatsConfigSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(config => config != null);
        }

        private IEnumerable<DynamicCollisionEvaluatorConfigSO> GetCollisionEvaluatorConfigs()
        {
            return AssetDatabase.FindAssets("t:DynamicCollisionEvaluatorConfigSO")
                .Select(guid => AssetDatabase.LoadAssetAtPath<DynamicCollisionEvaluatorConfigSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(config => config != null);
        }

        private IEnumerable<DamageCalculationConfigSO> GetDamageCalculationConfigs()
        {
            return AssetDatabase.FindAssets("t:DamageCalculationConfigSO")
                .Select(guid => AssetDatabase.LoadAssetAtPath<DamageCalculationConfigSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(config => config != null);
        }

        private IEnumerable<string> GetPresetNames()
        {
            string presetPath = "Assets/ScriptableObjects/Presets";
            if (!Directory.Exists(presetPath))
            {
                return new List<string>();
            }

            return Directory.GetFiles(presetPath, "*.json")
                .Select(Path.GetFileNameWithoutExtension);
        }

        #endregion

        #region OnValueChanged Methods

        private void OnActionConfigSelected()
        {
            // 当动作配置改变时，更新预览
            if (m_IsPreviewPlaying && PreviewActionConfig != SelectedActionConfig)
            {
                PreviewActionConfig = SelectedActionConfig;
            }
        }

        private void OnActionConfigChanged()
        {
            // 当配置字段被修改时，标记为脏并保存
            if (SelectedActionConfig != null)
            {
                EditorUtility.SetDirty(SelectedActionConfig);
                AssetDatabase.SaveAssets();
            }
        }

        private void OnCharacterStatsConfigSelected()
        {
            // 当角色配置改变时，可以更新预览角色的属性
        }

        private void OnCharacterStatsConfigChanged()
        {
            // 当配置字段被修改时，标记为脏并保存
            if (SelectedCharacterStatsConfig != null)
            {
                EditorUtility.SetDirty(SelectedCharacterStatsConfig);
                AssetDatabase.SaveAssets();
            }
        }

        private void OnCollisionEvaluatorConfigSelected()
        {
            // 当碰撞配置改变时，更新相关计算
        }

        private void OnCollisionEvaluatorConfigChanged()
        {
            // 当配置字段被修改时，标记为脏并保存
            if (SelectedCollisionEvaluatorConfig != null)
            {
                EditorUtility.SetDirty(SelectedCollisionEvaluatorConfig);
                AssetDatabase.SaveAssets();
            }
        }

        private void OnDamageCalculationConfigSelected()
        {
            // 当伤害计算配置改变时，更新相关计算
        }

        private void OnDamageCalculationConfigChanged()
        {
            // 当配置字段被修改时，标记为脏并保存
            if (SelectedDamageCalculationConfig != null)
            {
                EditorUtility.SetDirty(SelectedDamageCalculationConfig);
                AssetDatabase.SaveAssets();
            }
        }

        private void OnCharacterPrefabSelected()
        {
            // 当角色预制体改变时，重新实例化预览角色
            if (m_PreviewCharacterInstance != null)
            {
                DestroyImmediate(m_PreviewCharacterInstance);
                m_PreviewCharacterInstance = null;
                m_PreviewHybridController = null;
            }
            
            // 尝试从预制体中获取 Animator Controller
            if (CharacterPrefab != null)
            {
                var animator = CharacterPrefab.GetComponent<Animator>();
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    PreviewAnimatorController = animator.runtimeAnimatorController;
                }
            }
        }

        private void OnAnimatorControllerSelected()
        {
            // 当 Animator Controller 改变时，更新预览角色的 Animator
            if (m_PreviewCharacterInstance != null)
            {
                var animator = m_PreviewCharacterInstance.GetComponent<Animator>();
                if (animator != null && PreviewAnimatorController != null)
                {
                    animator.runtimeAnimatorController = PreviewAnimatorController;
                }
            }
        }

        private void OnAnimatorControllerChanged()
        {
            // 当 Animator Controller 被修改时，标记为脏并保存
            if (PreviewAnimatorController != null)
            {
                EditorUtility.SetDirty(PreviewAnimatorController);
                AssetDatabase.SaveAssets();
            }
        }

        private void OnPreviewActionSelected()
        {
            // 当预览动作改变时，重置预览
            if (m_IsPreviewPlaying)
            {
                ResetPreviewInternal();
            }
        }

        private void OnActionConfigFolderChanged()
        {
            // 当文件夹路径改变时，清空当前选择的配置（因为可能不在新文件夹中）
            if (PreviewActionConfig != null)
            {
                string configPath = AssetDatabase.GetAssetPath(PreviewActionConfig);
                string normalizedFolderPath = ActionConfigFolderPath.Replace('\\', '/').TrimEnd('/');
                string normalizedConfigPath = configPath.Replace('\\', '/');
                
                // 如果当前配置不在新文件夹中，清空选择
                if (!string.IsNullOrEmpty(ActionConfigFolderPath) &&
                    !normalizedConfigPath.StartsWith(normalizedFolderPath + "/", System.StringComparison.OrdinalIgnoreCase) &&
                    !normalizedConfigPath.Equals(normalizedFolderPath, System.StringComparison.OrdinalIgnoreCase))
                {
                    PreviewActionConfig = null;
                }
            }
        }

        private void OnPreviewSpeedChanged()
        {
            if (m_PreviewHybridController != null && m_PreviewHybridController.TryGetComponent<Animator>(out var animator))
            {
                animator.speed = AnimatorSpeed;
            }
        }

        private void OnPhysicsSpeedChanged()
        {
            Time.timeScale = PhysicsSpeed;
        }

        private void OnProgressChanged()
        {
            // 手动拖拽进度时，跳转到对应时间点并实时预览
            if (m_PreviewCharacterInstance != null && PreviewActionConfig != null)
            {
                m_IsManuallyScrubbing = true;
                
                if (m_PreviewHybridController != null && m_PreviewHybridController.TryGetComponent<Animator>(out var animator))
                {
                    string animationName = PreviewActionConfig.AnimationName;
                    if (!string.IsNullOrEmpty(animationName))
                    {
                        // 计算归一化时间（0.0 - 1.0）
                        float normalizedTime = ActionProgress;
                        
                        // 使用 PlayInFixedTime 跳转到指定时间点（不依赖时间流逝）
                        animator.PlayInFixedTime(animationName, 0, normalizedTime);
                        
                        // 立即更新动画状态（在编辑器模式下需要手动调用）
                        animator.Update(0f);
                        
                        // 同步时间线管理器
                        if (m_PreviewHybridController.TimelineManager != null)
                        {
                            m_PreviewElapsedTime = ActionProgress * PreviewActionConfig.ActionDuration;
                            
                            // 手动更新时间线以同步物理权重
                            // 需要重新计算时间线状态
                            var timelineManager = m_PreviewHybridController.TimelineManager;
                            if (timelineManager.CurrentPhase != PhaseType.None)
                            {
                                // 使用反射或直接调用内部方法来更新时间线
                                // 由于 UpdateTimeline 需要 deltaTime，我们传入一个很小的值
                                float deltaTime = 0.001f;
                                timelineManager.UpdateTimeline(deltaTime);
                                
                                // 同步 Ragdoll 参数（新方案：始终保持 RagdollBlend = 1.0）
                                var ragdoll = m_PreviewHybridController.Ragdoll;
                                if (ragdoll != null)
                                {
                                    // 【已更新】不再使用 PhysicsWeight，始终保持 RagdollBlend = 1.0
                                    ragdoll.RagdollBlend = 1.0f;
                                    
                                    // 使用 NormalizedTime 采样 MusclePowerCurve 设置 MusclesPower
                                    if (SelectedActionConfig != null && SelectedActionConfig.MusclePowerCurve != null)
                                    {
                                        float timelineNormalizedTime = timelineManager.NormalizedTime;
                                        float curveValue = SelectedActionConfig.MusclePowerCurve.Evaluate(timelineNormalizedTime);
                                        float targetPower = curveValue * SelectedActionConfig.MuscleMultiplier;
                                        ragdoll.Handler.MusclesPower = targetPower;
                                        ragdoll.Handler.User_UpdateJointsPlayParameters(false);
                                    }
                                }
                            }
                        }
                    }
                }
                
                // 延迟重置标志，避免与 UpdatePreview 冲突
                EditorApplication.delayCall += () => { m_IsManuallyScrubbing = false; };
            }
        }

        #endregion

        #region Preview Methods

        private void StartPreview()
        {
            // 检查必需组件
            if (CharacterPrefab == null)
            {
                EditorUtility.DisplayDialog("错误", "请先选择角色预制体！", "确定");
                return;
            }

            if (PreviewActionConfig == null)
            {
                EditorUtility.DisplayDialog("错误", "请先选择动作配置！", "确定");
                return;
            }

            // 确保有活动场景
            var activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || string.IsNullOrEmpty(activeScene.name))
            {
                EditorUtility.DisplayDialog("错误", "请先打开一个场景！", "确定");
                return;
            }

            // 创建预览角色实例
            if (m_PreviewCharacterInstance == null)
            {
                GameObject previousSelection = null;
                try
                {
                    // 保存当前选择，避免 RagdollAnimator2 的 OnValidate 误操作预制体资产
                    previousSelection = Selection.activeGameObject;
                    Selection.activeGameObject = null;
                    
                    // 在编辑器模式下实例化预制体到当前场景
                    m_PreviewCharacterInstance = PrefabUtility.InstantiatePrefab(CharacterPrefab, activeScene) as GameObject;
                    
                    if (m_PreviewCharacterInstance == null)
                    {
                        EditorUtility.DisplayDialog("错误", "无法实例化预制体！请检查预制体是否有效。", "确定");
                        if (previousSelection != null)
                            Selection.activeGameObject = previousSelection;
                        return;
                    }

                    m_PreviewCharacterInstance.transform.position = Vector3.zero;
                    m_PreviewCharacterInstance.name = "PreviewCharacter_" + System.DateTime.Now.ToString("HHmmss");
                    
                    // 选择实例化的对象，确保 RagdollAnimator2 的 OnValidate 操作的是实例而不是预制体资产
                    // 这样 OnValidate 中的 Selection.activeGameObject == gameObject 检查会通过
                    Selection.activeGameObject = m_PreviewCharacterInstance;

                    // 获取 HybridAnimationPhysicsController 组件
                    m_PreviewHybridController = m_PreviewCharacterInstance.GetComponent<HybridAnimationPhysicsController>();
                    if (m_PreviewHybridController == null)
                    {
                        EditorUtility.DisplayDialog("错误", "角色预制体缺少 HybridAnimationPhysicsController 组件！", "确定");
                        DestroyImmediate(m_PreviewCharacterInstance);
                        m_PreviewCharacterInstance = null;
                        if (previousSelection != null)
                            Selection.activeGameObject = previousSelection;
                        return;
                    }

                    // 确保物理系统已初始化
                    // 检查 RagdollAnimator2 组件
                    var ragdoll = m_PreviewHybridController.Ragdoll;
                    if (ragdoll == null)
                    {
                        ragdoll = m_PreviewCharacterInstance.GetComponent<FIMSpace.FProceduralAnimation.RagdollAnimator2>();
                        if (ragdoll == null)
                        {
                            EditorUtility.DisplayDialog("警告", 
                                "角色预制体缺少 RagdollAnimator2 组件！\n\n" +
                                "物理混合功能将不可用，但动画预览仍可正常工作。\n" +
                                "如需完整功能，请确保预制体包含 RagdollAnimator2 组件。", 
                                "确定");
                        }
                        else
                        {
                            // 如果组件存在但未赋值，尝试通过反射设置
                            var field = typeof(Boxing.Physics.HybridAnimationPhysicsController)
                                .GetField("m_Ragdoll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                            if (field != null)
                            {
                                field.SetValue(m_PreviewHybridController, ragdoll);
                            }
                        }
                    }

                    // 确保物理系统处于正确状态
                    if (ragdoll != null && ragdoll.Handler != null)
                    {
                        // 初始化 Ragdoll 系统
                        ragdoll.RagdollBlend = 0f; // 初始完全动画驱动
                        // User_SwitchFallState 是扩展方法，可以通过 Handler 调用
                        ragdoll.Handler.User_SwitchFallState(RagdollHandler.EAnimatingMode.Standing);
                    }

                    // 确保组件已初始化
                    if (m_PreviewHybridController.TryGetComponent<Animator>(out var animator))
                    {
                        animator.speed = AnimatorSpeed;
                        
                        // 确保 Animator Controller 已赋值
                        if (animator.runtimeAnimatorController == null && PreviewAnimatorController != null)
                        {
                            animator.runtimeAnimatorController = PreviewAnimatorController;
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    EditorUtility.DisplayDialog("错误", $"实例化预制体时发生错误：{ex.Message}", "确定");
                    if (m_PreviewCharacterInstance != null)
                    {
                        DestroyImmediate(m_PreviewCharacterInstance);
                        m_PreviewCharacterInstance = null;
                    }
                    if (previousSelection != null)
                        Selection.activeGameObject = previousSelection;
                    return;
                }
            }

            // 执行动作
            if (m_PreviewHybridController != null && PreviewActionConfig != null)
            {
                try
                {
                    // 检查动画状态是否存在（仅在能够可靠检查时进行检查）
                    if (m_PreviewHybridController.TryGetComponent<Animator>(out var animator))
                    {
                        string animationName = PreviewActionConfig.AnimationName;
                        if (!string.IsNullOrEmpty(animationName))
                        {
                            var controller = animator.runtimeAnimatorController;
                            
                            if (controller != null)
                            {
                                // 尝试使用 AnimatorController 编辑器 API（最可靠的方法）
                                var animatorController = controller as UnityEditor.Animations.AnimatorController;
                                if (animatorController != null)
                                {
                                    // 检查所有层中的状态
                                    bool stateExists = false;
                                    foreach (var layer in animatorController.layers)
                                    {
                                        var stateMachine = layer.stateMachine;
                                        foreach (var state in stateMachine.states)
                                        {
                                            if (state.state.name == animationName)
                                            {
                                                stateExists = true;
                                                break;
                                            }
                                        }
                                        if (stateExists) break;
                                        
                                        // 也检查子状态机中的状态
                                        foreach (var subStateMachine in stateMachine.stateMachines)
                                        {
                                            foreach (var state in subStateMachine.stateMachine.states)
                                            {
                                                if (state.state.name == animationName)
                                                {
                                                    stateExists = true;
                                                    break;
                                                }
                                            }
                                            if (stateExists) break;
                                        }
                                        if (stateExists) break;
                                    }
                                    
                                    // 只有在明确检查到状态不存在时才显示警告
                                    if (!stateExists)
                                    {
                                        EditorUtility.DisplayDialog("警告", 
                                            $"动画状态 '{animationName}' 在 Animator Controller 中不存在！\n\n" +
                                            $"请检查：\n" +
                                            $"1. Animator Controller 中是否包含名为 '{animationName}' 的动画状态\n" +
                                            $"2. ActionConfigSO 的 AnimationName 是否与 Animator 中的状态名称完全一致（区分大小写）\n\n" +
                                            $"将尝试播放，如果状态不存在，动画将不会播放。", 
                                            "确定");
                                    }
                                }
                                // 如果不是 AnimatorController（如 AnimatorOverrideController），
                                // 跳过检查，让 Unity 自己处理（HasState 在编辑器模式下不可靠）
                            }
                        }
                    }

                    m_PreviewHybridController.ExecuteAction(PreviewActionConfig);
                    m_IsPreviewPlaying = true;
                    m_PreviewElapsedTime = 0f;
                    ActionProgress = 0f;

                    // 设置速度
                    OnPreviewSpeedChanged();
                    OnPhysicsSpeedChanged();

                    // 开始预览循环
                    EditorApplication.update += UpdatePreview;
                }
                catch (System.Exception ex)
                {
                    EditorUtility.DisplayDialog("错误", $"执行动作时发生错误：{ex.Message}", "确定");
                    m_IsPreviewPlaying = false;
                    EditorApplication.update -= UpdatePreview;
                }
            }
        }

        private void StopPreviewInternal()
        {
            m_IsPreviewPlaying = false;
            EditorApplication.update -= UpdatePreview;

            if (m_PreviewHybridController != null)
            {
                m_PreviewHybridController.StopAction();
            }
        }

        private void ResetPreviewInternal()
        {
            StopPreviewInternal();
            m_PreviewElapsedTime = 0f;
            ActionProgress = 0f;

            if (m_PreviewCharacterInstance != null)
            {
                // 在编辑器模式下安全销毁
                if (Application.isPlaying)
                {
                    Destroy(m_PreviewCharacterInstance);
                }
                else
                {
                    DestroyImmediate(m_PreviewCharacterInstance);
                }
                m_PreviewCharacterInstance = null;
                m_PreviewHybridController = null;
            }
        }

        private Color GetProgressBarColor()
        {
            // 根据进度返回不同颜色
            if (ActionProgress < 0.3f)
                return new Color(0.2f, 0.8f, 0.2f); // 绿色 - 启动阶段
            else if (ActionProgress < 0.7f)
                return new Color(0.8f, 0.2f, 0.2f); // 红色 - 活跃阶段
            else
                return new Color(0.8f, 0.8f, 0.2f); // 黄色 - 恢复阶段
        }

        private void UpdatePreview()
        {
            if (!m_IsPreviewPlaying || m_PreviewHybridController == null || PreviewActionConfig == null)
            {
                return;
            }

            // 更新预览时间
            float deltaTime = Time.deltaTime * PhysicsSpeed;
            m_PreviewElapsedTime += deltaTime;
            
            // 更新进度条（如果不在手动拖拽状态）
            // 使用一个标志来检测是否正在手动拖拽
            if (!m_IsManuallyScrubbing)
            {
                ActionProgress = Mathf.Clamp01(m_PreviewElapsedTime / PreviewActionConfig.ActionDuration);
            }

            // 检查是否完成
            if (m_PreviewElapsedTime >= PreviewActionConfig.ActionDuration)
            {
                StopPreviewInternal();
            }
        }

        #endregion

        #region Calculation Methods

        private string CalculateFinalDamagePreview()
        {
            if (SelectedActionConfig == null || SelectedCharacterStatsConfig == null || SelectedDamageCalculationConfig == null)
            {
                return "请选择动作配置、角色配置和伤害计算配置";
            }

            // 模拟计算最终伤害（使用物理伤害作为基础，应用伤害倍率）
            // 注意：实际游戏中，基础伤害来自物理冲量计算，这里使用示例值
            float examplePhysicalDamage = 10.0f; // 示例物理伤害值
            float damageMultiplier = SelectedActionConfig.DamageMultiplier;
            float baseDamage = examplePhysicalDamage * damageMultiplier;
            float attackMultiplier = 1.0f + (SelectedCharacterStatsConfig.BaseAttack / SelectedDamageCalculationConfig.AttackModifierDivisor);
            float defenseReduction = SelectedCharacterStatsConfig.BaseDefense / (SelectedCharacterStatsConfig.BaseDefense + SelectedDamageCalculationConfig.DefenseModifierDivisor);
            float finalDamage = baseDamage * attackMultiplier * (1.0f - defenseReduction);
            finalDamage = Mathf.Max(SelectedDamageCalculationConfig.MinDamage, finalDamage);

            return $"物理伤害（示例）: {examplePhysicalDamage:F2}\n" +
                   $"伤害倍率: {damageMultiplier:F2}x\n" +
                   $"基础伤害: {baseDamage:F2}\n" +
                   $"攻击力修正: {attackMultiplier:F2}x\n" +
                   $"防御力减伤: {defenseReduction:P1}\n" +
                   $"最终伤害: {finalDamage:F2}";
        }

        private string CalculateStunDurationPreview()
        {
            if (SelectedActionConfig == null || SelectedCharacterStatsConfig == null || SelectedDamageCalculationConfig == null)
            {
                return "请选择动作配置、角色配置和伤害计算配置";
            }

            // 先计算最终伤害（使用物理伤害作为基础，应用伤害倍率）
            // 注意：实际游戏中，基础伤害来自物理冲量计算，这里使用示例值
            float examplePhysicalDamage = 10.0f; // 示例物理伤害值
            float damageMultiplier = SelectedActionConfig.DamageMultiplier;
            float baseDamage = examplePhysicalDamage * damageMultiplier;
            float attackMultiplier = 1.0f + (SelectedCharacterStatsConfig.BaseAttack / SelectedDamageCalculationConfig.AttackModifierDivisor);
            float defenseReduction = SelectedCharacterStatsConfig.BaseDefense / (SelectedCharacterStatsConfig.BaseDefense + SelectedDamageCalculationConfig.DefenseModifierDivisor);
            float finalDamage = baseDamage * attackMultiplier * (1.0f - defenseReduction);
            finalDamage = Mathf.Max(SelectedDamageCalculationConfig.MinDamage, finalDamage);

            // 计算硬直时间
            if (finalDamage < SelectedDamageCalculationConfig.StunThreshold)
            {
                return $"伤害 {finalDamage:F2} < 硬直阈值 {SelectedDamageCalculationConfig.StunThreshold:F2}，不会触发硬直";
            }

            float baseDuration = SelectedDamageCalculationConfig.BaseStunDuration * (finalDamage / SelectedDamageCalculationConfig.StunThreshold);
            float finalDuration = baseDuration * (1.0f - SelectedCharacterStatsConfig.StunResistance);
            finalDuration = Mathf.Max(0.1f, finalDuration);

            return $"基础硬直时间: {baseDuration:F2}秒\n" +
                   $"硬直抗性: {SelectedCharacterStatsConfig.StunResistance:P1}\n" +
                   $"最终硬直时间: {finalDuration:F2}秒";
        }

        private string CalculateStaminaAfterActionPreview()
        {
            if (SelectedActionConfig == null || SelectedCharacterStatsConfig == null)
            {
                return "请选择动作配置和角色配置";
            }

            float maxStamina = SelectedCharacterStatsConfig.MaxStamina;
            float staminaCost = SelectedActionConfig.StaminaCost;
            float remainingStamina = Mathf.Max(0f, maxStamina - staminaCost);

            return $"最大体力: {maxStamina:F0}\n" +
                   $"动作消耗: {staminaCost:F0}\n" +
                   $"剩余体力: {remainingStamina:F0} ({remainingStamina / maxStamina:P1})";
        }

        private string CalculateCriticalChancePreview()
        {
            if (SelectedCharacterStatsConfig == null)
            {
                return "请选择角色配置";
            }

            float criticalChance = SelectedCharacterStatsConfig.CriticalChance;
            float criticalMultiplier = SelectedCharacterStatsConfig.CriticalMultiplier;

            return $"暴击率: {criticalChance:P1}\n" +
                   $"暴击倍率: {criticalMultiplier:F1}x\n" +
                   $"期望伤害加成: {(criticalChance * (criticalMultiplier - 1f)):P1}";
        }

        #endregion

        #region Comparison Methods

        private string CompareActionConfigs()
        {
            if (CompareActionConfigA == null || CompareActionConfigB == null)
            {
                return "请选择两个动作配置进行对比";
            }

            if (CompareActionConfigA == CompareActionConfigB)
            {
                return "两个配置相同，无需对比";
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("动作配置对比：");
            sb.AppendLine("");

            CompareField("动画名称", CompareActionConfigA.AnimationName, CompareActionConfigB.AnimationName, sb);
            CompareField("动作时长", CompareActionConfigA.ActionDuration, CompareActionConfigB.ActionDuration, sb);
            CompareField("体力消耗", CompareActionConfigA.StaminaCost, CompareActionConfigB.StaminaCost, sb);
            CompareField("冷却时间", CompareActionConfigA.CooldownDuration, CompareActionConfigB.CooldownDuration, sb);
            CompareField("伤害倍率", CompareActionConfigA.DamageMultiplier, CompareActionConfigB.DamageMultiplier, sb);
            CompareField("打断优先级", CompareActionConfigA.InterruptPriority, CompareActionConfigB.InterruptPriority, sb);

            return sb.ToString();
        }

        private string CompareCharacterStatsConfigs()
        {
            if (CompareCharacterStatsConfigA == null || CompareCharacterStatsConfigB == null)
            {
                return "请选择两个角色配置进行对比";
            }

            if (CompareCharacterStatsConfigA == CompareCharacterStatsConfigB)
            {
                return "两个配置相同，无需对比";
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("角色配置对比：");
            sb.AppendLine("");

            CompareField("最大生命值", CompareCharacterStatsConfigA.MaxHealth, CompareCharacterStatsConfigB.MaxHealth, sb);
            CompareField("最大体力值", CompareCharacterStatsConfigA.MaxStamina, CompareCharacterStatsConfigB.MaxStamina, sb);
            CompareField("基础攻击力", CompareCharacterStatsConfigA.BaseAttack, CompareCharacterStatsConfigB.BaseAttack, sb);
            CompareField("基础防御力", CompareCharacterStatsConfigA.BaseDefense, CompareCharacterStatsConfigB.BaseDefense, sb);
            CompareField("暴击率", CompareCharacterStatsConfigA.CriticalChance, CompareCharacterStatsConfigB.CriticalChance, sb);
            CompareField("暴击倍率", CompareCharacterStatsConfigA.CriticalMultiplier, CompareCharacterStatsConfigB.CriticalMultiplier, sb);

            return sb.ToString();
        }

        private void CompareField(string fieldName, float valueA, float valueB, System.Text.StringBuilder sb)
        {
            if (Mathf.Approximately(valueA, valueB)) return;

            sb.AppendLine($"{fieldName}:");
            sb.AppendLine($"  A: {valueA}");
            sb.AppendLine($"  B: {valueB}");
            sb.AppendLine($"  差异: {GetDifference(valueA, valueB)}");
            sb.AppendLine("");
        }

        private void CompareField(string fieldName, int valueA, int valueB, System.Text.StringBuilder sb)
        {
            if (valueA == valueB) return;

            sb.AppendLine($"{fieldName}:");
            sb.AppendLine($"  A: {valueA}");
            sb.AppendLine($"  B: {valueB}");
            sb.AppendLine($"  差异: {GetDifference(valueA, valueB)}");
            sb.AppendLine("");
        }

        private void CompareField(string fieldName, string valueA, string valueB, System.Text.StringBuilder sb)
        {
            if (valueA == valueB) return;

            sb.AppendLine($"{fieldName}:");
            sb.AppendLine($"  A: {valueA}");
            sb.AppendLine($"  B: {valueB}");
            sb.AppendLine("");
        }

        private string GetDifference(float a, float b)
        {
            float diff = a - b;
            float percent = b != 0 ? (diff / b) * 100f : 0f;
            return $"{diff:+#0.00;-#0.00;0.00} ({percent:+#0.0;-#0.0;0.0}%)";
        }

        private string GetDifference(int a, int b)
        {
            int diff = a - b;
            float percent = b != 0 ? (diff / (float)b) * 100f : 0f;
            return $"{diff:+#0;-#0;0} ({percent:+#0.0;-#0.0;0.0}%)";
        }

        #endregion

        #region Validation Methods

        private string ValidateActionConfig()
        {
            if (SelectedActionConfig == null)
            {
                return "请先选择动作配置";
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            bool hasErrors = false;

            // 检查动画名称
            if (string.IsNullOrEmpty(SelectedActionConfig.AnimationName))
            {
                sb.AppendLine("❌ 动画名称为空");
                hasErrors = true;
            }

            // 检查动作时长
            if (SelectedActionConfig.ActionDuration <= 0f)
            {
                sb.AppendLine("❌ 动作时长必须大于0");
                hasErrors = true;
            }

            // 检查活跃阶段比例
            if (SelectedActionConfig.ActiveStartRatio >= SelectedActionConfig.ActiveEndRatio)
            {
                sb.AppendLine("❌ 活跃阶段开始比例必须小于结束比例");
                hasErrors = true;
            }

            // 检查肌肉力量曲线
            if (SelectedActionConfig.MusclePowerCurve == null || SelectedActionConfig.MusclePowerCurve.length == 0)
            {
                sb.AppendLine("⚠️ 肌肉力量曲线未设置（将使用默认曲线）");
            }

            if (!hasErrors)
            {
                sb.AppendLine("✅ 配置验证通过");
            }

            return sb.ToString();
        }

        private string ValidateCharacterStatsConfig()
        {
            if (SelectedCharacterStatsConfig == null)
            {
                return "请先选择角色配置";
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            bool hasErrors = false;

            // 检查生命值
            if (SelectedCharacterStatsConfig.MaxHealth <= 0f)
            {
                sb.AppendLine("❌ 最大生命值必须大于0");
                hasErrors = true;
            }

            // 检查体力值
            if (SelectedCharacterStatsConfig.MaxStamina <= 0f)
            {
                sb.AppendLine("❌ 最大体力值必须大于0");
                hasErrors = true;
            }

            // 检查暴击率范围
            if (SelectedCharacterStatsConfig.CriticalChance < 0f || SelectedCharacterStatsConfig.CriticalChance > 1f)
            {
                sb.AppendLine("❌ 暴击率必须在0-1之间");
                hasErrors = true;
            }

            if (!hasErrors)
            {
                sb.AppendLine("✅ 配置验证通过");
            }

            return sb.ToString();
        }

        private void ValidateAllConfigsInternal()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("配置验证报告：");
            sb.AppendLine("");

            int totalConfigs = 0;
            int validConfigs = 0;

            // 验证所有动作配置
            var actionConfigs = GetActionConfigs().ToList();
            foreach (var config in actionConfigs)
            {
                totalConfigs++;
                if (ValidateSingleActionConfig(config))
                {
                    validConfigs++;
                }
            }

            // 验证所有角色配置
            var characterConfigs = GetCharacterStatsConfigs().ToList();
            foreach (var config in characterConfigs)
            {
                totalConfigs++;
                if (ValidateSingleCharacterStatsConfig(config))
                {
                    validConfigs++;
                }
            }

            sb.AppendLine($"总计: {totalConfigs} 个配置");
            sb.AppendLine($"有效: {validConfigs} 个配置");
            sb.AppendLine($"无效: {totalConfigs - validConfigs} 个配置");

            EditorUtility.DisplayDialog("验证完成", sb.ToString(), "确定");
        }

        private bool ValidateSingleActionConfig(ActionConfigSO config)
        {
            return !string.IsNullOrEmpty(config.AnimationName) &&
                   config.ActionDuration > 0f &&
                   config.ActiveStartRatio < config.ActiveEndRatio;
        }

        private bool ValidateSingleCharacterStatsConfig(CharacterStatsConfigSO config)
        {
            return config.MaxHealth > 0f &&
                   config.MaxStamina > 0f &&
                   config.CriticalChance >= 0f && config.CriticalChance <= 1f;
        }

        #endregion

        #region Template and Creation Methods

        private void ShowActionConfigTemplateMenu()
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("快速攻击模板"), false, () => CreateActionConfigFromTemplate("快速攻击", GetQuickAttackTemplate()));
            menu.AddItem(new GUIContent("重击模板"), false, () => CreateActionConfigFromTemplate("重击", GetHeavyAttackTemplate()));
            menu.AddItem(new GUIContent("防御模板"), false, () => CreateActionConfigFromTemplate("防御", GetBlockTemplate()));
            menu.AddItem(new GUIContent("空模板"), false, () => CreateActionConfigFromTemplate("新动作", GetEmptyTemplate()));
            menu.ShowAsContext();
        }

        private void ShowCharacterStatsConfigTemplateMenu()
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("玩家模板"), false, () => CreateCharacterStatsConfigFromTemplate("玩家", GetPlayerTemplate()));
            menu.AddItem(new GUIContent("AI简单模板"), false, () => CreateCharacterStatsConfigFromTemplate("AI简单", GetAIEasyTemplate()));
            menu.AddItem(new GUIContent("AI困难模板"), false, () => CreateCharacterStatsConfigFromTemplate("AI困难", GetAIHardTemplate()));
            menu.AddItem(new GUIContent("空模板"), false, () => CreateCharacterStatsConfigFromTemplate("新角色", GetEmptyCharacterTemplate()));
            menu.ShowAsContext();
        }

        private void CreateActionConfigFromTemplate(string name, ActionConfigData template)
        {
            string path = EditorUtility.SaveFilePanelInProject("保存动作配置", name + "Config", "asset", "选择保存位置");
            if (string.IsNullOrEmpty(path)) return;

            ActionConfigSO config = ScriptableObject.CreateInstance<ActionConfigSO>();
            config.AnimationName = template.AnimationName;
            config.ActionDuration = template.ActionDuration;
            config.ActiveStartRatio = template.ActiveStartRatio;
            config.ActiveEndRatio = template.ActiveEndRatio;
            config.MusclePowerCurve = template.MusclePowerCurve;
            config.MuscleMultiplier = template.MuscleMultiplier;
            config.EnterTransitionTime = template.EnterTransitionTime;
            config.ExitTransitionTime = template.ExitTransitionTime;
            config.StaminaCost = template.StaminaCost;
            config.CooldownDuration = template.CooldownDuration;
            config.InterruptPriority = template.InterruptPriority;
            config.DamageMultiplier = template.DamageMultiplier;
            config.MaxStunDurationOverride = template.MaxStunDurationOverride;

            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            SelectedActionConfig = config;
            EditorUtility.DisplayDialog("完成", $"已创建动作配置: {path}", "确定");
        }

        private void CreateCharacterStatsConfigFromTemplate(string name, CharacterStatsConfigData template)
        {
            string path = EditorUtility.SaveFilePanelInProject("保存角色配置", name + "Stats", "asset", "选择保存位置");
            if (string.IsNullOrEmpty(path)) return;

            CharacterStatsConfigSO config = ScriptableObject.CreateInstance<CharacterStatsConfigSO>();
            config.MaxHealth = template.MaxHealth;
            config.MaxStamina = template.MaxStamina;
            config.StaminaRecoveryRate = template.StaminaRecoveryRate;
            config.BaseAttack = template.BaseAttack;
            config.BaseDefense = template.BaseDefense;
            config.AttackSpeed = template.AttackSpeed;
            config.MoveSpeed = template.MoveSpeed;
            config.RotationSpeed = template.RotationSpeed;
            config.MoveStaminaCost = template.MoveStaminaCost;
            config.StunResistance = template.StunResistance;
            config.KnockdownResistance = template.KnockdownResistance;
            config.CriticalChance = template.CriticalChance;
            config.CriticalMultiplier = template.CriticalMultiplier;

            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            SelectedCharacterStatsConfig = config;
            EditorUtility.DisplayDialog("完成", $"已创建角色配置: {path}", "确定");
        }

        private void CreateCollisionEvaluatorConfig()
        {
            string path = EditorUtility.SaveFilePanelInProject("保存碰撞配置", "DefaultCollisionEval", "asset", "选择保存位置");
            if (string.IsNullOrEmpty(path)) return;

            DynamicCollisionEvaluatorConfigSO config = ScriptableObject.CreateInstance<DynamicCollisionEvaluatorConfigSO>();
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            SelectedCollisionEvaluatorConfig = config;
            EditorUtility.DisplayDialog("完成", $"已创建碰撞配置: {path}", "确定");
        }

        private void CreateDamageCalculationConfig()
        {
            string path = EditorUtility.SaveFilePanelInProject("保存伤害计算配置", "DefaultDamageCalculationConfig", "asset", "选择保存位置");
            if (string.IsNullOrEmpty(path)) return;

            DamageCalculationConfigSO config = ScriptableObject.CreateInstance<DamageCalculationConfigSO>();
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            SelectedDamageCalculationConfig = config;
            EditorUtility.DisplayDialog("完成", $"已创建伤害计算配置: {path}", "确定");
        }

        private void DuplicateConfig<T>(T config, string configTypeName) where T : ScriptableObject
        {
            if (config == null) return;

            string assetPath = AssetDatabase.GetAssetPath(config);
            if (string.IsNullOrEmpty(assetPath))
            {
                EditorUtility.DisplayDialog("错误", "无法找到配置文件的路径。", "确定");
                return;
            }

            string newName = ShowInputDialog("复制配置", "请输入新配置的名称:", config.name + "_Copy");
            if (string.IsNullOrEmpty(newName)) return;

            string directory = System.IO.Path.GetDirectoryName(assetPath);
            string extension = System.IO.Path.GetExtension(assetPath);
            string newPath = System.IO.Path.Combine(directory, newName + extension);

            if (System.IO.File.Exists(newPath))
            {
                if (!EditorUtility.DisplayDialog("确认", $"文件 {newPath} 已存在，是否覆盖？", "覆盖", "取消"))
                    return;
            }

            if (AssetDatabase.CopyAsset(assetPath, newPath))
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                T newConfig = AssetDatabase.LoadAssetAtPath<T>(newPath);
                if (newConfig != null)
                {
                    // 更新选中项
                    if (config is ActionConfigSO)
                        SelectedActionConfig = newConfig as ActionConfigSO;
                    else if (config is CharacterStatsConfigSO)
                        SelectedCharacterStatsConfig = newConfig as CharacterStatsConfigSO;
                    else if (config is DynamicCollisionEvaluatorConfigSO)
                        SelectedCollisionEvaluatorConfig = newConfig as DynamicCollisionEvaluatorConfigSO;
                    else if (config is DamageCalculationConfigSO)
                        SelectedDamageCalculationConfig = newConfig as DamageCalculationConfigSO;

                    EditorUtility.DisplayDialog("完成", $"{configTypeName}已复制为: {newPath}", "确定");
                    EditorGUIUtility.PingObject(newConfig);
                }
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "复制配置失败。", "确定");
            }
        }

        private void DeleteConfig<T>(T config, string configTypeName) where T : ScriptableObject
        {
            if (config == null) return;

            string assetPath = AssetDatabase.GetAssetPath(config);
            if (string.IsNullOrEmpty(assetPath))
            {
                EditorUtility.DisplayDialog("错误", "无法找到配置文件的路径。", "确定");
                return;
            }

            if (!EditorUtility.DisplayDialog("确认删除", $"确定要删除 {configTypeName} '{config.name}' 吗？\n\n路径: {assetPath}\n\n此操作无法撤销！", "删除", "取消"))
                return;

            // 清除选中项
            if (config is ActionConfigSO)
                SelectedActionConfig = null;
            else if (config is CharacterStatsConfigSO)
                SelectedCharacterStatsConfig = null;
            else if (config is DynamicCollisionEvaluatorConfigSO)
                SelectedCollisionEvaluatorConfig = null;
            else if (config is DamageCalculationConfigSO)
                SelectedDamageCalculationConfig = null;

            if (AssetDatabase.DeleteAsset(assetPath))
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("完成", $"{configTypeName}已删除。", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "删除配置失败。", "确定");
            }
        }

        private void RenameConfig<T>(T config) where T : ScriptableObject
        {
            if (config == null) return;

            string assetPath = AssetDatabase.GetAssetPath(config);
            if (string.IsNullOrEmpty(assetPath))
            {
                EditorUtility.DisplayDialog("错误", "无法找到配置文件的路径。", "确定");
                return;
            }

            string newName = ShowInputDialog("重命名配置", "请输入新名称:", config.name);
            if (string.IsNullOrEmpty(newName) || newName == config.name) return;

            string directory = System.IO.Path.GetDirectoryName(assetPath);
            string extension = System.IO.Path.GetExtension(assetPath);
            string newPath = System.IO.Path.Combine(directory, newName + extension);

            if (System.IO.File.Exists(newPath))
            {
                EditorUtility.DisplayDialog("错误", $"文件 {newPath} 已存在，无法重命名。", "确定");
                return;
            }

            string error = AssetDatabase.MoveAsset(assetPath, newPath);
            if (string.IsNullOrEmpty(error))
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("完成", $"配置已重命名为: {newName}", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("错误", $"重命名失败: {error}", "确定");
            }
        }

        #endregion

        #region Template Data Classes

        private class ActionConfigData
        {
            public string AnimationName;
            public float ActionDuration;
            public float ActiveStartRatio;
            public float ActiveEndRatio;
            public AnimationCurve MusclePowerCurve;
            public float MuscleMultiplier;
            public float EnterTransitionTime;
            public float ExitTransitionTime;
            public float StaminaCost;
            public float CooldownDuration;
            public int InterruptPriority;
            public float DamageMultiplier;
            public float MaxStunDurationOverride;
        }

        private class CharacterStatsConfigData
        {
            public float MaxHealth;
            public float MaxStamina;
            public float StaminaRecoveryRate;
            public float BaseAttack;
            public float BaseDefense;
            public float AttackSpeed;
            public float MoveSpeed;
            public float RotationSpeed;
            public float MoveStaminaCost;
            public float StunResistance;
            public float KnockdownResistance;
            public float CriticalChance;
            public float CriticalMultiplier;
        }

        private ActionConfigData GetQuickAttackTemplate()
        {
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 1.0f);
            curve.AddKey(0.9f, 1.0f);
            curve.AddKey(1.0f, 0.3f);

            return new ActionConfigData
            {
                AnimationName = "QuickAttack",
                ActionDuration = 0.5f,
                ActiveStartRatio = 0.3f,
                ActiveEndRatio = 0.7f,
                MusclePowerCurve = curve,
                MuscleMultiplier = 1.0f,
                EnterTransitionTime = 0.1f,
                ExitTransitionTime = 0.1f,
                StaminaCost = 10f,
                CooldownDuration = 0.3f,
                InterruptPriority = 30,
                DamageMultiplier = 1.0f,
                MaxStunDurationOverride = 0f
            };
        }

        private ActionConfigData GetHeavyAttackTemplate()
        {
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 1.0f);
            curve.AddKey(0.9f, 1.0f);
            curve.AddKey(1.0f, 0.3f);

            return new ActionConfigData
            {
                AnimationName = "HeavyAttack",
                ActionDuration = 1.0f,
                ActiveStartRatio = 0.3f,
                ActiveEndRatio = 0.7f,
                MusclePowerCurve = curve,
                MuscleMultiplier = 1.2f,
                EnterTransitionTime = 0.15f,
                ExitTransitionTime = 0.15f,
                StaminaCost = 20f,
                CooldownDuration = 1.0f,
                InterruptPriority = 40,
                DamageMultiplier = 1.5f,
                MaxStunDurationOverride = 0f
            };
        }

        private ActionConfigData GetBlockTemplate()
        {
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 0.7f);
            curve.AddKey(1.0f, 0.7f);

            return new ActionConfigData
            {
                AnimationName = "Block",
                ActionDuration = 0.4f,
                ActiveStartRatio = 0.0f,
                ActiveEndRatio = 1.0f,
                MusclePowerCurve = curve,
                MuscleMultiplier = 1.0f,
                EnterTransitionTime = 0.1f,
                ExitTransitionTime = 0.1f,
                StaminaCost = 5f,
                CooldownDuration = 0.2f,
                InterruptPriority = 100,
                DamageMultiplier = 0.0f,
                MaxStunDurationOverride = 0f
            };
        }

        private ActionConfigData GetEmptyTemplate()
        {
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 1.0f);
            curve.AddKey(0.9f, 1.0f);
            curve.AddKey(1.0f, 0.3f);

            return new ActionConfigData
            {
                AnimationName = "",
                ActionDuration = 0.8f,
                ActiveStartRatio = 0.3f,
                ActiveEndRatio = 0.7f,
                MusclePowerCurve = curve,
                MuscleMultiplier = 1.0f,
                EnterTransitionTime = 0.1f,
                ExitTransitionTime = 0.1f,
                StaminaCost = 15f,
                CooldownDuration = 1.5f,
                InterruptPriority = 10,
                DamageMultiplier = 1.0f,
                MaxStunDurationOverride = 0f
            };
        }

        private CharacterStatsConfigData GetPlayerTemplate()
        {
            return new CharacterStatsConfigData
            {
                MaxHealth = 100f,
                MaxStamina = 100f,
                StaminaRecoveryRate = 10f,
                BaseAttack = 10f,
                BaseDefense = 5f,
                AttackSpeed = 1.0f,
                MoveSpeed = 2.5f,
                RotationSpeed = 360f,
                MoveStaminaCost = 5.0f,
                StunResistance = 0.1f,
                KnockdownResistance = 0.15f,
                CriticalChance = 0.15f,
                CriticalMultiplier = 2.0f
            };
        }

        private CharacterStatsConfigData GetAIEasyTemplate()
        {
            return new CharacterStatsConfigData
            {
                MaxHealth = 80f,
                MaxStamina = 100f,
                StaminaRecoveryRate = 12f,
                BaseAttack = 8f,
                BaseDefense = 6f,
                AttackSpeed = 0.9f,
                MoveSpeed = 2.0f,
                RotationSpeed = 300f,
                MoveStaminaCost = 4.0f,
                StunResistance = 0.05f,
                KnockdownResistance = 0.1f,
                CriticalChance = 0.1f,
                CriticalMultiplier = 1.8f
            };
        }

        private CharacterStatsConfigData GetAIHardTemplate()
        {
            return new CharacterStatsConfigData
            {
                MaxHealth = 120f,
                MaxStamina = 120f,
                StaminaRecoveryRate = 15f,
                BaseAttack = 15f,
                BaseDefense = 8f,
                AttackSpeed = 1.2f,
                MoveSpeed = 3.0f,
                RotationSpeed = 420f,
                MoveStaminaCost = 6.0f,
                StunResistance = 0.2f,
                KnockdownResistance = 0.25f,
                CriticalChance = 0.2f,
                CriticalMultiplier = 2.5f
            };
        }

        private CharacterStatsConfigData GetEmptyCharacterTemplate()
        {
            return new CharacterStatsConfigData
            {
                MaxHealth = 100f,
                MaxStamina = 100f,
                StaminaRecoveryRate = 10f,
                BaseAttack = 10f,
                BaseDefense = 5f,
                AttackSpeed = 1.0f,
                MoveSpeed = 2.5f,
                RotationSpeed = 360f,
                MoveStaminaCost = 5.0f,
                StunResistance = 0f,
                KnockdownResistance = 0f,
                CriticalChance = 0.1f,
                CriticalMultiplier = 2.0f
            };
        }

        #endregion

        #region Preset Management

        private void SaveConfigPreset()
        {
            if (SelectedActionConfig == null && SelectedCharacterStatsConfig == null)
            {
                EditorUtility.DisplayDialog("提示", "请先选择要保存的配置！", "确定");
                return;
            }

            if (string.IsNullOrEmpty(PresetNameToSave))
            {
                EditorUtility.DisplayDialog("提示", "请输入预设名称！", "确定");
                return;
            }

            string presetName = PresetNameToSave;

            // 创建预设数据
            ConfigPresetData preset = new ConfigPresetData
            {
                PresetName = presetName,
                ActionConfigPath = SelectedActionConfig != null ? AssetDatabase.GetAssetPath(SelectedActionConfig) : "",
                CharacterStatsConfigPath = SelectedCharacterStatsConfig != null ? AssetDatabase.GetAssetPath(SelectedCharacterStatsConfig) : "",
                CollisionEvaluatorConfigPath = SelectedCollisionEvaluatorConfig != null ? AssetDatabase.GetAssetPath(SelectedCollisionEvaluatorConfig) : "",
                DamageCalculationConfigPath = SelectedDamageCalculationConfig != null ? AssetDatabase.GetAssetPath(SelectedDamageCalculationConfig) : ""
            };

            // 保存为JSON
            string presetPath = "Assets/ScriptableObjects/Presets";
            if (!Directory.Exists(presetPath))
            {
                Directory.CreateDirectory(presetPath);
            }

            string json = JsonUtility.ToJson(preset, true);
            File.WriteAllText($"{presetPath}/{presetName}.json", json);

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("完成", $"预设已保存: {presetPath}/{presetName}.json", "确定");
        }

        private void LoadConfigPreset(string presetName)
        {
            if (string.IsNullOrEmpty(presetName))
            {
                EditorUtility.DisplayDialog("提示", "请先选择预设！", "确定");
                return;
            }

            string presetPath = $"Assets/ScriptableObjects/Presets/{presetName}.json";
            if (!File.Exists(presetPath))
            {
                EditorUtility.DisplayDialog("错误", $"预设文件不存在: {presetPath}", "确定");
                return;
            }

            string json = File.ReadAllText(presetPath);
            ConfigPresetData preset = JsonUtility.FromJson<ConfigPresetData>(json);

            // 加载配置
            if (!string.IsNullOrEmpty(preset.ActionConfigPath))
            {
                SelectedActionConfig = AssetDatabase.LoadAssetAtPath<ActionConfigSO>(preset.ActionConfigPath);
            }

            if (!string.IsNullOrEmpty(preset.CharacterStatsConfigPath))
            {
                SelectedCharacterStatsConfig = AssetDatabase.LoadAssetAtPath<CharacterStatsConfigSO>(preset.CharacterStatsConfigPath);
            }

            if (!string.IsNullOrEmpty(preset.CollisionEvaluatorConfigPath))
            {
                SelectedCollisionEvaluatorConfig = AssetDatabase.LoadAssetAtPath<DynamicCollisionEvaluatorConfigSO>(preset.CollisionEvaluatorConfigPath);
            }

            if (!string.IsNullOrEmpty(preset.DamageCalculationConfigPath))
            {
                SelectedDamageCalculationConfig = AssetDatabase.LoadAssetAtPath<DamageCalculationConfigSO>(preset.DamageCalculationConfigPath);
            }

            EditorUtility.DisplayDialog("完成", $"预设已加载: {presetName}", "确定");
        }

        [System.Serializable]
        private class ConfigPresetData
        {
            public string PresetName;
            public string ActionConfigPath;
            public string CharacterStatsConfigPath;
            public string CollisionEvaluatorConfigPath;
            public string DamageCalculationConfigPath;
        }

        #endregion

        #region Unity Lifecycle

        protected override void OnEnable()
        {
            base.OnEnable();
            minSize = new Vector2(800, 600);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopPreviewInternal();
            ResetPreviewInternal();
        }

        #endregion

        #region Helper Methods

        private string ShowInputDialog(string title, string message, string defaultValue)
        {
            InputDialogWindow dialog = ScriptableObject.CreateInstance<InputDialogWindow>();
            dialog.Initialize(message, defaultValue);
            dialog.titleContent = new GUIContent(title);
            dialog.ShowModal();
            string result = dialog.Result;
            dialog.Close();
            return result;
        }

        #endregion
    }

    /// <summary>
    /// 简单的输入对话框窗口
    /// </summary>
    public class InputDialogWindow : EditorWindow
    {
        private string m_Message;
        private string m_InputValue;
        private string m_Result;
        private bool m_Initialized;
        private bool m_ShouldClose;

        public string Result => m_Result;

        public void Initialize(string message, string defaultValue)
        {
            m_Message = message;
            m_InputValue = defaultValue;
            m_Result = null;
            m_Initialized = true;
            m_ShouldClose = false;
            minSize = new Vector2(300, 120);
            maxSize = new Vector2(400, 120);
        }

        private void OnGUI()
        {
            if (!m_Initialized) return;

            GUILayout.Space(10);
            GUILayout.Label(m_Message, EditorStyles.wordWrappedLabel);
            GUILayout.Space(10);

            GUI.SetNextControlName("InputField");
            m_InputValue = EditorGUILayout.TextField(m_InputValue);
            
            if (Event.current.type == EventType.Layout)
            {
                EditorGUI.FocusTextInControl("InputField");
            }

            GUILayout.Space(10);

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("确定", GUILayout.Width(80)))
            {
                m_Result = m_InputValue;
                m_ShouldClose = true;
            }

            if (GUILayout.Button("取消", GUILayout.Width(80)))
            {
                m_Result = null;
                m_ShouldClose = true;
            }

            GUILayout.EndHorizontal();

            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    m_Result = m_InputValue;
                    m_ShouldClose = true;
                    Event.current.Use();
                }
                else if (Event.current.keyCode == KeyCode.Escape)
                {
                    m_Result = null;
                    m_ShouldClose = true;
                    Event.current.Use();
                }
            }

            if (m_ShouldClose)
            {
                Close();
            }
        }
    }

}
#endif
// End of file

