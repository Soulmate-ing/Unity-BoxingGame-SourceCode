#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Boxing.Data;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Boxing.Editor
{
    /// <summary>
    /// ActionConfig 批量配置器
    /// 
    /// 职责：提供一键批量配置所有 ActionConfigSO 的功能，支持多套预设方案
    /// 
    /// 功能：
    /// 1. 扫描指定文件夹的所有 ActionConfigSO 资源
    /// 2. 提供三套预设方案（激进型、保守型、平衡型）
    /// 3. 根据动作类型自动匹配预设值
    /// 4. 批量应用配置并保存
    /// </summary>
    public class ActionConfigBatchConfigurator : OdinEditorWindow
    {
        #region Menu Item
        
        [MenuItem("BoxingAI/ActionConfig 批量配置器")]
        private static void OpenWindow()
        {
            var window = GetWindow<ActionConfigBatchConfigurator>("ActionConfig 批量配置器");
            window.minSize = new Vector2(800, 600);
            window.Show();
        }
        
        #endregion
        
        #region 预设方案数据结构
        
        [System.Serializable]
        public class ActionConfigPreset
        {
            [Title("移动动作配置")]
            [HorizontalGroup("Movement")]
            [LabelWidth(100)]
            public float movementBaseScore = 10f;
            
            [Title("勾拳配置")]
            [HorizontalGroup("Hook")]
            [LabelWidth(100)]
            public float hookIdealRange = 1.0f;
            [LabelWidth(100)]
            public float hookRangeTolerance = 0.2f;
            [LabelWidth(100)]
            public float hookBaseScore = 20f;
            [LabelWidth(100)]
            public float hookStaminaCost = 10f;
            [LabelWidth(100)]
            public float hookCooldown = 0.3f;
            
            [Title("上勾拳配置")]
            [HorizontalGroup("Uppercut")]
            [LabelWidth(100)]
            public float uppercutIdealRange = 0.9f;
            [LabelWidth(100)]
            public float uppercutRangeTolerance = 0.3f;
            [LabelWidth(100)]
            public float uppercutBaseScore = 25f;
            [LabelWidth(100)]
            public float uppercutStaminaCost = 15f;
            [LabelWidth(100)]
            public float uppercutCooldown = 0.4f;
            
            [Title("踢击配置")]
            [HorizontalGroup("Kick")]
            [LabelWidth(100)]
            public float kickIdealRange = 1.2f;
            [LabelWidth(100)]
            public float kickRangeTolerance = 0.3f;
            [LabelWidth(100)]
            public float kickBaseScore = 18f;
            [LabelWidth(100)]
            public float kickStaminaCost = 12f;
            [LabelWidth(100)]
            public float kickCooldown = 0.35f;
            
            [Title("防御配置")]
            [HorizontalGroup("Block")]
            [LabelWidth(100)]
            public float blockIdealRange = 1.0f;
            [LabelWidth(100)]
            public float blockRangeTolerance = 0.3f;
            [LabelWidth(100)]
            public float blockBaseScore = 5f;
            [LabelWidth(100)]
            public float blockStaminaCost = 5f;
            [LabelWidth(100)]
            public float blockCooldown = 0.2f;
        }
        
        #endregion
        
        #region 预设方案定义
        
        private static ActionConfigPreset GetAggressivePreset()
        {
            return new ActionConfigPreset
            {
                movementBaseScore = 10f,
                hookIdealRange = 0.8f,  // 更近的距离，避免远距离攻击
                hookRangeTolerance = 0.15f,  // 更小的容差，要求更精确
                hookBaseScore = 28f,  // 高攻击分
                hookStaminaCost = 10f,
                hookCooldown = 0.25f,  // 短冷却，高频率
                uppercutIdealRange = 0.7f,  // 更近的距离
                uppercutRangeTolerance = 0.2f,
                uppercutBaseScore = 30f,  // 高攻击分
                uppercutStaminaCost = 15f,
                uppercutCooldown = 0.35f,
                kickIdealRange = 1.0f,  // 踢击稍远一些
                kickRangeTolerance = 0.25f,
                kickBaseScore = 25f,  // 高攻击分
                kickStaminaCost = 12f,
                kickCooldown = 0.3f,
                blockIdealRange = 1.0f,
                blockRangeTolerance = 0.3f,
                blockBaseScore = 3f,  // 低防御分，避免过度防御
                blockStaminaCost = 5f,
                blockCooldown = 0.2f
            };
        }
        
        private static ActionConfigPreset GetDefensivePreset()
        {
            return new ActionConfigPreset
            {
                movementBaseScore = 12f,
                hookIdealRange = 0.8f,  // 更近的距离
                hookRangeTolerance = 0.15f,
                hookBaseScore = 15f,  // 低攻击分
                hookStaminaCost = 10f,
                hookCooldown = 0.4f,  // 长冷却，低频率
                uppercutIdealRange = 0.7f,  // 更近的距离
                uppercutRangeTolerance = 0.2f,
                uppercutBaseScore = 18f,  // 低攻击分
                uppercutStaminaCost = 15f,
                uppercutCooldown = 0.5f,
                kickIdealRange = 1.0f,  // 踢击稍远一些
                kickRangeTolerance = 0.25f,
                kickBaseScore = 15f,  // 低攻击分
                kickStaminaCost = 12f,
                kickCooldown = 0.45f,
                blockIdealRange = 1.0f,
                blockRangeTolerance = 0.3f,
                blockBaseScore = 15f,  // 高防御分
                blockStaminaCost = 5f,
                blockCooldown = 0.15f  // 短冷却，快速防御
            };
        }
        
        private static ActionConfigPreset GetBalancedPreset()
        {
            return new ActionConfigPreset
            {
                movementBaseScore = 10f,
                hookIdealRange = 0.8f,  // 更近的距离，避免远距离攻击
                hookRangeTolerance = 0.15f,  // 更小的容差
                hookBaseScore = 20f,  // 平衡分
                hookStaminaCost = 10f,
                hookCooldown = 0.3f,
                uppercutIdealRange = 0.7f,  // 更近的距离
                uppercutRangeTolerance = 0.2f,
                uppercutBaseScore = 25f,  // 平衡分
                uppercutStaminaCost = 15f,
                uppercutCooldown = 0.4f,
                kickIdealRange = 1.0f,  // 踢击稍远一些
                kickRangeTolerance = 0.25f,
                kickBaseScore = 18f,  // 平衡分
                kickStaminaCost = 12f,
                kickCooldown = 0.35f,
                blockIdealRange = 1.0f,
                blockRangeTolerance = 0.3f,
                blockBaseScore = 5f,  // 平衡分
                blockStaminaCost = 5f,
                blockCooldown = 0.2f
            };
        }
        
        #endregion
        
        #region 预设方案枚举
        
        public enum PresetType
        {
            [LabelText("激进型")]
            Aggressive,
            [LabelText("保守型")]
            Defensive,
            [LabelText("平衡型")]
            Balanced
        }
        
        #endregion
        
        #region UI 字段
        
        [Title("ActionConfig 批量配置器", TitleAlignment = TitleAlignments.Centered, Bold = true)]
        [InfoBox("此工具用于批量配置所有 ActionConfigSO 的 AI 战术参数和资源消耗。选择预设方案后，点击'批量应用配置'即可一键配置所有动作。", InfoMessageType.Info)]
        [PropertySpace(10)]
        
        [Title("预设方案选择", TitleAlignment = TitleAlignments.Left, Bold = true)]
        [BoxGroup("预设方案选择", false)]
        [LabelText("预设方案")]
        [LabelWidth(120)]
        [EnumToggleButtons]
        [OnValueChanged("OnPresetChanged")]
        [InfoBox("选择预设方案后，下方表格会显示将应用的配置值预览", InfoMessageType.None)]
        [PropertyOrder(1)]
        [ShowInInspector]
        private PresetType selectedPreset = PresetType.Balanced;
        
        [BoxGroup("预设方案选择")]
        [ShowInInspector]
        [ReadOnly]
        [LabelText("当前预设说明")]
        [MultiLineProperty(3)]
        [PropertyOrder(2)]
        private string presetDescription => GetPresetDescription();
        
        [ShowInInspector]
        [ReadOnly]
        [LabelText("目标文件夹")]
        [PropertyOrder(2)]
        private string targetFolder = "Assets/Resources/Configs/1_ActionConfigs/NewPlayer";
        
        [Button("扫描 ActionConfig 资源", ButtonSizes.Large)]
        [PropertyOrder(3)]
        private void ScanActionConfigs()
        {
            ScanResources();
        }
        
        [Title("动作列表")]
        [TableList(ShowIndexLabels = true, AlwaysExpanded = true)]
        [PropertyOrder(10)]
        [ShowIf("@_actionConfigItems != null && _actionConfigItems.Count > 0")]
        private List<ActionConfigItem> _actionConfigItems = new List<ActionConfigItem>();
        
        [Title("批量操作")]
        [Button("批量应用配置", ButtonSizes.Large)]
        [PropertyOrder(20)]
        [EnableIf("@_actionConfigItems != null && _actionConfigItems.Count > 0")]
        private void ApplyBatchConfiguration()
        {
            if (_actionConfigItems == null || _actionConfigItems.Count == 0)
            {
                EditorUtility.DisplayDialog("错误", "请先扫描 ActionConfig 资源", "确定");
                return;
            }
            
            string presetName = selectedPreset == PresetType.Aggressive ? "激进型" : 
                                selectedPreset == PresetType.Defensive ? "保守型" : "平衡型";
            if (!EditorUtility.DisplayDialog("确认", $"确定要应用 '{presetName}' 预设方案到 {_actionConfigItems.Count} 个动作配置吗？", "确定", "取消"))
            {
                return;
            }
            
            ApplyConfiguration();
        }
        
        [Button("刷新列表", ButtonSizes.Medium)]
        [PropertyOrder(21)]
        private void RefreshList()
        {
            ScanResources();
        }
        
        #endregion
        
        #region 数据模型
        
        [System.Serializable]
        public class ActionConfigItem
        {
            [TableColumnWidth(200)]
            [PreviewField(55, ObjectFieldAlignment.Left)]
            [ReadOnly]
            public ActionConfigSO config;
            
            [TableColumnWidth(150)]
            [ReadOnly]
            [LabelText("动作名称")]
            public string actionName;
            
            [TableColumnWidth(100)]
            [ReadOnly]
            [LabelText("动作类型")]
            public string actionType;
            
            [TableColumnWidth(80)]
            [ReadOnly]
            [LabelText("IdealRange")]
            public float idealRange;
            
            [TableColumnWidth(80)]
            [ReadOnly]
            [LabelText("RangeTolerance")]
            public float rangeTolerance;
            
            [TableColumnWidth(80)]
            [ReadOnly]
            [LabelText("BaseScore")]
            public float baseScore;
            
            [TableColumnWidth(80)]
            [ReadOnly]
            [LabelText("StaminaCost")]
            public float staminaCost;
            
            [TableColumnWidth(80)]
            [ReadOnly]
            [LabelText("Cooldown")]
            public float cooldown;
            
            [TableColumnWidth(100)]
            [ReadOnly]
            [LabelText("将应用的值")]
            [MultiLineProperty(2)]
            public string previewValues;
        }
        
        #endregion
        
        #region 私有字段
        
        private ActionConfigPreset _currentPreset;
        
        #endregion
        
        #region 初始化
        
        protected override void OnEnable()
        {
            base.OnEnable();
            // 根据当前选择的预设类型初始化
            OnPresetChanged();
            ScanResources();
        }
        
        #endregion
        
        #region 预设方案选项
        
        private string GetPresetDescription()
        {
            switch (selectedPreset)
            {
                case PresetType.Aggressive:
                    return "高攻击倾向：\n- 攻击动作 BaseScore: 25-30\n- 防御动作 BaseScore: 3\n- 短冷却时间，高攻击频率\n- 适合主动进攻的 AI";
                case PresetType.Defensive:
                    return "高防御倾向：\n- 攻击动作 BaseScore: 15-18\n- 防御动作 BaseScore: 15\n- 长冷却时间，低攻击频率\n- 适合防守反击的 AI";
                case PresetType.Balanced:
                    return "平衡配置：\n- 攻击动作 BaseScore: 18-25\n- 防御动作 BaseScore: 5\n- 标准冷却时间\n- 适合通用 AI 行为";
                default:
                    return "";
            }
        }
        
        private void OnPresetChanged()
        {
            switch (selectedPreset)
            {
                case PresetType.Aggressive:
                    _currentPreset = GetAggressivePreset();
                    break;
                case PresetType.Defensive:
                    _currentPreset = GetDefensivePreset();
                    break;
                case PresetType.Balanced:
                    _currentPreset = GetBalancedPreset();
                    break;
            }
            
            // 更新预览值
            UpdatePreviewValues();
        }
        
        #endregion
        
        #region 资源扫描
        
        private void ScanResources()
        {
            _actionConfigItems.Clear();
            
            if (string.IsNullOrEmpty(targetFolder))
            {
                EditorUtility.DisplayDialog("错误", "目标文件夹路径为空", "确定");
                return;
            }
            
            // 查找所有 ActionConfigSO 资源
            string[] guids = AssetDatabase.FindAssets("t:ActionConfigSO", new[] { targetFolder });
            
            if (guids.Length == 0)
            {
                EditorUtility.DisplayDialog("提示", $"在文件夹 '{targetFolder}' 中未找到 ActionConfigSO 资源", "确定");
                return;
            }
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ActionConfigSO config = AssetDatabase.LoadAssetAtPath<ActionConfigSO>(path);
                
                if (config != null)
                {
                    var item = new ActionConfigItem
                    {
                        config = config,
                        actionName = config.name,
                        actionType = GetActionType(config),
                        idealRange = config.IdealRange,
                        rangeTolerance = config.RangeTolerance,
                        baseScore = config.BaseScore,
                        staminaCost = config.StaminaCost,
                        cooldown = config.CooldownDuration
                    };
                    
                    _actionConfigItems.Add(item);
                }
            }
            
            // 更新预览值
            UpdatePreviewValues();
            
            Debug.Log($"[ActionConfigBatchConfigurator] 扫描完成，找到 {_actionConfigItems.Count} 个 ActionConfigSO 资源");
        }
        
        #endregion
        
        #region 动作类型识别
        
        private string GetActionType(ActionConfigSO config)
        {
            string name = config.name.ToLower();
            
            if (config.IsMovement || name.Contains("move"))
            {
                return "移动";
            }
            else if (name.Contains("block"))
            {
                return "防御";
            }
            else if (name.Contains("uppercut"))
            {
                return "上勾拳";
            }
            else if (name.Contains("hook"))
            {
                return "勾拳";
            }
            else if (name.Contains("kick"))
            {
                return "踢击";
            }
            
            return "未知";
        }
        
        #endregion
        
        #region 预览值更新
        
        private void UpdatePreviewValues()
        {
            if (_actionConfigItems == null || _currentPreset == null)
            {
                return;
            }
            
            foreach (var item in _actionConfigItems)
            {
                var preset = GetPresetForActionType(item.actionType);
                if (preset.HasValue)
                {
                    var values = preset.Value;
                    item.previewValues = $"IdealRange: {values.idealRange}\n" +
                                        $"RangeTolerance: {values.rangeTolerance}\n" +
                                        $"BaseScore: {values.baseScore}\n" +
                                        $"StaminaCost: {values.staminaCost}\n" +
                                        $"Cooldown: {values.cooldown}";
                }
                else
                {
                    item.previewValues = "无预设值";
                }
            }
        }
        
        private (float idealRange, float rangeTolerance, float baseScore, float staminaCost, float cooldown)? GetPresetForActionType(string actionType)
        {
            if (_currentPreset == null)
            {
                return null;
            }
            
            switch (actionType)
            {
                case "移动":
                    return (0f, 0f, _currentPreset.movementBaseScore, 10f, 0.1f);
                case "勾拳":
                    return (_currentPreset.hookIdealRange, _currentPreset.hookRangeTolerance, 
                           _currentPreset.hookBaseScore, _currentPreset.hookStaminaCost, _currentPreset.hookCooldown);
                case "上勾拳":
                    return (_currentPreset.uppercutIdealRange, _currentPreset.uppercutRangeTolerance, 
                           _currentPreset.uppercutBaseScore, _currentPreset.uppercutStaminaCost, _currentPreset.uppercutCooldown);
                case "踢击":
                    return (_currentPreset.kickIdealRange, _currentPreset.kickRangeTolerance, 
                           _currentPreset.kickBaseScore, _currentPreset.kickStaminaCost, _currentPreset.kickCooldown);
                case "防御":
                    return (_currentPreset.blockIdealRange, _currentPreset.blockRangeTolerance, 
                           _currentPreset.blockBaseScore, _currentPreset.blockStaminaCost, _currentPreset.blockCooldown);
                default:
                    return null;
            }
        }
        
        #endregion
        
        #region 批量应用配置
        
        private void ApplyConfiguration()
        {
            if (_actionConfigItems == null || _actionConfigItems.Count == 0)
            {
                return;
            }
            
            int successCount = 0;
            int failCount = 0;
            
            foreach (var item in _actionConfigItems)
            {
                if (item.config == null)
                {
                    failCount++;
                    continue;
                }
                
                var preset = GetPresetForActionType(item.actionType);
                if (preset == null)
                {
                    Debug.LogWarning($"[ActionConfigBatchConfigurator] 无法为动作类型 '{item.actionType}' 找到预设值: {item.actionName}");
                    failCount++;
                    continue;
                }
                
                // 应用配置
                item.config.IdealRange = preset.Value.idealRange;
                item.config.RangeTolerance = preset.Value.rangeTolerance;
                item.config.BaseScore = preset.Value.baseScore;
                item.config.StaminaCost = preset.Value.staminaCost;
                item.config.CooldownDuration = preset.Value.cooldown;
                
                // 标记为已修改
                EditorUtility.SetDirty(item.config);
                
                successCount++;
            }
            
            // 保存所有资源
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            // 更新列表显示
            ScanResources();
            
            // 显示结果
            EditorUtility.DisplayDialog("完成", 
                $"配置应用完成！\n成功: {successCount} 个\n失败: {failCount} 个", 
                "确定");
            
            Debug.Log($"[ActionConfigBatchConfigurator] 批量配置完成 - 成功: {successCount}, 失败: {failCount}");
        }
        
        #endregion
    }
}
#endif

