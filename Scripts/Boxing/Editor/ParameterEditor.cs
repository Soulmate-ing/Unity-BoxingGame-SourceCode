#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Boxing.Character;
using Boxing.Feedback;
using Boxing.Physics;
using Boxing.Visualization;
using Boxing.Combat;
using Boxing.Data;
using Boxing.AI.Config;
using FIMSpace.FProceduralAnimation;

namespace Boxing.Editor
{
    /// <summary>
    /// 参数编辑器
    /// 
    /// 功能：统一管理和修改项目中所有可调参数
    /// - ScriptableObject 配置（ActionConfigSO、CharacterStatsConfigSO 等）
    /// - MonoBehaviour 组件参数（PlayerCharacterController、AICharacterController 等）
    /// - 脚本常量（通过配置覆盖系统实现）
    /// </summary>
    public class ParameterEditor : OdinEditorWindow
    {
        
        #region Menu Item

        [MenuItem("Tools/BoxingAI/参数编辑器")]
        private static void OpenWindow()
        {
            var window = GetWindow<ParameterEditor>("参数编辑器");
            window.minSize = new Vector2(ParameterEditorConstants.WINDOW_MIN_WIDTH, ParameterEditorConstants.WINDOW_MIN_HEIGHT);
            window.maxSize = new Vector2(ParameterEditorConstants.WINDOW_MAX_WIDTH, ParameterEditorConstants.WINDOW_MAX_HEIGHT);
            window.Show();
        }

        #endregion

        #region Window Info

        [Title("参数编辑器", TitleAlignment = TitleAlignments.Centered, Bold = true, HorizontalLine = true)]
        [PropertySpace(10)]

        #region Window Management Data

        [System.Serializable]
        private class WindowInfo
        {
            [TableColumnWidth(30)]
            [LabelText("显示")]
            public bool isVisible = true;
            
            [TableColumnWidth(200)]
            [LabelText("窗口名称")]
            [ReadOnly]
            public string windowName;
            
            [HideInInspector]
            public string windowId;
            
            [HideInInspector]
            public int order; // 用于排序，不显示在UI中

            public WindowInfo(string id, string name, int orderValue)
            {
                windowId = id;
                windowName = name;
                order = orderValue;
                isVisible = true;
            }
        }

        [HideInInspector]
        [SerializeField]
        private List<WindowInfo> m_WindowInfos = new List<WindowInfo>();
        
        [HideInInspector]
        [SerializeField]
        private List<WindowInfo> m_TempWindowList = new List<WindowInfo>(); // 临时列表，用于拖拽排序

        private void InitializeWindowInfos()
        {
            if (m_WindowInfos == null || m_WindowInfos.Count == 0)
            {
                m_WindowInfos = new List<WindowInfo>
                {
                    new WindowInfo(ParameterEditorConstants.WINDOW_ID_CHARACTER_CONTROLLER, ParameterEditorConstants.WINDOW_NAME_CHARACTER_CONTROLLER, ParameterEditorConstants.WINDOW_ORDER_CHARACTER_CONTROLLER),
                    new WindowInfo(ParameterEditorConstants.WINDOW_ID_PHYSICS_SYSTEM, ParameterEditorConstants.WINDOW_NAME_PHYSICS_SYSTEM, ParameterEditorConstants.WINDOW_ORDER_PHYSICS_SYSTEM),
                    new WindowInfo(ParameterEditorConstants.WINDOW_ID_FEEDBACK_SYSTEM, ParameterEditorConstants.WINDOW_NAME_FEEDBACK_SYSTEM, ParameterEditorConstants.WINDOW_ORDER_FEEDBACK_SYSTEM),
                    new WindowInfo(ParameterEditorConstants.WINDOW_ID_VISUALIZATION_SYSTEM, ParameterEditorConstants.WINDOW_NAME_VISUALIZATION_SYSTEM, ParameterEditorConstants.WINDOW_ORDER_VISUALIZATION_SYSTEM),
                    new WindowInfo(ParameterEditorConstants.WINDOW_ID_CONFIG_DATA, ParameterEditorConstants.WINDOW_NAME_CONFIG_DATA, ParameterEditorConstants.WINDOW_ORDER_CONFIG_DATA),
                    new WindowInfo(ParameterEditorConstants.WINDOW_ID_CONSTANT_CONFIG, ParameterEditorConstants.WINDOW_NAME_CONSTANT_CONFIG, ParameterEditorConstants.WINDOW_ORDER_CONSTANT_CONFIG)
                };
            }
        }

        private bool GetWindowVisible(string windowId)
        {
            var info = m_WindowInfos?.FirstOrDefault(w => w.windowId == windowId);
            return info?.isVisible ?? true;
        }

        private int GetWindowOrder(string windowId)
        {
            var info = m_WindowInfos?.FirstOrDefault(w => w.windowId == windowId);
            return info?.order ?? 100;
        }

        // 为每个主TabGroup创建序列化的order字段，用于动态PropertyOrder
        [HideInInspector]
        [SerializeField]
        private float m_CharacterControllerOrder = 100f;
        
        [HideInInspector]
        [SerializeField]
        private float m_PhysicsSystemOrder = 200f;
        
        [HideInInspector]
        [SerializeField]
        private float m_FeedbackSystemOrder = 300f;
        
        [HideInInspector]
        [SerializeField]
        private float m_VisualizationSystemOrder = 400f;
        
        [HideInInspector]
        [SerializeField]
        private float m_ConfigDataOrder = 500f;
        
        [HideInInspector]
        [SerializeField]
        private float m_ConstantConfigOrder = 600f;

        private void MoveWindowUp(string windowId)
        {
            var info = m_WindowInfos?.FirstOrDefault(w => w.windowId == windowId);
            if (info == null) return;

            var currentIndex = m_WindowInfos.IndexOf(info);
            if (currentIndex > 0)
            {
                var temp = m_WindowInfos[currentIndex - 1].order;
                m_WindowInfos[currentIndex - 1].order = info.order;
                info.order = temp;
                m_WindowInfos.Sort((a, b) => a.order.CompareTo(b.order));
                Repaint();
            }
        }

        private void MoveWindowDown(string windowId)
        {
            var info = m_WindowInfos?.FirstOrDefault(w => w.windowId == windowId);
            if (info == null) return;

            var currentIndex = m_WindowInfos.IndexOf(info);
            if (currentIndex < m_WindowInfos.Count - 1)
            {
                var temp = m_WindowInfos[currentIndex + 1].order;
                m_WindowInfos[currentIndex + 1].order = info.order;
                info.order = temp;
                m_WindowInfos.Sort((a, b) => a.order.CompareTo(b.order));
                Repaint();
            }
        }

        private void SelectAllWindows()
        {
            if (m_WindowInfos == null) return;
            foreach (var info in m_WindowInfos)
            {
                info.isVisible = true;
            }
            Repaint();
        }

        private void DeselectAllWindows()
        {
            if (m_WindowInfos == null) return;
            foreach (var info in m_WindowInfos)
            {
                info.isVisible = false;
            }
            Repaint();
        }

        private void ResetWindowOrder()
        {
            InitializeWindowInfos();
            Repaint();
        }

        #endregion

        #region Window Management UI

        [FoldoutGroup("窗口管理", Expanded = false)]
        [PropertyOrder(-95)]
        [PropertySpace(15)]
        [Title("窗口管理", TitleAlignment = TitleAlignments.Left, Bold = true, HorizontalLine = true)]
        
        [FoldoutGroup("窗口管理")]
        [TableList(ShowIndexLabels = false, IsReadOnly = false, AlwaysExpanded = true, NumberOfItemsPerPage = 20, DrawScrollView = true, MinScrollViewHeight = 200)]
        [ShowInInspector]
        [OnValueChanged("OnTempWindowListChanged")]
        private List<WindowInfo> TempWindowList
        {
            get
            {
                if (m_TempWindowList == null || m_TempWindowList.Count == 0)
                {
                    InitializeTempWindowList();
                }
                return m_TempWindowList;
            }
            set
            {
                m_TempWindowList = value;
            }
        }
        
        private void InitializeTempWindowList()
        {
            if (m_WindowInfos == null || m_WindowInfos.Count == 0)
            {
                InitializeWindowInfos();
            }
            
            // 从m_WindowInfos复制到临时列表，按order排序
            m_TempWindowList = m_WindowInfos.OrderBy(w => w.order).Select(w => new WindowInfo(w.windowId, w.windowName, w.order) { isVisible = w.isVisible }).ToList();
        }
        
        private void OnTempWindowListChanged()
        {
            // 当临时列表改变时（拖拽或修改显示状态），更新显示状态到原始列表
            if (m_TempWindowList != null && m_WindowInfos != null)
            {
                foreach (var tempInfo in m_TempWindowList)
                {
                    var originalInfo = m_WindowInfos.FirstOrDefault(w => w.windowId == tempInfo.windowId);
                    if (originalInfo != null)
                    {
                        originalInfo.isVisible = tempInfo.isVisible;
                    }
                }
            }
            Repaint();
        }

        [FoldoutGroup("窗口管理")]
        [PropertySpace(10)]
        [HorizontalGroup("窗口管理/操作按钮", Width = 0.25f)]
        [Button("全选", ButtonSizes.Small), GUIColor(0.3f, 0.9f, 0.5f)]
        private void SelectAllWindowsButton()
        {
            if (m_TempWindowList != null)
            {
                foreach (var info in m_TempWindowList)
                {
                    info.isVisible = true;
                }
                OnTempWindowListChanged();
            }
        }

        [HorizontalGroup("窗口管理/操作按钮", Width = 0.25f)]
        [Button("全不选", ButtonSizes.Small), GUIColor(1f, 0.5f, 0.5f)]
        private void DeselectAllWindowsButton()
        {
            if (m_TempWindowList != null)
            {
                foreach (var info in m_TempWindowList)
                {
                    info.isVisible = false;
                }
                OnTempWindowListChanged();
            }
        }

        [HorizontalGroup("窗口管理/操作按钮", Width = 0.25f)]
        [Button("重置", ButtonSizes.Small), GUIColor(0.7f, 0.7f, 0.7f)]
        private void ResetWindowOrderButton()
        {
            InitializeWindowInfos();
            InitializeTempWindowList();
            Repaint();
        }

        [HorizontalGroup("窗口管理/操作按钮", Width = 0.25f)]
        [Button("应用", ButtonSizes.Medium), GUIColor(0.3f, 0.8f, 1f)]
        [EnableIf("@TempWindowList != null && TempWindowList.Count > 0")]
        private void ApplyWindowOrder()
        {
            if (m_TempWindowList == null || m_TempWindowList.Count == 0) return;
            
            // 根据临时列表的顺序更新order值
            for (int i = 0; i < m_TempWindowList.Count; i++)
            {
                var tempInfo = m_TempWindowList[i];
                var originalInfo = m_WindowInfos.FirstOrDefault(w => w.windowId == tempInfo.windowId);
                if (originalInfo != null)
                {
                    float newOrder = (i + 1) * 100f; // 100, 200, 300...
                    originalInfo.order = (int)newOrder;
                    originalInfo.isVisible = tempInfo.isVisible;
                }
            }
            
            // 重新排序原始列表
            m_WindowInfos.Sort((a, b) => a.order.CompareTo(b.order));
            
            // 更新临时列表的order值以保持同步
            for (int i = 0; i < m_TempWindowList.Count; i++)
            {
                m_TempWindowList[i].order = (i + 1) * 100;
            }
            
            // 同步更新序列化的order字段
            UpdateSerializedOrderFields();
            
            // 强制刷新整个窗口
            Repaint();
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ParameterEditor] 窗口顺序已应用。当前顺序：{string.Join(", ", m_WindowInfos.Select(w => $"{w.windowName}({w.order})"))}");
        }
        
        /// <summary>
        /// 更新所有序列化的order字段
        /// </summary>
        private void UpdateSerializedOrderFields()
        {
            foreach (var info in m_WindowInfos)
            {
                float order = info.order;
                switch (info.windowId)
                {
                    case ParameterEditorConstants.WINDOW_ID_CHARACTER_CONTROLLER:
                        m_CharacterControllerOrder = order;
                        break;
                    case ParameterEditorConstants.WINDOW_ID_PHYSICS_SYSTEM:
                        m_PhysicsSystemOrder = order;
                        break;
                    case ParameterEditorConstants.WINDOW_ID_FEEDBACK_SYSTEM:
                        m_FeedbackSystemOrder = order;
                        break;
                    case ParameterEditorConstants.WINDOW_ID_VISUALIZATION_SYSTEM:
                        m_VisualizationSystemOrder = order;
                        break;
                    case ParameterEditorConstants.WINDOW_ID_CONFIG_DATA:
                        m_ConfigDataOrder = order;
                        break;
                    case ParameterEditorConstants.WINDOW_ID_CONSTANT_CONFIG:
                        m_ConstantConfigOrder = order;
                        break;
                }
            }
        }

        #endregion

        [HorizontalGroup("顶部工具栏", 0.33f)]
        [Button("刷新场景对象", ButtonSizes.Medium), GUIColor(0.2f, 0.7f, 1f)]
        [PropertyOrder(-100)]
        [Tooltip("自动查找场景中所有相关对象。编辑器会在打开时和获得焦点时自动刷新，也可以手动点击此按钮刷新。")]
        private void RefreshSceneObjects()
        {
            RefreshSceneObjectsInternal(true);
        }

        [HorizontalGroup("顶部工具栏", 0.33f)]
        [Button("自动查找并匹配", ButtonSizes.Medium), GUIColor(0.3f, 0.9f, 0.5f)]
        [PropertyOrder(-99)]
        [Tooltip("自动查找场景中所有相关对象，并自动匹配填充到对应的字段中。如果有多个对象，将选择第一个。")]
        private void AutoFindAndMatch()
        {
            // 先刷新场景对象
            RefreshSceneObjectsInternal(false);
            
            int matchedCount = 0;
            StringBuilder matchLog = new StringBuilder();
            matchLog.AppendLine("[ParameterEditor] 自动查找并匹配结果：");
            
            // 自动匹配玩家控制器
            if (m_PlayerControllers != null && m_PlayerControllers.Count > 0)
            {
                var firstPlayer = m_PlayerControllers.FirstOrDefault(p => p != null);
                if (firstPlayer != null && m_SelectedPlayerController == null)
                {
                    m_SelectedPlayerController = firstPlayer;
                    LoadPlayerControllerParameters(firstPlayer);
                    matchedCount++;
                    matchLog.AppendLine($"  ✓ 玩家控制器: {firstPlayer.name}");
                }
            }
            
            // 自动匹配AI控制器
            if (m_AIControllers != null && m_AIControllers.Count > 0)
            {
                var firstAI = m_AIControllers.FirstOrDefault(a => a != null);
                if (firstAI != null && m_SelectedAIController == null)
                {
                    m_SelectedAIController = firstAI;
                    LoadAIControllerParameters(firstAI);
                    matchedCount++;
                    matchLog.AppendLine($"  ✓ AI控制器: {firstAI.name}");
                }
            }
            
            // 自动匹配混合动画物理控制器
            if (m_HybridControllers != null && m_HybridControllers.Count > 0)
            {
                var firstHybrid = m_HybridControllers.FirstOrDefault(h => h != null);
                if (firstHybrid != null && m_SelectedHybridController == null)
                {
                    m_SelectedHybridController = firstHybrid;
                    LoadHybridControllerParameters(firstHybrid);
                    matchedCount++;
                    matchLog.AppendLine($"  ✓ 混合动画物理控制器: {firstHybrid.name}");
                }
            }
            
            // 自动匹配碰撞接收器
            if (m_CollisionReceivers != null && m_CollisionReceivers.Count > 0)
            {
                var firstReceiver = m_CollisionReceivers.FirstOrDefault(r => r != null);
                if (firstReceiver != null && m_SelectedCollisionReceiver == null)
                {
                    m_SelectedCollisionReceiver = firstReceiver;
                    LoadCollisionReceiverParameters(firstReceiver);
                    matchedCount++;
                    matchLog.AppendLine($"  ✓ 碰撞接收器: {firstReceiver.name}");
                }
            }
            
            // 自动匹配受击反馈系统
            if (m_HitReactionSystems != null && m_HitReactionSystems.Count > 0)
            {
                var firstHitReaction = m_HitReactionSystems.FirstOrDefault(h => h != null);
                if (firstHitReaction != null && m_SelectedHitReactionSystem == null)
                {
                    m_SelectedHitReactionSystem = firstHitReaction;
                    LoadHitReactionSystemParameters(firstHitReaction);
                    matchedCount++;
                    matchLog.AppendLine($"  ✓ 受击反馈系统: {firstHitReaction.name}");
                }
            }
            
            // 自动匹配时间操控系统
            if (m_TimeDilationSystems != null && m_TimeDilationSystems.Count > 0)
            {
                var firstTimeDilation = m_TimeDilationSystems.FirstOrDefault(t => t != null);
                if (firstTimeDilation != null && m_SelectedTimeDilationSystem == null)
                {
                    m_SelectedTimeDilationSystem = firstTimeDilation;
                    LoadTimeDilationSystemParameters(firstTimeDilation);
                    matchedCount++;
                    matchLog.AppendLine($"  ✓ 时间操控系统: {firstTimeDilation.name}");
                }
            }
            
            // 自动匹配受击闪光系统
            if (m_DamageFlashSystems != null && m_DamageFlashSystems.Count > 0)
            {
                var firstDamageFlash = m_DamageFlashSystems.FirstOrDefault(d => d != null);
                if (firstDamageFlash != null && m_SelectedDamageFlashSystem == null)
                {
                    m_SelectedDamageFlashSystem = firstDamageFlash;
                    LoadDamageFlashSystemParameters(firstDamageFlash);
                    matchedCount++;
                    matchLog.AppendLine($"  ✓ 受击闪光系统: {firstDamageFlash.name}");
                }
            }
            
            // 自动匹配可视化管理器
            if (m_VisualizationManagers != null && m_VisualizationManagers.Count > 0)
            {
                var firstVisualization = m_VisualizationManagers.FirstOrDefault(v => v != null);
                if (firstVisualization != null && m_SelectedVisualizationManager == null)
                {
                    m_SelectedVisualizationManager = firstVisualization;
                    LoadVisualizationManagerParameters(firstVisualization);
                    matchedCount++;
                    matchLog.AppendLine($"  ✓ 可视化管理器: {firstVisualization.name}");
                }
            }
            
            // 自动匹配ScriptableObject配置
            AutoMatchScriptableObjectConfigs(ref matchedCount, matchLog);
            
            matchLog.AppendLine($"\n总共匹配了 {matchedCount} 个对象/配置");
            
            if (matchedCount > 0)
            {
                Debug.Log(matchLog.ToString());
            }
            else
            {
                Debug.LogWarning("[ParameterEditor] 未找到任何可匹配的对象。请确保场景中有相应的组件。");
            }
            
            // 强制刷新界面
            Repaint();
        }

        [HorizontalGroup("顶部工具栏", 0.33f)]
        [Button("预设管理", ButtonSizes.Medium), GUIColor(0.8f, 0.6f, 0.3f)]
        [PropertyOrder(-97)]
        [Tooltip("导出或导入参数预设")]
        private void ShowPresetManagement()
        {
            m_ShowPresetManagement = !m_ShowPresetManagement;
        }

        [HorizontalGroup("顶部工具栏", 0.33f)]
        [Button("批量操作", ButtonSizes.Medium), GUIColor(0.9f, 0.7f, 0.4f)]
        [PropertyOrder(-97)]
        [Tooltip("批量修改相同类型的参数")]
        private void ShowBatchOperations()
        {
            m_ShowBatchOperations = !m_ShowBatchOperations;
        }

        [HideInInspector]
        [SerializeField]
        private bool m_ShowBatchOperations = false;

        [ShowIf("@m_ShowPresetManagement")]
        [BoxGroup("预设管理", false)]
        [PropertyOrder(-97)]
        [PropertySpace(10)]
        [Title("预设管理", TitleAlignment = TitleAlignments.Left, Bold = true, HorizontalLine = true)]
        [HorizontalGroup("预设管理/操作按钮")]
        [Button("导出预设", ButtonSizes.Medium), GUIColor(0.2f, 0.7f, 1f)]
        private void ExportPreset()
        {
            string path = EditorUtility.SaveFilePanel("导出参数预设", "Assets", "ParameterPreset", "json");
            if (string.IsNullOrEmpty(path)) return;

            var preset = new ParameterPreset
            {
                exportTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                playerController = m_SelectedPlayerController != null ? SerializePlayerController(m_SelectedPlayerController) : null,
                aiController = m_SelectedAIController != null ? SerializeAIController(m_SelectedAIController) : null,
                // 可以继续添加其他系统的序列化
            };

            string json = JsonUtility.ToJson(preset, true);
            System.IO.File.WriteAllText(path, json);
            Debug.Log($"[ParameterEditor] 预设已导出到: {path}");
        }

        [HorizontalGroup("预设管理/操作按钮")]
        [Button("导入预设", ButtonSizes.Medium), GUIColor(0.3f, 0.9f, 0.5f)]
        private void ImportPreset()
        {
            string path = EditorUtility.OpenFilePanel("导入参数预设", "Assets", "json");
            if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return;

            string json = System.IO.File.ReadAllText(path);
            var preset = JsonUtility.FromJson<ParameterPreset>(json);

            if (preset.playerController != null && m_SelectedPlayerController != null)
            {
                DeserializePlayerController(m_SelectedPlayerController, preset.playerController);
            }

            if (preset.aiController != null && m_SelectedAIController != null)
            {
                DeserializeAIController(m_SelectedAIController, preset.aiController);
            }

            Debug.Log($"[ParameterEditor] 预设已从导入: {path}");
        }

        [ShowIf("@m_ShowBatchOperations")]
        [BoxGroup("批量操作", false)]
        [PropertyOrder(-96)]
        [PropertySpace(10)]
        [Title("批量操作", TitleAlignment = TitleAlignments.Left, Bold = true, HorizontalLine = true)]
        [InfoBox("批量操作功能允许您同时修改场景中所有相同类型组件的参数。请谨慎使用！", InfoMessageType.Warning)]

        
        [FoldoutGroup("批量操作/玩家控制器")]
        [LabelText("批量修改玩家控制器"), LabelWidth(150)]
        [Button("批量应用角色属性配置", ButtonSizes.Medium), GUIColor(0.4f, 0.85f, 0.5f)]
        private void BatchApplyPlayerStatsConfig()
        {
            if (m_PlayerStatsConfig == null)
            {
                Debug.LogWarning("[ParameterEditor] 请先选择角色属性配置");
                return;
            }

            var controllers = SceneCache.GetPlayerControllers().ToList();
            int total = controllers.Count;
            int count = 0;
            
            try
            {
                for (int i = 0; i < total; i++)
                {
                    var controller = controllers[i];
                    float progress = (float)i / total;
                    EditorUtility.DisplayProgressBar("批量应用参数", $"正在处理: {controller.name} ({i + 1}/{total})", progress);
                    
                    try
                    {
                        Undo.RecordObject(controller, "Batch Apply Stats Config");
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_PLAYER_STATS_CONFIG, m_PlayerStatsConfig);
                        EditorUtility.SetDirty(controller);
                        count++;
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[ParameterEditor] 批量应用失败: {controller.name}, 错误: {ex.Message}");
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            
            Debug.Log($"[ParameterEditor] 已批量应用到 {count}/{total} 个玩家控制器");
        }

        [FoldoutGroup("批量操作/AI控制器")]
        [LabelText("批量修改AI控制器"), LabelWidth(150)]
        [Button("批量应用角色属性配置", ButtonSizes.Medium), GUIColor(0.3f, 0.6f, 1f)]
        private void BatchApplyAIStatsConfig()
        {
            if (m_AIStatsConfig == null)
            {
                Debug.LogWarning("[ParameterEditor] 请先选择角色属性配置");
                return;
            }

            var controllers = SceneCache.GetAIControllers().ToList();
            int total = controllers.Count;
            int count = 0;
            
            try
            {
                for (int i = 0; i < total; i++)
                {
                    var controller = controllers[i];
                    float progress = (float)i / total;
                    EditorUtility.DisplayProgressBar("批量应用参数", $"正在处理: {controller.name} ({i + 1}/{total})", progress);
                    
                    try
                    {
                        Undo.RecordObject(controller, "Batch Apply Stats Config");
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_STATS_CONFIG, m_AIStatsConfig);
                        EditorUtility.SetDirty(controller);
                        count++;
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[ParameterEditor] 批量应用失败: {controller.name}, 错误: {ex.Message}");
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            
            Debug.Log($"[ParameterEditor] 已批量应用到 {count}/{total} 个AI控制器");
        }

        [FoldoutGroup("批量操作/AI控制器")]
        [Button("批量应用AI性格参数", ButtonSizes.Medium), GUIColor(0.3f, 0.6f, 1f)]
        private void BatchApplyAIPersonality()
        {
            var controllers = SceneCache.GetAIControllers().ToList();
            int total = controllers.Count;
            int count = 0;
            
            try
            {
                for (int i = 0; i < total; i++)
                {
                    var controller = controllers[i];
                    float progress = (float)i / total;
                    EditorUtility.DisplayProgressBar("批量应用AI性格参数", $"正在处理: {controller.name} ({i + 1}/{total})", progress);
                    
                    try
                    {
                        Undo.RecordObject(controller, "Batch Apply AI Personality");
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_AGGRESSIVENESS, m_AIAggressiveness);
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_DEFENSIVENESS, m_AIDefensiveness);
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_MOBILITY, m_AIMobility);
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_COMBO_TENDENCY, m_AIComboTendency);
                        EditorUtility.SetDirty(controller);
                        count++;
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[ParameterEditor] 批量应用失败: {controller.name}, 错误: {ex.Message}");
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            
            Debug.Log($"[ParameterEditor] 已批量应用到 {count}/{total} 个AI控制器");
        }

        #endregion

        [PropertySpace(20)]

        #region Tab Groups

        [PropertyOrder(100)]
        [TabGroup("角色控制器", "玩家控制器", SdfIconType.Person, TextColor = "#4CAF50")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_CHARACTER_CONTROLLER)")]
        [LabelText("玩家控制器"), LabelWidth(80)]
        [ValueDropdown("@GetPlayerControllers", AppendNextDrawer = true, DisableListAddButtonBehaviour = true, HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnPlayerControllerSelected")]
        [GUIColor(0.5f, 0.9f, 0.6f)]
        [SerializeField]
        private PlayerCharacterController m_SelectedPlayerController;

        [TabGroup("角色控制器", "玩家控制器")]
        [ShowIf("@m_SelectedPlayerController != null")]
        [PropertySpace(25)]
        [FoldoutGroup("参数编辑", Expanded = true)]
        
        [TabGroup("角色控制器", "玩家控制器")]
        [ShowIf("@m_SelectedPlayerController != null")]
        [FoldoutGroup("参数编辑")]
        [BoxGroup("参数编辑/角色配置", true, true)]
        [LabelText("角色属性配置"), LabelWidth(140)]
        [Tooltip("角色属性配置（ScriptableObject），包含生命值、体力、攻击力、防御力等基础属性")]
        [OnValueChanged("OnPlayerStatsConfigChanged")]
        [SerializeField]
        private CharacterStatsConfigSO m_PlayerStatsConfig;

        [TabGroup("角色控制器", "玩家控制器")]
        [ShowIf("@m_SelectedPlayerController != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/物理与动画", true, true)]
        [LabelText("混合动画物理控制器"), LabelWidth(140)]
        [Tooltip("混合动画物理控制器（必须在角色 GameObject 上添加），负责动画和物理的混合")]
        [ReadOnly]
        [SerializeField]
        private HybridAnimationPhysicsController m_PlayerHybridController;

        [TabGroup("角色控制器", "玩家控制器")]
        [ShowIf("@m_SelectedPlayerController != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/AI自驱动配置", true, true)]
        [LabelText("启用AI自驱动"), LabelWidth(140)]
        [Tooltip("是否启用 AI 自驱动（教练模式）。启用后，角色会自动执行 AI 决策，玩家可以通过按键或语音指令干预")]
        [OnValueChanged("OnPlayerAutoPilotChanged")]
        [SerializeField]
        private bool m_PlayerEnableAutoPilot = true;

        [TabGroup("角色控制器", "玩家控制器")]
        [ShowIf("@m_SelectedPlayerController != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/AI自驱动配置", true, true)]
        [LabelText("AI距离配置"), LabelWidth(140)]
        [Tooltip("AI 距离配置（可选，如果不设置则使用默认值）。用于统一管理距离参数和移动评分系数")]
        [OnValueChanged("OnPlayerAIBehaviorConfigChanged")]
        [SerializeField]
        private AIBehaviorConfigSO m_PlayerAIBehaviorConfig;

        [TabGroup("角色控制器", "玩家控制器")]
        [ShowIf("@m_SelectedPlayerController != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/调试", true, true)]
        [LabelText("启用调试日志"), LabelWidth(140)]
        [Tooltip("是否启用调试日志，用于输出详细的运行信息")]
        [OnValueChanged("OnPlayerDebugLogChanged")]
        [SerializeField]
        private bool m_PlayerEnableDebugLog = true;

        [TabGroup("角色控制器", "玩家控制器")]
        [ShowIf("@m_SelectedPlayerController != null")]
        [PropertySpace(20)]
        [Button("保存修改", ButtonSizes.Medium), GUIColor(0.4f, 0.85f, 0.5f)]
        private void SavePlayerControllerChanges()
        {
            if (m_SelectedPlayerController == null) return;
            var controller = m_SelectedPlayerController;
            if (controller == null) return;

            Undo.RecordObject(controller, "Modify Player Controller Parameters");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[ParameterEditor] 玩家控制器参数已保存");
        }

        [TabGroup("角色控制器", "AI控制器", SdfIconType.Robot, TextColor = "#2196F3")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_CHARACTER_CONTROLLER)")]
        [LabelText("AI控制器"), LabelWidth(80)]
        [ValueDropdown("@GetAIControllers", AppendNextDrawer = true, DisableListAddButtonBehaviour = true, HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnAIControllerSelected")]
        [GUIColor(0.5f, 0.7f, 1f)]
        [SerializeField]
        private AICharacterController m_SelectedAIController;

        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [PropertySpace(25)]
        [FoldoutGroup("参数编辑", Expanded = true)]
        
        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [FoldoutGroup("参数编辑")]
        [BoxGroup("参数编辑/角色配置", true, true)]
        [LabelText("角色属性配置"), LabelWidth(140)]
        [Tooltip("角色属性配置（ScriptableObject），包含生命值、体力、攻击力、防御力等基础属性")]
        [OnValueChanged("OnAIStatsConfigChanged")]
        [SerializeField]
        private CharacterStatsConfigSO m_AIStatsConfig;

        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/AI性格参数", true, true)]
        [LabelText("攻击倾向"), LabelWidth(140)]
        [Tooltip("攻击倾向（0.0-1.0，越高越激进，喜欢主动攻击），影响 AI 决策时攻击动作的权重")]
        [Range(0f, 1f)]
        [OnValueChanged("OnAIAggressivenessChanged")]
        [SerializeField]
        private float m_AIAggressiveness = 0.7f;

        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/AI性格参数", true, true)]
        [LabelText("防御倾向"), LabelWidth(140)]
        [Tooltip("防御倾向（0.0-1.0，越高越保守，喜欢防御），影响 AI 决策时防御动作的权重")]
        [Range(0f, 1f)]
        [OnValueChanged("OnAIDefensivenessChanged")]
        [SerializeField]
        private float m_AIDefensiveness = 0.3f;

        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/AI性格参数", true, true)]
        [LabelText("移动倾向"), LabelWidth(140)]
        [Tooltip("移动倾向（0.0-1.0，越高越喜欢移动和调整位置），影响 AI 决策时移动动作的权重")]
        [Range(0f, 1f)]
        [OnValueChanged("OnAIMobilityChanged")]
        [SerializeField]
        private float m_AIMobility = 0.4f;

        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/AI性格参数", true, true)]
        [LabelText("连击倾向"), LabelWidth(140)]
        [Tooltip("连击倾向（0.0-1.0，越高越喜欢连续攻击），影响 AI 决策时连续攻击的倾向")]
        [Range(0f, 1f)]
        [OnValueChanged("OnAIComboTendencyChanged")]
        [SerializeField]
        private float m_AIComboTendency = 0.4f;

        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/AI距离配置", true, true)]
        [LabelText("AI距离配置"), LabelWidth(140)]
        [Tooltip("AI 距离配置（可选，如果不设置则使用默认值）。用于统一管理距离参数和移动评分系数")]
        [OnValueChanged("OnAIBehaviorConfigChanged")]
        [SerializeField]
        private AIBehaviorConfigSO m_AIBehaviorConfig;

        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/调试", true, true)]
        [LabelText("启用调试日志"), LabelWidth(140)]
        [Tooltip("是否启用调试日志，用于输出详细的运行信息")]
        [OnValueChanged("OnAIDebugLogChanged")]
        [SerializeField]
        private bool m_AIEnableDebugLog = true;

        [TabGroup("角色控制器", "AI控制器")]
        [ShowIf("@m_SelectedAIController != null")]
        [PropertySpace(20)]
        [Button("保存修改", ButtonSizes.Medium), GUIColor(0.3f, 0.6f, 1f)]
        private void SaveAIControllerChanges()
        {
            if (m_SelectedAIController == null) return;
            var controller = m_SelectedAIController;
            if (controller == null) return;

            Undo.RecordObject(controller, "Modify AI Controller Parameters");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[ParameterEditor] AI控制器参数已保存");
        }

        [TabGroup("物理系统", "混合动画物理", SdfIconType.Cpu, TextColor = "#00BCD4")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_PHYSICS_SYSTEM)")]
        [LabelText("混合动画物理控制器"), LabelWidth(120)]
        [ValueDropdown("@GetHybridControllers", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnHybridControllerSelected")]
        [GUIColor(0.4f, 0.85f, 0.95f)]
        [SerializeField]
        private HybridAnimationPhysicsController m_SelectedHybridController;

        [TabGroup("物理系统", "混合动画物理")]
        [ShowIf("@m_SelectedHybridController != null")]
        [PropertySpace(25)]
        [FoldoutGroup("参数编辑", Expanded = true)]
        
        [TabGroup("物理系统", "混合动画物理")]
        [ShowIf("@m_SelectedHybridController != null")]
        [FoldoutGroup("参数编辑")]
        [BoxGroup("参数编辑/Ragdoll组件", true, true)]
        [LabelText("Ragdoll Animator 2"), LabelWidth(180)]
        [Tooltip("Ragdoll Animator 2 组件引用（必须在角色 Prefab 上添加），负责物理驱动")]
        [ReadOnly]
        [SerializeField]
        private RagdollAnimator2 m_HybridRagdoll;

        [TabGroup("物理系统", "混合动画物理")]
        [ShowIf("@m_SelectedHybridController != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/移动系统", true, true)]
        [LabelText("目标对手"), LabelWidth(180)]
        [Tooltip("目标对手 Transform（用于战术移动时的朝向计算，可选）")]
        [OnValueChanged("OnHybridTargetOpponentChanged")]
        [SerializeField]
        private Transform m_HybridTargetOpponent;

        [TabGroup("物理系统", "混合动画物理")]
        [ShowIf("@m_SelectedHybridController != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/调试", true, true)]
        [LabelText("启用调试日志"), LabelWidth(180)]
        [Tooltip("是否启用调试日志，用于输出详细的运行信息")]
        [OnValueChanged("OnHybridDebugLogChanged")]
        [SerializeField]
        private bool m_HybridEnableDebugLog = true;

        [TabGroup("物理系统", "混合动画物理")]
        [ShowIf("@m_SelectedHybridController != null")]
        [PropertySpace(20)]
        [Button("保存修改", ButtonSizes.Medium), GUIColor(0.3f, 0.75f, 0.9f)]
        private void SaveHybridControllerChanges()
        {
            if (m_SelectedHybridController == null) return;
            var controller = m_SelectedHybridController;
            if (controller == null) return;

            Undo.RecordObject(controller, "Modify Hybrid Controller Parameters");
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[ParameterEditor] 混合动画物理控制器参数已保存");
        }

        [PropertyOrder(200)]
        [TabGroup("物理系统", "碰撞接收器", SdfIconType.Cpu, TextColor = "#00BCD4")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_PHYSICS_SYSTEM)")]
        [LabelText("碰撞接收器"), LabelWidth(80)]
        [ValueDropdown("@GetCollisionReceivers", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnCollisionReceiverSelected")]
        [GUIColor(0.4f, 0.85f, 0.95f)]
        [SerializeField]
        private RagdollCollisionReceiver m_SelectedCollisionReceiver;

        [TabGroup("物理系统", "碰撞接收器")]
        [ShowIf("@m_SelectedCollisionReceiver != null")]
        [PropertySpace(25)]
        [FoldoutGroup("参数编辑", Expanded = true)]
        
        [TabGroup("物理系统", "碰撞接收器")]
        [ShowIf("@m_SelectedCollisionReceiver != null")]
        [FoldoutGroup("参数编辑")]
        [BoxGroup("参数编辑/配置", true, true)]
        [LabelText("碰撞评估配置"), LabelWidth(180)]
        [Tooltip("碰撞评估配置（包含阈值和转换系数），用于计算伤害和硬直")]
        [OnValueChanged("OnCollisionEvaluatorConfigChanged")]
        [SerializeField]
        private DynamicCollisionEvaluatorConfigSO m_CollisionEvaluatorConfig;

        [TabGroup("物理系统", "碰撞接收器")]
        [ShowIf("@m_SelectedCollisionReceiver != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/调试", true, true)]
        [LabelText("启用调试日志"), LabelWidth(180)]
        [Tooltip("是否启用调试日志，用于输出详细的碰撞和伤害信息")]
        [OnValueChanged("OnCollisionReceiverDebugLogChanged")]
        [SerializeField]
        private bool m_CollisionReceiverEnableDebugLog = true;

        [TabGroup("物理系统", "碰撞接收器")]
        [ShowIf("@m_SelectedCollisionReceiver != null")]
        [PropertySpace(20)]
        [Button("保存修改", ButtonSizes.Medium), GUIColor(0.3f, 0.75f, 0.9f)]
        private void SaveCollisionReceiverChanges()
        {
            if (m_SelectedCollisionReceiver == null) return;
            var receiver = m_SelectedCollisionReceiver;
            if (receiver == null) return;

            Undo.RecordObject(receiver, "Modify Collision Receiver Parameters");
            EditorUtility.SetDirty(receiver);
            AssetDatabase.SaveAssets();
            Debug.Log("[ParameterEditor] 碰撞接收器参数已保存");
        }

        [PropertyOrder(300)]
        [TabGroup("反馈系统", "受击反馈", SdfIconType.Heart, TextColor = "#FF5722")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_FEEDBACK_SYSTEM)")]
        [LabelText("受击反馈系统"), LabelWidth(80)]
        [ValueDropdown("@GetHitReactionSystems", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnHitReactionSystemSelected")]
        [GUIColor(1f, 0.6f, 0.5f)]
        [SerializeField]
        private HitReactionFeedbackSystem m_SelectedHitReactionSystem;

        [TabGroup("反馈系统", "受击反馈")]
        [ShowIf("@m_SelectedHitReactionSystem != null")]
        [PropertySpace(25)]
        [FoldoutGroup("参数编辑", Expanded = true)]
        
        [TabGroup("反馈系统", "受击反馈")]
        [ShowIf("@m_SelectedHitReactionSystem != null")]
        [FoldoutGroup("参数编辑")]
        [BoxGroup("参数编辑/卸力参数", true, true)]
        [LabelText("最小冲量阈值"), LabelWidth(180)]
        [Tooltip("最小冲量阈值：低于此值的冲量不施加物理反馈")]
        [OnValueChanged("OnHitReactionForceThresholdChanged")]
        [SerializeField]
        private float m_HitReactionForceThreshold = 10.0f;

        [TabGroup("反馈系统", "受击反馈")]
        [ShowIf("@m_SelectedHitReactionSystem != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/卸力参数", true, true)]
        [LabelText("卸力持续时间"), LabelWidth(180)]
        [Tooltip("卸力持续时间（秒）：身体变软的时间")]
        [OnValueChanged("OnHitReactionRelaxDurationChanged")]
        [SerializeField]
        private float m_HitReactionRelaxDuration = 0.1f;

        [TabGroup("反馈系统", "受击反馈")]
        [ShowIf("@m_SelectedHitReactionSystem != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/卸力参数", true, true)]
        [LabelText("回弹时间"), LabelWidth(180)]
        [Tooltip("回弹时间（秒）：肌肉紧绷复原的时间")]
        [OnValueChanged("OnHitReactionRecoverDurationChanged")]
        [SerializeField]
        private float m_HitReactionRecoverDuration = 0.25f;

        [TabGroup("反馈系统", "受击反馈")]
        [ShowIf("@m_SelectedHitReactionSystem != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/调试", true, true)]
        [LabelText("启用调试日志"), LabelWidth(180)]
        [Tooltip("是否启用调试日志，用于输出详细的受击反馈信息")]
        [OnValueChanged("OnHitReactionDebugLogChanged")]
        [SerializeField]
        private bool m_HitReactionEnableDebugLog = true;

        [TabGroup("反馈系统", "受击反馈")]
        [ShowIf("@m_SelectedHitReactionSystem != null")]
        [PropertySpace(20)]
        [Button("保存修改", ButtonSizes.Medium), GUIColor(1f, 0.5f, 0.4f)]
        private void SaveHitReactionSystemChanges()
        {
            if (m_SelectedHitReactionSystem == null) return;
            var system = m_SelectedHitReactionSystem;
            if (system == null) return;

            Undo.RecordObject(system, "Modify Hit Reaction System Parameters");
            EditorUtility.SetDirty(system);
            AssetDatabase.SaveAssets();
            Debug.Log("[ParameterEditor] 受击反馈系统参数已保存");
        }

        [TabGroup("反馈系统", "时间操控", SdfIconType.Heart, TextColor = "#FF5722")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_FEEDBACK_SYSTEM)")]
        [LabelText("时间操控系统"), LabelWidth(80)]
        [ValueDropdown("@GetTimeDilationSystems", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnTimeDilationSystemSelected")]
        [GUIColor(1f, 0.6f, 0.5f)]
        [SerializeField]
        private TimeDilationSystem m_SelectedTimeDilationSystem;

        [TabGroup("反馈系统", "时间操控")]
        [ShowIf("@m_SelectedTimeDilationSystem != null")]
        [PropertySpace(25)]
        [FoldoutGroup("参数编辑", Expanded = true)]
        
        [TabGroup("反馈系统", "时间操控")]
        [ShowIf("@m_SelectedTimeDilationSystem != null")]
        [FoldoutGroup("参数编辑")]
        [BoxGroup("参数编辑/动态顿帧配置", true, true)]
        [LabelText("伤害敏感度"), LabelWidth(180)]
        [Tooltip("伤害敏感度：每 1 点伤害转换多少秒顿帧 (推荐 0.005 ~ 0.01)")]
        [Range(0.001f, 0.05f)]
        [OnValueChanged("OnTimeDilationDamageSensitivityChanged")]
        [SerializeField]
        private float m_TimeDilationDamageSensitivity = 0.01f;

        [TabGroup("反馈系统", "时间操控")]
        [ShowIf("@m_SelectedTimeDilationSystem != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/动态顿帧配置", true, true)]
        [LabelText("顿帧上限"), LabelWidth(180)]
        [Tooltip("顿帧上限：防止伤害过高导致卡死 (推荐 0.2秒)")]
        [Range(0.05f, 1.0f)]
        [OnValueChanged("OnTimeDilationMaxHitStopChanged")]
        [SerializeField]
        private float m_TimeDilationMaxHitStop = 0.2f;

        [TabGroup("反馈系统", "时间操控")]
        [ShowIf("@m_SelectedTimeDilationSystem != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/动态顿帧配置", true, true)]
        [LabelText("顿帧下限"), LabelWidth(180)]
        [Tooltip("顿帧下限：低于此时间的计算结果将忽略 (推荐 0.02秒)")]
        [Range(0.01f, 0.1f)]
        [OnValueChanged("OnTimeDilationMinHitStopChanged")]
        [SerializeField]
        private float m_TimeDilationMinHitStop = 0.02f;

        [TabGroup("反馈系统", "时间操控")]
        [ShowIf("@m_SelectedTimeDilationSystem != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/动态顿帧配置", true, true)]
        [LabelText("最小物理阈值"), LabelWidth(180)]
        [Tooltip("最小物理阈值：冲量小于此值完全不计算顿帧")]
        [Range(0f, 20f)]
        [OnValueChanged("OnTimeDilationMinImpulseThresholdChanged")]
        [SerializeField]
        private float m_TimeDilationMinImpulseThreshold = 5.0f;

        [TabGroup("反馈系统", "时间操控")]
        [ShowIf("@m_SelectedTimeDilationSystem != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/调试", true, true)]
        [LabelText("启用调试日志"), LabelWidth(180)]
        [Tooltip("是否启用调试日志，用于输出详细的顿帧信息")]
        [OnValueChanged("OnTimeDilationDebugLogChanged")]
        [SerializeField]
        private bool m_TimeDilationEnableDebugLog = false;

        [TabGroup("反馈系统", "时间操控")]
        [ShowIf("@m_SelectedTimeDilationSystem != null")]
        [PropertySpace(20)]
        [Button("保存修改", ButtonSizes.Medium), GUIColor(1f, 0.5f, 0.4f)]
        private void SaveTimeDilationSystemChanges()
        {
            if (m_SelectedTimeDilationSystem == null) return;
            var system = m_SelectedTimeDilationSystem;
            if (system == null) return;

            Undo.RecordObject(system, "Modify Time Dilation System Parameters");
            EditorUtility.SetDirty(system);
            AssetDatabase.SaveAssets();
            Debug.Log("[ParameterEditor] 时间操控系统参数已保存");
        }

        [TabGroup("反馈系统", "受击闪光", SdfIconType.Heart, TextColor = "#FF5722")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_FEEDBACK_SYSTEM)")]
        [LabelText("受击闪光系统"), LabelWidth(80)]
        [ValueDropdown("@GetDamageFlashSystems", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnDamageFlashSystemSelected")]
        [GUIColor(1f, 0.6f, 0.5f)]
        [SerializeField]
        private DamageFlashSystem m_SelectedDamageFlashSystem;

        [TabGroup("反馈系统", "受击闪光")]
        [ShowIf("@m_SelectedDamageFlashSystem != null")]
        [PropertySpace(25)]
        [FoldoutGroup("参数编辑", Expanded = true)]
        
        [TabGroup("反馈系统", "受击闪光")]
        [ShowIf("@m_SelectedDamageFlashSystem != null")]
        [FoldoutGroup("参数编辑")]
        [BoxGroup("参数编辑/闪光配置", true, true)]
        [LabelText("闪光颜色"), LabelWidth(180)]
        [Tooltip("闪光颜色（建议使用 HDR 颜色以获得更强的发光效果）")]
        [ColorUsage(false, true)]
        [OnValueChanged("OnDamageFlashColorChanged")]
        [SerializeField]
        private Color m_DamageFlashColor = new Color(1f, 0.2f, 0.2f, 3f);

        [TabGroup("反馈系统", "受击闪光")]
        [ShowIf("@m_SelectedDamageFlashSystem != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/闪光配置", true, true)]
        [LabelText("闪光持续时间"), LabelWidth(180)]
        [Tooltip("闪光持续时间（秒）")]
        [Range(0.01f, 1.0f)]
        [OnValueChanged("OnDamageFlashDurationChanged")]
        [SerializeField]
        private float m_DamageFlashDuration = 0.15f;

        [TabGroup("反馈系统", "受击闪光")]
        [ShowIf("@m_SelectedDamageFlashSystem != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/闪光配置", true, true)]
        [LabelText("最小伤害阈值"), LabelWidth(180)]
        [Tooltip("最小伤害阈值：太小的伤害不闪光")]
        [Range(0f, 10f)]
        [OnValueChanged("OnDamageFlashMinDamageThresholdChanged")]
        [SerializeField]
        private float m_DamageFlashMinDamageThreshold = 1.0f;

        [TabGroup("反馈系统", "受击闪光")]
        [ShowIf("@m_SelectedDamageFlashSystem != null")]
        [PropertySpace(8)]
        [BoxGroup("参数编辑/调试", true, true)]
        [LabelText("启用调试日志"), LabelWidth(180)]
        [Tooltip("是否启用调试日志，用于输出详细的闪光信息")]
        [OnValueChanged("OnDamageFlashDebugLogChanged")]
        [SerializeField]
        private bool m_DamageFlashEnableDebugLog = false;

        [TabGroup("反馈系统", "受击闪光")]
        [ShowIf("@m_SelectedDamageFlashSystem != null")]
        [PropertySpace(20)]
        [Button("保存修改", ButtonSizes.Medium), GUIColor(1f, 0.5f, 0.4f)]
        private void SaveDamageFlashSystemChanges()
        {
            if (m_SelectedDamageFlashSystem == null) return;
            var system = m_SelectedDamageFlashSystem;
            if (system == null) return;

            Undo.RecordObject(system, "Modify Damage Flash System Parameters");
            EditorUtility.SetDirty(system);
            AssetDatabase.SaveAssets();
            Debug.Log("[ParameterEditor] 受击闪光系统参数已保存");
        }

        [PropertyOrder(400)]
        [TabGroup("可视化系统", "Gizmos可视化", SdfIconType.Eye, TextColor = "#9C27B0")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_VISUALIZATION_SYSTEM)")]
        [LabelText("可视化管理器"), LabelWidth(80)]
        [ValueDropdown("@GetVisualizationManagers", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnVisualizationManagerSelected")]
        [GUIColor(0.85f, 0.6f, 1f)]
        [SerializeField]
        private GizmosVisualizationManager m_SelectedVisualizationManager;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(25)]
        [FoldoutGroup("参数编辑", Expanded = true)]
        
        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [FoldoutGroup("参数编辑")]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("启用所有可视化"), LabelWidth(180)]
        [Tooltip("是否启用所有可视化")]
        [OnValueChanged("OnVisualizationEnableAllChanged")]
        [SerializeField]
        private bool m_VisualizationEnableAll = true;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("显示移动目标点"), LabelWidth(180)]
        [Tooltip("显示移动目标点")]
        [OnValueChanged("OnVisualizationShowMoveTargetsChanged")]
        [SerializeField]
        private bool m_VisualizationShowMoveTargets = true;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("显示移动路径"), LabelWidth(180)]
        [Tooltip("显示移动路径")]
        [OnValueChanged("OnVisualizationShowMovePathsChanged")]
        [SerializeField]
        private bool m_VisualizationShowMovePaths = true;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("显示移动区域"), LabelWidth(180)]
        [Tooltip("显示移动区域（矩形）")]
        [OnValueChanged("OnVisualizationShowMovementRegionsChanged")]
        [SerializeField]
        private bool m_VisualizationShowMovementRegions = true;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("显示攻击范围"), LabelWidth(180)]
        [Tooltip("显示攻击范围")]
        [OnValueChanged("OnVisualizationShowAttackRangesChanged")]
        [SerializeField]
        private bool m_VisualizationShowAttackRanges = true;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("显示感知范围"), LabelWidth(180)]
        [Tooltip("显示感知范围")]
        [OnValueChanged("OnVisualizationShowSensorRangesChanged")]
        [SerializeField]
        private bool m_VisualizationShowSensorRanges = false;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("显示墙壁检测射线"), LabelWidth(180)]
        [Tooltip("显示墙壁检测射线")]
        [OnValueChanged("OnVisualizationShowWallRaysChanged")]
        [SerializeField]
        private bool m_VisualizationShowWallRays = true;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("显示对手距离线"), LabelWidth(180)]
        [Tooltip("显示对手距离线")]
        [OnValueChanged("OnVisualizationShowOpponentLinesChanged")]
        [SerializeField]
        private bool m_VisualizationShowOpponentLines = true;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(3)]
        [BoxGroup("参数编辑/可视化开关", true, true)]
        [LabelText("显示AI决策信息"), LabelWidth(180)]
        [Tooltip("显示AI决策信息")]
        [OnValueChanged("OnVisualizationShowAIDecisionInfoChanged")]
        [SerializeField]
        private bool m_VisualizationShowAIDecisionInfo = false;

        [TabGroup("可视化系统", "Gizmos可视化")]
        [ShowIf("@m_SelectedVisualizationManager != null")]
        [PropertySpace(20)]
        [Button("保存修改", ButtonSizes.Medium), GUIColor(0.75f, 0.5f, 1f)]
        private void SaveVisualizationManagerChanges()
        {
            if (m_SelectedVisualizationManager == null) return;
            var manager = m_SelectedVisualizationManager;
            if (manager == null) return;

            Undo.RecordObject(manager, "Modify Visualization Manager Parameters");
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
            Debug.Log("[ParameterEditor] 可视化管理器参数已保存");
        }

        [PropertyOrder(500)]
        [TabGroup("配置数据", "动作配置", SdfIconType.FileEarmark, TextColor = "#FF9800")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_CONFIG_DATA)")]
        [LabelText("动作配置"), LabelWidth(80)]
        [ValueDropdown("@GetActionConfigs", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnActionConfigSelected")]
        [GUIColor(1f, 0.8f, 0.5f)]
        [SerializeField]
        private ActionConfigSO m_SelectedActionConfig;

        [TabGroup("配置数据", "动作配置")]
        [ShowIf("@m_SelectedActionConfig != null")]
        [FoldoutGroup("参数编辑")]
        [PropertySpace(25)]
        [ShowInInspector]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true, DrawHeader = false)]
        [OnInspectorGUI("@OnConfigInspectorGUI(m_SelectedActionConfig)", false)]
        private ActionConfigSO ActionConfigEditor
        {
            get => m_SelectedActionConfig;
            set
            {
                if (m_SelectedActionConfig != value)
                {
                    m_SelectedActionConfig = value;
                    OnActionConfigChanged();
                }
            }
        }
        
        // 通用的Config InspectorGUI方法
        private void OnConfigInspectorGUI<T>(T config) where T : ScriptableObject
        {
            if (config != null)
            {
                EditorUtility.SetDirty(config);
            }
        }

        [TabGroup("配置数据", "角色属性配置", SdfIconType.FileEarmark, TextColor = "#FF9800")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_CONFIG_DATA)")]
        [LabelText("角色属性配置"), LabelWidth(80)]
        [ValueDropdown("@GetCharacterStatsConfigs", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnCharacterStatsConfigSelected")]
        [GUIColor(1f, 0.8f, 0.5f)]
        [SerializeField]
        private CharacterStatsConfigSO m_SelectedCharacterStatsConfig;

        [TabGroup("配置数据", "角色属性配置")]
        [ShowIf("@m_SelectedCharacterStatsConfig != null")]
        [FoldoutGroup("参数编辑")]
        [PropertySpace(25)]
        [ShowInInspector]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true, DrawHeader = false)]
        [OnInspectorGUI("@OnConfigInspectorGUI(m_SelectedCharacterStatsConfig)", false)]
        private CharacterStatsConfigSO CharacterStatsConfigEditor
        {
            get => m_SelectedCharacterStatsConfig;
            set
            {
                if (m_SelectedCharacterStatsConfig != value)
                {
                    m_SelectedCharacterStatsConfig = value;
                    OnCharacterStatsConfigChanged();
                }
            }
        }

        [TabGroup("配置数据", "AI距离配置", SdfIconType.FileEarmark, TextColor = "#FF9800")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_CONFIG_DATA)")]
        [LabelText("AI距离配置"), LabelWidth(80)]
        [ValueDropdown("@GetAIBehaviorConfigs", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnAIBehaviorConfigSelected")]
        [GUIColor(1f, 0.8f, 0.5f)]
        [SerializeField]
        private AIBehaviorConfigSO m_SelectedAIBehaviorConfig;

        [TabGroup("配置数据", "AI距离配置")]
        [ShowIf("@m_SelectedAIBehaviorConfig != null")]
        [FoldoutGroup("参数编辑")]
        [PropertySpace(25)]
        [ShowInInspector]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true, DrawHeader = false)]
        [OnInspectorGUI("@OnConfigInspectorGUI(m_SelectedAIBehaviorConfig)", false)]
        private AIBehaviorConfigSO AIBehaviorConfigEditor
        {
            get => m_SelectedAIBehaviorConfig;
            set
            {
                if (m_SelectedAIBehaviorConfig != value)
                {
                    m_SelectedAIBehaviorConfig = value;
                    OnAIBehaviorConfigSOChanged();
                }
            }
        }

        [TabGroup("配置数据", "碰撞评估配置", SdfIconType.FileEarmark, TextColor = "#FF9800")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_CONFIG_DATA)")]
        [LabelText("碰撞评估配置"), LabelWidth(80)]
        [ValueDropdown("@GetCollisionEvaluatorConfigs", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnCollisionEvaluatorConfigSelected")]
        [GUIColor(1f, 0.8f, 0.5f)]
        [SerializeField]
        private DynamicCollisionEvaluatorConfigSO m_SelectedCollisionEvaluatorConfig;

        [TabGroup("配置数据", "碰撞评估配置")]
        [ShowIf("@m_SelectedCollisionEvaluatorConfig != null")]
        [FoldoutGroup("参数编辑")]
        [PropertySpace(25)]
        [ShowInInspector]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true, DrawHeader = false)]
        [OnInspectorGUI("@OnConfigInspectorGUI(m_SelectedCollisionEvaluatorConfig)", false)]
        private DynamicCollisionEvaluatorConfigSO CollisionEvaluatorConfigEditor
        {
            get => m_SelectedCollisionEvaluatorConfig;
            set
            {
                if (m_SelectedCollisionEvaluatorConfig != value)
                {
                    m_SelectedCollisionEvaluatorConfig = value;
                    OnCollisionEvaluatorConfigSOChanged();
                }
            }
        }

        [TabGroup("配置数据", "伤害计算配置", SdfIconType.FileEarmark, TextColor = "#FF9800")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_CONFIG_DATA)")]
        [LabelText("伤害计算配置"), LabelWidth(80)]
        [ValueDropdown("@GetDamageCalculationConfigs", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnDamageCalculationConfigSelected")]
        [GUIColor(1f, 0.8f, 0.5f)]
        [SerializeField]
        private DamageCalculationConfigSO m_SelectedDamageCalculationConfig;

        [TabGroup("配置数据", "伤害计算配置")]
        [ShowIf("@m_SelectedDamageCalculationConfig != null")]
        [FoldoutGroup("参数编辑")]
        [PropertySpace(25)]
        [ShowInInspector]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true, DrawHeader = false)]
        [OnInspectorGUI("@OnConfigInspectorGUI(m_SelectedDamageCalculationConfig)", false)]
        private DamageCalculationConfigSO DamageCalculationConfigEditor
        {
            get => m_SelectedDamageCalculationConfig;
            set
            {
                if (m_SelectedDamageCalculationConfig != value)
                {
                    m_SelectedDamageCalculationConfig = value;
                    OnDamageCalculationConfigChanged();
                }
            }
        }

        [PropertyOrder(600)]
        [TabGroup("常量配置", "常量覆盖配置", SdfIconType.Gear, TextColor = "#607D8B")]
        [ShowIf("@GetWindowVisible(ParameterEditorConstants.WINDOW_ID_CONSTANT_CONFIG)")]
        [LabelText("常量覆盖配置"), LabelWidth(80)]
        [ValueDropdown("@GetConstantOverrideConfigs", HideChildProperties = false)]
        [SuppressInvalidAttributeError]
        [OnValueChanged("OnConstantOverrideConfigSelected")]
        [GUIColor(0.7f, 0.7f, 0.75f)]
        [SerializeField]
        private ConstantOverrideConfigSO m_SelectedConstantOverrideConfig;

        [TabGroup("常量配置", "常量覆盖配置")]
        [ShowIf("@m_SelectedConstantOverrideConfig != null")]
        [FoldoutGroup("参数编辑")]
        [PropertySpace(25)]
        [ShowInInspector]
        [InlineEditor(InlineEditorModes.FullEditor, Expanded = true, DrawHeader = false)]
        [OnInspectorGUI("@OnConfigInspectorGUI(m_SelectedConstantOverrideConfig)", false)]
        private ConstantOverrideConfigSO ConstantOverrideConfigEditor
        {
            get => m_SelectedConstantOverrideConfig;
            set
            {
                if (m_SelectedConstantOverrideConfig != value)
                {
                    m_SelectedConstantOverrideConfig = value;
                    OnConstantOverrideConfigChanged();
                }
            }
        }

        #endregion

        #region Unity Lifecycle

        protected override void OnEnable()
        {
            base.OnEnable();
            // 初始化缓存系统
            ReflectionCache.Initialize();
            AssetCache.Initialize();
            // 初始化窗口管理信息
            InitializeWindowInfos();
            // 初始化临时窗口列表
            InitializeTempWindowList();
            // 自动刷新场景对象
            RefreshSceneObjects();
        }

        private void OnFocus()
        {
            // 当窗口获得焦点时自动刷新，确保数据是最新的
            SceneCache.MarkDirty();
            SceneCache.RefreshSceneObjects();
        }

        #endregion

        #region Object Selection

        [HideInInspector]
        [SerializeField]
        private bool m_ShowPresetManagement = false;

        /// <summary>
        /// 自动匹配ScriptableObject配置
        /// </summary>
        private void AutoMatchScriptableObjectConfigs(ref int matchedCount, StringBuilder matchLog)
        {
            // 自动匹配动作配置
            var actionConfigs = GetActionConfigs().ToList();
            if (actionConfigs.Count > 0 && m_SelectedActionConfig == null)
            {
                m_SelectedActionConfig = actionConfigs.First();
                matchedCount++;
                matchLog.AppendLine($"  ✓ 动作配置: {m_SelectedActionConfig.name}");
            }
            
            // 自动匹配角色属性配置
            var characterStatsConfigs = GetCharacterStatsConfigs().ToList();
            if (characterStatsConfigs.Count > 0 && m_SelectedCharacterStatsConfig == null)
            {
                m_SelectedCharacterStatsConfig = characterStatsConfigs.First();
                matchedCount++;
                matchLog.AppendLine($"  ✓ 角色属性配置: {m_SelectedCharacterStatsConfig.name}");
            }
            
            // 自动匹配AI距离配置
            var aiBehaviorConfigs = GetAIBehaviorConfigs().ToList();
            if (aiBehaviorConfigs.Count > 0 && m_SelectedAIBehaviorConfig == null)
            {
                m_SelectedAIBehaviorConfig = aiBehaviorConfigs.First();
                matchedCount++;
                matchLog.AppendLine($"  ✓ AI距离配置: {m_SelectedAIBehaviorConfig.name}");
            }
            
            // 自动匹配碰撞评估配置
            var collisionEvaluatorConfigs = GetCollisionEvaluatorConfigs().ToList();
            if (collisionEvaluatorConfigs.Count > 0 && m_SelectedCollisionEvaluatorConfig == null)
            {
                m_SelectedCollisionEvaluatorConfig = collisionEvaluatorConfigs.First();
                matchedCount++;
                matchLog.AppendLine($"  ✓ 碰撞评估配置: {m_SelectedCollisionEvaluatorConfig.name}");
            }
            
            // 自动匹配伤害计算配置
            var damageCalculationConfigs = GetDamageCalculationConfigs().ToList();
            if (damageCalculationConfigs.Count > 0 && m_SelectedDamageCalculationConfig == null)
            {
                m_SelectedDamageCalculationConfig = damageCalculationConfigs.First();
                matchedCount++;
                matchLog.AppendLine($"  ✓ 伤害计算配置: {m_SelectedDamageCalculationConfig.name}");
            }
            
            // 自动匹配常量覆盖配置
            var constantOverrideConfigs = GetConstantOverrideConfigs().ToList();
            if (constantOverrideConfigs.Count > 0 && m_SelectedConstantOverrideConfig == null)
            {
                m_SelectedConstantOverrideConfig = constantOverrideConfigs.First();
                matchedCount++;
                matchLog.AppendLine($"  ✓ 常量覆盖配置: {m_SelectedConstantOverrideConfig.name}");
            }
        }

        /// <summary>
        /// 静默刷新场景对象（不输出日志，用于自动刷新）
        /// </summary>
        private void RefreshSceneObjectsSilent()
        {
            RefreshSceneObjectsInternal(false);
        }

        /// <summary>
        /// 内部刷新方法
        /// </summary>
        private void RefreshSceneObjectsInternal(bool verbose)
        {
            // 使用场景缓存系统刷新
            SceneCache.RefreshSceneObjects(verbose);
            
            // 同步到本地列表（保持向后兼容）
            m_PlayerControllers = SceneCache.GetPlayerControllers().ToList();
            m_AIControllers = SceneCache.GetAIControllers().ToList();
            m_HybridControllers = SceneCache.GetHybridControllers().ToList();
            m_CollisionReceivers = SceneCache.GetCollisionReceivers().ToList();
            m_HitReactionSystems = SceneCache.GetHitReactionSystems().ToList();
            m_TimeDilationSystems = SceneCache.GetTimeDilationSystems().ToList();
            m_DamageFlashSystems = SceneCache.GetDamageFlashSystems().ToList();
            m_VisualizationManagers = SceneCache.GetVisualizationManagers().ToList();
            
            if (verbose)
            {
                Debug.Log($"[ParameterEditor] 已刷新场景对象：\n" +
                    $"  玩家控制器: {m_PlayerControllers.Count} 个\n" +
                    $"  AI控制器: {m_AIControllers.Count} 个\n" +
                    $"  混合动画物理控制器: {m_HybridControllers.Count} 个\n" +
                    $"  碰撞接收器: {m_CollisionReceivers.Count} 个\n" +
                    $"  受击反馈系统: {m_HitReactionSystems.Count} 个\n" +
                    $"  时间操控系统: {m_TimeDilationSystems.Count} 个\n" +
                    $"  受击闪光系统: {m_DamageFlashSystems.Count} 个\n" +
                    $"  可视化管理器: {m_VisualizationManagers.Count} 个");
                
                // 如果没有找到任何对象，给出详细提示
                if (m_PlayerControllers.Count == 0 && m_AIControllers.Count == 0)
                {
                    Debug.LogWarning("[ParameterEditor] ⚠️ 未找到任何角色控制器！\n" +
                        "请确保：\n" +
                        "1. 场景中有角色对象（玩家或AI）\n" +
                        "2. 角色对象上有 PlayerCharacterController 或 AICharacterController 组件\n" +
                        "3. 如果对象被禁用，请启用它们\n" +
                        "4. 或者直接从 Hierarchy 拖拽组件到选择字段");
                }
            }
            
            // 强制刷新界面
            Repaint();
        }

        [HideInInspector]
        private List<PlayerCharacterController> m_PlayerControllers = new List<PlayerCharacterController>();
        [HideInInspector]
        private List<AICharacterController> m_AIControllers = new List<AICharacterController>();
        [HideInInspector]
        private List<HybridAnimationPhysicsController> m_HybridControllers = new List<HybridAnimationPhysicsController>();
        [HideInInspector]
        private List<RagdollCollisionReceiver> m_CollisionReceivers = new List<RagdollCollisionReceiver>();
        [HideInInspector]
        private List<HitReactionFeedbackSystem> m_HitReactionSystems = new List<HitReactionFeedbackSystem>();
        [HideInInspector]
        private List<TimeDilationSystem> m_TimeDilationSystems = new List<TimeDilationSystem>();
        [HideInInspector]
        private List<DamageFlashSystem> m_DamageFlashSystems = new List<DamageFlashSystem>();
        [HideInInspector]
        private List<GizmosVisualizationManager> m_VisualizationManagers = new List<GizmosVisualizationManager>();

        #endregion

        #region Helper Methods - Player Controller

        private IEnumerable<PlayerCharacterController> GetPlayerControllers()
        {
            return SceneCache.GetPlayerControllers();
        }

        private void OnPlayerControllerSelected()
        {
            if (m_SelectedPlayerController == null) return;
            LoadPlayerControllerParameters(m_SelectedPlayerController);
            Repaint();
        }


        private void LoadPlayerControllerParameters(PlayerCharacterController controller)
        {
            if (controller == null) return;

            try
            {
                m_PlayerStatsConfig = ReflectionCache.GetFieldValue<CharacterStatsConfigSO>(controller, ParameterEditorConstants.FIELD_PLAYER_STATS_CONFIG);
                m_PlayerEnableAutoPilot = ReflectionCache.GetFieldValue<bool>(controller, ParameterEditorConstants.FIELD_PLAYER_ENABLE_AUTO_PILOT);
                m_PlayerAIBehaviorConfig = ReflectionCache.GetFieldValue<AIBehaviorConfigSO>(controller, ParameterEditorConstants.FIELD_PLAYER_DISTANCE_CONFIG);
                m_PlayerEnableDebugLog = ReflectionCache.GetFieldValue<bool>(controller, ParameterEditorConstants.FIELD_PLAYER_ENABLE_DEBUG_LOG);
                m_PlayerHybridController = ReflectionCache.GetFieldValue<HybridAnimationPhysicsController>(controller, ParameterEditorConstants.FIELD_PLAYER_HYBRID_CONTROLLER);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 加载玩家控制器参数失败: {ex.Message}");
            }
        }

        private void OnPlayerStatsConfigChanged()
        {
            ApplyPlayerControllerParameter("m_StatsConfig", m_PlayerStatsConfig);
        }

        private void OnPlayerAutoPilotChanged()
        {
            ApplyPlayerControllerParameter("m_EnableAutoPilot", m_PlayerEnableAutoPilot);
        }

        private void OnPlayerAIBehaviorConfigChanged()
        {
            ApplyPlayerControllerParameter("m_DistanceConfig", m_PlayerAIBehaviorConfig);
        }

        private void OnPlayerDebugLogChanged()
        {
            ApplyPlayerControllerParameter("m_EnableDebugLog", m_PlayerEnableDebugLog);
        }

        private void ApplyPlayerControllerParameter(string fieldName, object value)
        {
            ParameterEditorHelper.ApplyParameter(m_SelectedPlayerController, fieldName, value, "玩家控制器");
        }

        #endregion

        #region Helper Methods - AI Controller

        private IEnumerable<AICharacterController> GetAIControllers()
        {
            return SceneCache.GetAIControllers();
        }

        private void OnAIControllerSelected()
        {
            if (m_SelectedAIController == null) return;
            LoadAIControllerParameters(m_SelectedAIController);
            Repaint();
        }


        private void LoadAIControllerParameters(AICharacterController controller)
        {
            if (controller == null) return;

            try
            {
                m_AIStatsConfig = ReflectionCache.GetFieldValue<CharacterStatsConfigSO>(controller, ParameterEditorConstants.FIELD_AI_STATS_CONFIG);
                m_AIAggressiveness = ReflectionCache.GetFieldValue<float>(controller, ParameterEditorConstants.FIELD_AI_AGGRESSIVENESS);
                m_AIDefensiveness = ReflectionCache.GetFieldValue<float>(controller, ParameterEditorConstants.FIELD_AI_DEFENSIVENESS);
                m_AIMobility = ReflectionCache.GetFieldValue<float>(controller, ParameterEditorConstants.FIELD_AI_MOBILITY);
                m_AIComboTendency = ReflectionCache.GetFieldValue<float>(controller, ParameterEditorConstants.FIELD_AI_COMBO_TENDENCY);
                m_AIBehaviorConfig = ReflectionCache.GetFieldValue<AIBehaviorConfigSO>(controller, ParameterEditorConstants.FIELD_AI_DISTANCE_CONFIG);
                m_AIEnableDebugLog = ReflectionCache.GetFieldValue<bool>(controller, ParameterEditorConstants.FIELD_AI_ENABLE_DEBUG_LOG);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 加载AI控制器参数失败: {ex.Message}");
            }
        }

        private void OnAIStatsConfigChanged()
        {
            ApplyAIControllerParameter("m_StatsConfig", m_AIStatsConfig);
        }

        private void OnAIAggressivenessChanged()
        {
            if (ParameterEditorHelper.ValidateFloatRange(m_AIAggressiveness, out string error, 0f, 1f))
            {
                ApplyAIControllerParameter("m_Aggressiveness", m_AIAggressiveness);
            }
            else
            {
                Debug.LogWarning($"[ParameterEditor] AI攻击倾向验证失败: {error}");
                m_AIAggressiveness = Mathf.Clamp01(m_AIAggressiveness);
            }
        }

        private void OnAIDefensivenessChanged()
        {
            if (ParameterEditorHelper.ValidateFloatRange(m_AIDefensiveness, out string error, 0f, 1f))
            {
                ApplyAIControllerParameter("m_Defensiveness", m_AIDefensiveness);
            }
            else
            {
                Debug.LogWarning($"[ParameterEditor] AI防御倾向验证失败: {error}");
                m_AIDefensiveness = Mathf.Clamp01(m_AIDefensiveness);
            }
        }

        private void OnAIMobilityChanged()
        {
            if (ParameterEditorHelper.ValidateFloatRange(m_AIMobility, out string error, 0f, 1f))
            {
                ApplyAIControllerParameter("m_Mobility", m_AIMobility);
            }
            else
            {
                Debug.LogWarning($"[ParameterEditor] AI移动倾向验证失败: {error}");
                m_AIMobility = Mathf.Clamp01(m_AIMobility);
            }
        }

        private void OnAIComboTendencyChanged()
        {
            if (ParameterEditorHelper.ValidateFloatRange(m_AIComboTendency, out string error, 0f, 1f))
            {
                ApplyAIControllerParameter("m_ComboTendency", m_AIComboTendency);
            }
            else
            {
                Debug.LogWarning($"[ParameterEditor] AI连击倾向验证失败: {error}");
                m_AIComboTendency = Mathf.Clamp01(m_AIComboTendency);
            }
        }

        private void OnAIBehaviorConfigChanged()
        {
            ApplyAIControllerParameter("m_DistanceConfig", m_AIBehaviorConfig);
        }

        private void OnAIDebugLogChanged()
        {
            ApplyAIControllerParameter("m_EnableDebugLog", m_AIEnableDebugLog);
        }

        private void ApplyAIControllerParameter(string fieldName, object value)
        {
            ParameterEditorHelper.ApplyParameter(m_SelectedAIController, fieldName, value, "AI控制器");
        }

        #endregion

        #region Helper Methods - Time Dilation System

        private IEnumerable<TimeDilationSystem> GetTimeDilationSystems()
        {
            return SceneCache.GetTimeDilationSystems();
        }

        private void OnTimeDilationSystemSelected()
        {
            if (m_SelectedTimeDilationSystem == null) return;
            LoadTimeDilationSystemParameters(m_SelectedTimeDilationSystem);
            Repaint(); // 强制刷新界面
        }


        private void LoadTimeDilationSystemParameters(TimeDilationSystem system)
        {
            if (system == null) return;

            try
            {
                m_TimeDilationDamageSensitivity = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_TIME_DILATION_DAMAGE_SENSITIVITY);
                m_TimeDilationMaxHitStop = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_TIME_DILATION_MAX_HIT_STOP);
                m_TimeDilationMinHitStop = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_TIME_DILATION_MIN_HIT_STOP);
                m_TimeDilationMinImpulseThreshold = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_TIME_DILATION_MIN_IMPULSE_THRESHOLD);
                m_TimeDilationEnableDebugLog = ReflectionCache.GetFieldValue<bool>(system, ParameterEditorConstants.FIELD_TIME_DILATION_ENABLE_DEBUG_LOG);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 加载时间操控系统参数失败: {ex.Message}");
            }
        }

        private void OnTimeDilationDamageSensitivityChanged()
        {
            ApplyTimeDilationSystemParameter("m_DamageSensitivity", m_TimeDilationDamageSensitivity);
        }

        private void OnTimeDilationMaxHitStopChanged()
        {
            ApplyTimeDilationSystemParameter("m_MaxHitStop", m_TimeDilationMaxHitStop);
        }

        private void OnTimeDilationMinHitStopChanged()
        {
            ApplyTimeDilationSystemParameter("m_MinHitStop", m_TimeDilationMinHitStop);
        }

        private void OnTimeDilationMinImpulseThresholdChanged()
        {
            ApplyTimeDilationSystemParameter("m_MinImpulseThreshold", m_TimeDilationMinImpulseThreshold);
        }

        private void OnTimeDilationDebugLogChanged()
        {
            ApplyTimeDilationSystemParameter("m_EnableDebugLog", m_TimeDilationEnableDebugLog);
        }

        private void ApplyTimeDilationSystemParameter(string fieldName, object value)
        {
            ParameterEditorHelper.ApplyParameter(m_SelectedTimeDilationSystem, fieldName, value, "时间操控系统");
        }

        #endregion

        #region Helper Methods - Damage Flash System

        private IEnumerable<DamageFlashSystem> GetDamageFlashSystems()
        {
            return SceneCache.GetDamageFlashSystems();
        }

        private void OnDamageFlashSystemSelected()
        {
            if (m_SelectedDamageFlashSystem == null) return;
            LoadDamageFlashSystemParameters(m_SelectedDamageFlashSystem);
            Repaint(); // 强制刷新界面
        }


        private void LoadDamageFlashSystemParameters(DamageFlashSystem system)
        {
            if (system == null) return;

            try
            {
                m_DamageFlashColor = ReflectionCache.GetFieldValue<Color>(system, ParameterEditorConstants.FIELD_DAMAGE_FLASH_COLOR);
                m_DamageFlashDuration = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_DAMAGE_FLASH_DURATION);
                m_DamageFlashMinDamageThreshold = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_DAMAGE_FLASH_MIN_DAMAGE_THRESHOLD);
                m_DamageFlashEnableDebugLog = ReflectionCache.GetFieldValue<bool>(system, ParameterEditorConstants.FIELD_DAMAGE_FLASH_ENABLE_DEBUG_LOG);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 加载受击闪光系统参数失败: {ex.Message}");
            }
        }

        private void OnDamageFlashColorChanged()
        {
            ApplyDamageFlashSystemParameter("m_FlashColor", m_DamageFlashColor);
        }

        private void OnDamageFlashDurationChanged()
        {
            ApplyDamageFlashSystemParameter("m_FlashDuration", m_DamageFlashDuration);
        }

        private void OnDamageFlashMinDamageThresholdChanged()
        {
            ApplyDamageFlashSystemParameter("m_MinDamageThreshold", m_DamageFlashMinDamageThreshold);
        }

        private void OnDamageFlashDebugLogChanged()
        {
            ApplyDamageFlashSystemParameter("m_EnableDebugLog", m_DamageFlashEnableDebugLog);
        }

        private void ApplyDamageFlashSystemParameter(string fieldName, object value)
        {
            ParameterEditorHelper.ApplyParameter(m_SelectedDamageFlashSystem, fieldName, value, "受击闪光系统");
        }

        #endregion

        #region Helper Methods - Hybrid Animation Physics Controller

        private IEnumerable<HybridAnimationPhysicsController> GetHybridControllers()
        {
            return SceneCache.GetHybridControllers();
        }

        private void OnHybridControllerSelected()
        {
            if (m_SelectedHybridController == null) return;
            LoadHybridControllerParameters(m_SelectedHybridController);
            Repaint(); // 强制刷新界面
        }


        private void LoadHybridControllerParameters(HybridAnimationPhysicsController controller)
        {
            if (controller == null) return;

            try
            {
                m_HybridRagdoll = ReflectionCache.GetFieldValue<RagdollAnimator2>(controller, ParameterEditorConstants.FIELD_HYBRID_RAGDOLL);
                m_HybridTargetOpponent = ReflectionCache.GetFieldValue<Transform>(controller, ParameterEditorConstants.FIELD_HYBRID_TARGET_OPPONENT);
                m_HybridEnableDebugLog = ReflectionCache.GetFieldValue<bool>(controller, ParameterEditorConstants.FIELD_HYBRID_ENABLE_DEBUG_LOG);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 加载混合动画物理控制器参数失败: {ex.Message}");
            }
        }

        private void OnHybridTargetOpponentChanged()
        {
            ApplyHybridControllerParameter("m_TargetOpponent", m_HybridTargetOpponent);
        }

        private void OnHybridDebugLogChanged()
        {
            ApplyHybridControllerParameter("m_EnableDebugLog", m_HybridEnableDebugLog);
        }

        private void ApplyHybridControllerParameter(string fieldName, object value)
        {
            ParameterEditorHelper.ApplyParameter(m_SelectedHybridController, fieldName, value, "混合动画物理控制器");
        }

        #endregion

        #region Helper Methods - Collision Receiver

        private IEnumerable<RagdollCollisionReceiver> GetCollisionReceivers()
        {
            return SceneCache.GetCollisionReceivers();
        }

        private void OnCollisionReceiverSelected()
        {
            if (m_SelectedCollisionReceiver == null) return;
            LoadCollisionReceiverParameters(m_SelectedCollisionReceiver);
            Repaint(); // 强制刷新界面
        }


        private void LoadCollisionReceiverParameters(RagdollCollisionReceiver receiver)
        {
            if (receiver == null) return;

            try
            {
                m_CollisionEvaluatorConfig = ReflectionCache.GetFieldValue<DynamicCollisionEvaluatorConfigSO>(receiver, ParameterEditorConstants.FIELD_COLLISION_CONFIG);
                m_CollisionReceiverEnableDebugLog = ReflectionCache.GetFieldValue<bool>(receiver, ParameterEditorConstants.FIELD_COLLISION_ENABLE_DEBUG_LOG);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 加载碰撞接收器参数失败: {ex.Message}");
            }
        }

        private void OnCollisionEvaluatorConfigChanged()
        {
            ApplyCollisionReceiverParameter("m_Config", m_CollisionEvaluatorConfig);
        }

        private void OnCollisionReceiverDebugLogChanged()
        {
            ApplyCollisionReceiverParameter("m_EnableDebugLog", m_CollisionReceiverEnableDebugLog);
        }

        private void ApplyCollisionReceiverParameter(string fieldName, object value)
        {
            ParameterEditorHelper.ApplyParameter(m_SelectedCollisionReceiver, fieldName, value, "碰撞接收器");
        }

        #endregion

        #region Helper Methods - Hit Reaction Feedback System

        private IEnumerable<HitReactionFeedbackSystem> GetHitReactionSystems()
        {
            return SceneCache.GetHitReactionSystems();
        }

        private void OnHitReactionSystemSelected()
        {
            if (m_SelectedHitReactionSystem == null) return;
            LoadHitReactionSystemParameters(m_SelectedHitReactionSystem);
            Repaint(); // 强制刷新界面
        }


        private void LoadHitReactionSystemParameters(HitReactionFeedbackSystem system)
        {
            if (system == null) return;

            try
            {
                m_HitReactionForceThreshold = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_HIT_REACTION_FORCE_THRESHOLD);
                m_HitReactionRelaxDuration = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_HIT_REACTION_RELAX_DURATION);
                m_HitReactionRecoverDuration = ReflectionCache.GetFieldValue<float>(system, ParameterEditorConstants.FIELD_HIT_REACTION_RECOVER_DURATION);
                m_HitReactionEnableDebugLog = ReflectionCache.GetFieldValue<bool>(system, ParameterEditorConstants.FIELD_HIT_REACTION_ENABLE_DEBUG_LOG);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 加载受击反馈系统参数失败: {ex.Message}");
            }
        }

        private void OnHitReactionForceThresholdChanged()
        {
            ApplyHitReactionSystemParameter("m_ForceThreshold", m_HitReactionForceThreshold);
        }

        private void OnHitReactionRelaxDurationChanged()
        {
            ApplyHitReactionSystemParameter("m_RelaxDuration", m_HitReactionRelaxDuration);
        }

        private void OnHitReactionRecoverDurationChanged()
        {
            ApplyHitReactionSystemParameter("m_RecoverDuration", m_HitReactionRecoverDuration);
        }

        private void OnHitReactionDebugLogChanged()
        {
            ApplyHitReactionSystemParameter("m_EnableDebugLog", m_HitReactionEnableDebugLog);
        }

        private void ApplyHitReactionSystemParameter(string fieldName, object value)
        {
            ParameterEditorHelper.ApplyParameter(m_SelectedHitReactionSystem, fieldName, value, "受击反馈系统");
        }

        #endregion

        #region Helper Methods - Visualization Manager

        private IEnumerable<GizmosVisualizationManager> GetVisualizationManagers()
        {
            return SceneCache.GetVisualizationManagers();
        }

        private void OnVisualizationManagerSelected()
        {
            if (m_SelectedVisualizationManager == null) return;
            LoadVisualizationManagerParameters(m_SelectedVisualizationManager);
            Repaint(); // 强制刷新界面
        }


        private void LoadVisualizationManagerParameters(GizmosVisualizationManager manager)
        {
            if (manager == null) return;

            // GizmosVisualizationManager 的字段都是 public 的，直接读取
            m_VisualizationEnableAll = manager.enableAllVisualizations;
            m_VisualizationShowMoveTargets = manager.showMoveTargets;
            m_VisualizationShowMovePaths = manager.showMovePaths;
            m_VisualizationShowMovementRegions = manager.showMovementRegions;
            m_VisualizationShowAttackRanges = manager.showAttackRanges;
            m_VisualizationShowSensorRanges = manager.showSensorRanges;
            m_VisualizationShowWallRays = manager.showWallRays;
            m_VisualizationShowOpponentLines = manager.showOpponentLines;
            m_VisualizationShowAIDecisionInfo = manager.showAIDecisionInfo;
        }

        private void OnVisualizationEnableAllChanged()
        {
            ApplyVisualizationManagerParameter("enableAllVisualizations", m_VisualizationEnableAll);
        }

        private void OnVisualizationShowMoveTargetsChanged()
        {
            ApplyVisualizationManagerParameter("showMoveTargets", m_VisualizationShowMoveTargets);
        }

        private void OnVisualizationShowMovePathsChanged()
        {
            ApplyVisualizationManagerParameter("showMovePaths", m_VisualizationShowMovePaths);
        }

        private void OnVisualizationShowMovementRegionsChanged()
        {
            ApplyVisualizationManagerParameter("showMovementRegions", m_VisualizationShowMovementRegions);
        }

        private void OnVisualizationShowAttackRangesChanged()
        {
            ApplyVisualizationManagerParameter("showAttackRanges", m_VisualizationShowAttackRanges);
        }

        private void OnVisualizationShowSensorRangesChanged()
        {
            ApplyVisualizationManagerParameter("showSensorRanges", m_VisualizationShowSensorRanges);
        }

        private void OnVisualizationShowWallRaysChanged()
        {
            ApplyVisualizationManagerParameter("showWallRays", m_VisualizationShowWallRays);
        }

        private void OnVisualizationShowOpponentLinesChanged()
        {
            ApplyVisualizationManagerParameter("showOpponentLines", m_VisualizationShowOpponentLines);
        }

        private void OnVisualizationShowAIDecisionInfoChanged()
        {
            ApplyVisualizationManagerParameter("showAIDecisionInfo", m_VisualizationShowAIDecisionInfo);
        }

        private void ApplyVisualizationManagerParameter(string fieldName, object value)
        {
            ParameterEditorHelper.ApplyPublicParameter(m_SelectedVisualizationManager, fieldName, value, "可视化管理器");
        }

        #endregion

        #region Helper Methods - ScriptableObject Configs

        // 通用的Config获取方法（使用AssetCache）
        private IEnumerable<T> GetConfigs<T>() where T : ScriptableObject
        {
            return AssetCache.GetConfigs<T>();
        }

        private IEnumerable<ActionConfigSO> GetActionConfigs() => GetConfigs<ActionConfigSO>();
        private IEnumerable<CharacterStatsConfigSO> GetCharacterStatsConfigs() => GetConfigs<CharacterStatsConfigSO>();
        private IEnumerable<AIBehaviorConfigSO> GetAIBehaviorConfigs() => GetConfigs<AIBehaviorConfigSO>();
        private IEnumerable<DynamicCollisionEvaluatorConfigSO> GetCollisionEvaluatorConfigs() => GetConfigs<DynamicCollisionEvaluatorConfigSO>();
        private IEnumerable<DamageCalculationConfigSO> GetDamageCalculationConfigs() => GetConfigs<DamageCalculationConfigSO>();
        private IEnumerable<ConstantOverrideConfigSO> GetConstantOverrideConfigs() => GetConfigs<ConstantOverrideConfigSO>();

        // 通用的Config选择处理方法
        private void OnConfigSelected<T>(T config) where T : ScriptableObject
        {
            if (config != null)
            {
                EditorUtility.SetDirty(config);
            }
        }

        // 通用的Config变更处理方法
        private void OnConfigChanged<T>(T config, string configName) where T : ScriptableObject
        {
            if (config != null)
            {
                Undo.RecordObject(config, $"Modify {configName}");
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
        }

        private void OnActionConfigSelected() => OnConfigSelected(m_SelectedActionConfig);
        private void OnActionConfigChanged() => OnConfigChanged(m_SelectedActionConfig, "Action Config");
        private void OnCharacterStatsConfigSelected() => OnConfigSelected(m_SelectedCharacterStatsConfig);
        private void OnCharacterStatsConfigChanged() => OnConfigChanged(m_SelectedCharacterStatsConfig, "Character Stats Config");
        private void OnAIBehaviorConfigSelected() => OnConfigSelected(m_SelectedAIBehaviorConfig);
        private void OnAIBehaviorConfigSOChanged() => OnConfigChanged(m_SelectedAIBehaviorConfig, "AI Behavior Config");
        private void OnCollisionEvaluatorConfigSelected() => OnConfigSelected(m_SelectedCollisionEvaluatorConfig);
        private void OnCollisionEvaluatorConfigSOChanged() => OnConfigChanged(m_SelectedCollisionEvaluatorConfig, "Collision Evaluator Config");
        private void OnDamageCalculationConfigSelected() => OnConfigSelected(m_SelectedDamageCalculationConfig);
        private void OnDamageCalculationConfigChanged() => OnConfigChanged(m_SelectedDamageCalculationConfig, "Damage Calculation Config");
        private void OnConstantOverrideConfigSelected() => OnConfigSelected(m_SelectedConstantOverrideConfig);
        private void OnConstantOverrideConfigChanged() => OnConfigChanged(m_SelectedConstantOverrideConfig, "Constant Override Config");

        #endregion

        #region Preset System

        [System.Serializable]
        private class ParameterPreset
        {
            public string exportTime;
            public PlayerControllerData playerController;
            public AIControllerData aiController;
        }

        [System.Serializable]
        private class PlayerControllerData
        {
            public bool enableAutoPilot;
            public bool enableDebugLog;
            public string statsConfigPath;
            public string aiBehaviorConfigPath;
        }

        [System.Serializable]
        private class AIControllerData
        {
            public float aggressiveness;
            public float defensiveness;
            public float mobility;
            public float comboTendency;
            public bool enableDebugLog;
            public string statsConfigPath;
            public string aiBehaviorConfigPath;
        }

        private PlayerControllerData SerializePlayerController(PlayerCharacterController controller)
        {
            var data = new PlayerControllerData();
            
            try
            {
                data.enableAutoPilot = ReflectionCache.GetFieldValue<bool>(controller, ParameterEditorConstants.FIELD_PLAYER_ENABLE_AUTO_PILOT);
                data.enableDebugLog = ReflectionCache.GetFieldValue<bool>(controller, ParameterEditorConstants.FIELD_PLAYER_ENABLE_DEBUG_LOG);
                
                var statsConfig = ReflectionCache.GetFieldValue<CharacterStatsConfigSO>(controller, ParameterEditorConstants.FIELD_PLAYER_STATS_CONFIG);
                if (statsConfig != null)
                    data.statsConfigPath = AssetDatabase.GetAssetPath(statsConfig);
                
                var aiBehaviorConfig = ReflectionCache.GetFieldValue<AIBehaviorConfigSO>(controller, ParameterEditorConstants.FIELD_PLAYER_DISTANCE_CONFIG);
                if (aiBehaviorConfig != null)
                    data.aiBehaviorConfigPath = AssetDatabase.GetAssetPath(aiBehaviorConfig);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 序列化玩家控制器失败: {ex.Message}");
            }

            return data;
        }

        private void DeserializePlayerController(PlayerCharacterController controller, PlayerControllerData data)
        {
            Undo.RecordObject(controller, "Import Preset");

            try
            {
                ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_PLAYER_ENABLE_AUTO_PILOT, data.enableAutoPilot);
                ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_PLAYER_ENABLE_DEBUG_LOG, data.enableDebugLog);
                
                if (!string.IsNullOrEmpty(data.statsConfigPath))
                {
                    var config = AssetDatabase.LoadAssetAtPath<CharacterStatsConfigSO>(data.statsConfigPath);
                    if (config != null)
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_PLAYER_STATS_CONFIG, config);
                }
                
                if (!string.IsNullOrEmpty(data.aiBehaviorConfigPath))
                {
                    var aiBehaviorConfig = AssetDatabase.LoadAssetAtPath<AIBehaviorConfigSO>(data.aiBehaviorConfigPath);
                    if (aiBehaviorConfig != null)
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_PLAYER_DISTANCE_CONFIG, aiBehaviorConfig);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 反序列化玩家控制器失败: {ex.Message}");
            }

            EditorUtility.SetDirty(controller);
        }

        private AIControllerData SerializeAIController(AICharacterController controller)
        {
            var data = new AIControllerData();
            
            try
            {
                data.aggressiveness = ReflectionCache.GetFieldValue<float>(controller, ParameterEditorConstants.FIELD_AI_AGGRESSIVENESS);
                data.defensiveness = ReflectionCache.GetFieldValue<float>(controller, ParameterEditorConstants.FIELD_AI_DEFENSIVENESS);
                data.mobility = ReflectionCache.GetFieldValue<float>(controller, ParameterEditorConstants.FIELD_AI_MOBILITY);
                data.comboTendency = ReflectionCache.GetFieldValue<float>(controller, ParameterEditorConstants.FIELD_AI_COMBO_TENDENCY);
                data.enableDebugLog = ReflectionCache.GetFieldValue<bool>(controller, ParameterEditorConstants.FIELD_AI_ENABLE_DEBUG_LOG);
                
                var statsConfig = ReflectionCache.GetFieldValue<CharacterStatsConfigSO>(controller, ParameterEditorConstants.FIELD_AI_STATS_CONFIG);
                if (statsConfig != null)
                    data.statsConfigPath = AssetDatabase.GetAssetPath(statsConfig);
                
                var aiBehaviorConfig = ReflectionCache.GetFieldValue<AIBehaviorConfigSO>(controller, ParameterEditorConstants.FIELD_AI_DISTANCE_CONFIG);
                if (aiBehaviorConfig != null)
                    data.aiBehaviorConfigPath = AssetDatabase.GetAssetPath(aiBehaviorConfig);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 序列化AI控制器失败: {ex.Message}");
            }

            return data;
        }

        private void DeserializeAIController(AICharacterController controller, AIControllerData data)
        {
            Undo.RecordObject(controller, "Import Preset");

            try
            {
                ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_AGGRESSIVENESS, data.aggressiveness);
                ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_DEFENSIVENESS, data.defensiveness);
                ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_MOBILITY, data.mobility);
                ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_COMBO_TENDENCY, data.comboTendency);
                ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_ENABLE_DEBUG_LOG, data.enableDebugLog);
                
                if (!string.IsNullOrEmpty(data.statsConfigPath))
                {
                    var config = AssetDatabase.LoadAssetAtPath<CharacterStatsConfigSO>(data.statsConfigPath);
                    if (config != null)
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_STATS_CONFIG, config);
                }
                
                if (!string.IsNullOrEmpty(data.aiBehaviorConfigPath))
                {
                    var aiBehaviorConfig = AssetDatabase.LoadAssetAtPath<AIBehaviorConfigSO>(data.aiBehaviorConfigPath);
                    if (aiBehaviorConfig != null)
                        ReflectionCache.SetFieldValue(controller, ParameterEditorConstants.FIELD_AI_DISTANCE_CONFIG, aiBehaviorConfig);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 反序列化AI控制器失败: {ex.Message}");
            }

            EditorUtility.SetDirty(controller);
        }

        #endregion

        #region Helper Methods

        #endregion
    }
}
#endif

