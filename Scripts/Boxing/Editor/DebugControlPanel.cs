using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Boxing.Character;
using Boxing.Feedback;
using Boxing.Physics;
using Boxing.Combat;
using Boxing.Commands;
using Boxing.Visualization;

namespace Boxing.Editor
{
    /// <summary>
    /// Debug 控制面板
    /// 
    /// 功能：
    /// 1. 批量开启/关闭场景中所有系统的 Debug 选项
    /// 2. 按系统分类显示和控制
    /// 3. 实时预览当前状态
    /// 
    /// 使用方法：
    /// 1. 在 Unity 菜单栏选择 Tools > BoxingAI > Debug Control Panel
    /// 2. 使用批量操作按钮开启/关闭所有 Debug 选项
    /// 3. 或使用分类控制按钮单独控制某个系统的 Debug
    /// </summary>
    public class DebugControlPanel : OdinEditorWindow
    {
        #region Menu Item

        [MenuItem("Tools/BoxingAI/Debug Control Panel")]
        private static void OpenWindow()
        {
            GetWindow<DebugControlPanel>("Debug Control Panel").Show();
        }

        #endregion

        #region Private Fields

        [InfoBox("此工具可以批量控制场景中所有系统的 Debug 选项。点击按钮即可批量开启或关闭。", InfoMessageType.Info)]

        [Title("全局控制")]
        [Button("开启所有 Debug", ButtonSizes.Large), GUIColor(0.4f, 1f, 0.4f)]
        private void EnableAllDebug()
        {
            RefreshComponents();
            SetAllDebug(true);
            EditorUtility.DisplayDialog("完成", "已开启所有 Debug 选项", "确定");
        }

        [Button("关闭所有 Debug", ButtonSizes.Large), GUIColor(1f, 0.4f, 0.4f)]
        private void DisableAllDebug()
        {
            RefreshComponents();
            SetAllDebug(false);
            EditorUtility.DisplayDialog("完成", "已关闭所有 Debug 选项", "确定");
        }

        [Title("分类控制")]

        [Button("刷新组件列表", ButtonSizes.Medium)]
        [PropertyOrder(-1)]
        private void RefreshComponents()
        {
            FindAllDebugComponents();
        }

        [FoldoutGroup("角色系统")]
        [InfoBox("控制角色控制器的 Debug 选项", InfoMessageType.None)]
        [Button("开启角色系统 Debug"), GUIColor(0.4f, 1f, 0.4f)]
        private void EnableCharacterDebug() => SetCategoryDebug(CharacterComponents, true);

        [Button("关闭角色系统 Debug"), GUIColor(1f, 0.4f, 0.4f)]
        private void DisableCharacterDebug() => SetCategoryDebug(CharacterComponents, false);

        [FoldoutGroup("反馈系统")]
        [InfoBox("控制反馈系统的 Debug 选项（受击反馈、闪光、时间操控等）", InfoMessageType.None)]
        [Button("开启反馈系统 Debug"), GUIColor(0.4f, 1f, 0.4f)]
        private void EnableFeedbackDebug() => SetCategoryDebug(FeedbackComponents, true);

        [Button("关闭反馈系统 Debug"), GUIColor(1f, 0.4f, 0.4f)]
        private void DisableFeedbackDebug() => SetCategoryDebug(FeedbackComponents, false);

        [FoldoutGroup("物理系统")]
        [InfoBox("控制物理系统的 Debug 选项（碰撞检测、混合动画等）", InfoMessageType.None)]
        [Button("开启物理系统 Debug"), GUIColor(0.4f, 1f, 0.4f)]
        private void EnablePhysicsDebug() => SetCategoryDebug(PhysicsComponents, true);

        [Button("关闭物理系统 Debug"), GUIColor(1f, 0.4f, 0.4f)]
        private void DisablePhysicsDebug() => SetCategoryDebug(PhysicsComponents, false);

        [FoldoutGroup("战斗系统")]
        [InfoBox("控制战斗系统的 Debug 选项（伤害处理、状态机等）", InfoMessageType.None)]
        [Button("开启战斗系统 Debug"), GUIColor(0.4f, 1f, 0.4f)]
        private void EnableCombatDebug() => SetCharacterBaseDebug(CombatComponents, true);

        [Button("关闭战斗系统 Debug"), GUIColor(1f, 0.4f, 0.4f)]
        private void DisableCombatDebug() => SetCharacterBaseDebug(CombatComponents, false);

        [Title("可视化控制")]
        [InfoBox("控制场景中的 Gizmos 可视化显示。需要场景中存在 GizmosVisualizationManager 组件。", InfoMessageType.Info)]
        
        [Button("开启所有可视化"), GUIColor(0.4f, 1f, 0.4f)]
        private void EnableAllVisualizations()
        {
            var manager = GizmosVisualizationManager.Instance;
            if (manager != null)
            {
                Undo.RecordObject(manager, "Enable All Visualizations");
                manager.enableAllVisualizations = true;
                manager.showMoveTargets = true;
                manager.showMovePaths = true;
                manager.showMovementRegions = true;
                manager.showAttackRanges = true;
                manager.showSensorRanges = true;
                manager.showWallRays = true;
                manager.showOpponentLines = true;
                manager.showAIDecisionInfo = true;
                EditorUtility.SetDirty(manager);
                EditorUtility.DisplayDialog("完成", "已开启所有可视化", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "场景中未找到 GizmosVisualizationManager。\n\n将在场景中自动创建一个。", "确定");
                // 自动创建管理器
                var go = new GameObject("GizmosVisualizationManager");
                go.AddComponent<GizmosVisualizationManager>();
            }
        }

        [Button("关闭所有可视化"), GUIColor(1f, 0.4f, 0.4f)]
        private void DisableAllVisualizations()
        {
            var manager = GizmosVisualizationManager.Instance;
            if (manager != null)
            {
                Undo.RecordObject(manager, "Disable All Visualizations");
                manager.enableAllVisualizations = false;
                EditorUtility.SetDirty(manager);
                EditorUtility.DisplayDialog("完成", "已关闭所有可视化", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("提示", "场景中未找到 GizmosVisualizationManager", "确定");
            }
        }

        [FoldoutGroup("可视化分类控制")]
        [InfoBox("可以单独控制不同类型的可视化", InfoMessageType.None)]
        
        [Button("开启移动可视化"), GUIColor(0.4f, 1f, 0.4f)]
        private void EnableMoveVisualizations()
        {
            SetVisualizationFlags(true, true, true, false, false, false, false, false);
        }

        [Button("关闭移动可视化"), GUIColor(1f, 0.4f, 0.4f)]
        private void DisableMoveVisualizations()
        {
            SetVisualizationFlags(false, false, false, false, false, false, false, false);
        }

        [Button("开启战斗可视化"), GUIColor(0.4f, 1f, 0.4f)]
        private void EnableCombatVisualizations()
        {
            SetVisualizationFlags(false, false, false, true, false, false, false, false);
        }

        [Button("关闭战斗可视化"), GUIColor(1f, 0.4f, 0.4f)]
        private void DisableCombatVisualizations()
        {
            SetVisualizationFlags(false, false, false, false, false, false, false, false);
        }

        [Button("开启传感器可视化"), GUIColor(0.4f, 1f, 0.4f)]
        private void EnableSensorVisualizations()
        {
            SetVisualizationFlags(false, false, false, false, true, true, true, false);
        }

        [Button("关闭传感器可视化"), GUIColor(1f, 0.4f, 0.4f)]
        private void DisableSensorVisualizations()
        {
            SetVisualizationFlags(false, false, false, false, false, false, false, false);
        }

        [Title("当前状态预览")]
        [ReadOnly]
        [ShowInInspector]
        [PropertyOrder(100)]
        private string StatusInfo => GetStatusInfo();

        #endregion

        #region Component Lists

        [HideInInspector]
        private List<PlayerCharacterController> CharacterComponents = new List<PlayerCharacterController>();

        [HideInInspector]
        private List<AICharacterController> AICharacterComponents = new List<AICharacterController>();

        [HideInInspector]
        private List<HitReactionFeedbackSystem> FeedbackComponents = new List<HitReactionFeedbackSystem>();

        [HideInInspector]
        private List<TimeDilationSystem> TimeDilationComponents = new List<TimeDilationSystem>();

        [HideInInspector]
        private List<DamageFlashSystem> DamageFlashComponents = new List<DamageFlashSystem>();

        [HideInInspector]
        private List<HybridAnimationPhysicsController> PhysicsComponents = new List<HybridAnimationPhysicsController>();

        [HideInInspector]
        private List<RagdollCollisionReceiver> RagdollCollisionComponents = new List<RagdollCollisionReceiver>();

        [HideInInspector]
        private List<CharacterBase> CombatComponents = new List<CharacterBase>();

        #endregion

        #region Unity Lifecycle

        protected override void OnEnable()
        {
            base.OnEnable();
            RefreshComponents();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 查找场景中所有包含 Debug 选项的组件
        /// </summary>
        private void FindAllDebugComponents()
        {
            // 清空列表
            CharacterComponents.Clear();
            AICharacterComponents.Clear();
            FeedbackComponents.Clear();
            TimeDilationComponents.Clear();
            DamageFlashComponents.Clear();
            PhysicsComponents.Clear();
            RagdollCollisionComponents.Clear();
            CombatComponents.Clear();

            // 查找所有相关组件
            CharacterComponents = FindObjectsOfType<PlayerCharacterController>(true).ToList();
            AICharacterComponents = FindObjectsOfType<AICharacterController>(true).ToList();
            FeedbackComponents = FindObjectsOfType<HitReactionFeedbackSystem>(true).ToList();
            TimeDilationComponents = FindObjectsOfType<TimeDilationSystem>(true).ToList();
            DamageFlashComponents = FindObjectsOfType<DamageFlashSystem>(true).ToList();
            PhysicsComponents = FindObjectsOfType<HybridAnimationPhysicsController>(true).ToList();
            RagdollCollisionComponents = FindObjectsOfType<RagdollCollisionReceiver>(true).ToList();
            
            // DamageHandler 不是 MonoBehaviour，需要通过 CharacterBase 获取
            var allCharacters = FindObjectsOfType<PlayerCharacterController>(true)
                .Select(p => p.Character)
                .Where(c => c != null)
                .ToList();
            allCharacters.AddRange(
                FindObjectsOfType<AICharacterController>(true)
                    .Select(a => a.Character)
                    .Where(c => c != null)
            );
            CombatComponents = allCharacters.Distinct().ToList();
        }

        /// <summary>
        /// 设置所有组件的 Debug 选项
        /// </summary>
        private void SetAllDebug(bool enable)
        {
            SetCategoryDebug(CharacterComponents, enable);
            SetCategoryDebug(AICharacterComponents, enable);
            SetCategoryDebug(FeedbackComponents, enable);
            SetCategoryDebug(TimeDilationComponents, enable);
            SetCategoryDebug(DamageFlashComponents, enable);
            SetCategoryDebug(PhysicsComponents, enable);
            SetCategoryDebug(RagdollCollisionComponents, enable);
            SetCharacterBaseDebug(CombatComponents, enable);
        }

        /// <summary>
        /// 设置指定类别组件的 Debug 选项
        /// </summary>
        private void SetCategoryDebug<T>(List<T> components, bool enable) where T : MonoBehaviour
        {
            if (components == null || components.Count == 0)
            {
                return;
            }

            Undo.RecordObjects(components.ToArray(), $"Set Debug {(enable ? "Enabled" : "Disabled")}");

            foreach (var component in components)
            {
                if (component == null) continue;

                // 使用反射设置 Debug 选项
                var field = component.GetType().GetField("m_EnableDebugLog", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (field == null)
                {
                    // 尝试其他可能的字段名
                    field = component.GetType().GetField("_enableDebugLog", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                }

                if (field != null)
                {
                    field.SetValue(component, enable);
                    EditorUtility.SetDirty(component);
                }
            }

            Debug.Log($"[DebugControlPanel] 已{(enable ? "开启" : "关闭")} {components.Count} 个 {typeof(T).Name} 组件的 Debug 选项");
        }

        /// <summary>
        /// 设置 CharacterBase 的 DamageHandler Debug 选项
        /// </summary>
        private void SetCharacterBaseDebug(List<CharacterBase> characters, bool enable)
        {
            if (characters == null || characters.Count == 0)
            {
                return;
            }

            int count = 0;
            foreach (var character in characters)
            {
                if (character == null) continue;

                // 通过 CharacterBase 获取 DamageHandler
                var damageHandler = character.DamageHandler;
                if (damageHandler != null)
                {
                    // 使用反射设置 DamageHandler 的 Debug 选项
                    var field = damageHandler.GetType().GetField("_enableDebugLog", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (field != null)
                    {
                        field.SetValue(damageHandler, enable);
                        count++;
                    }
                }
            }

            Debug.Log($"[DebugControlPanel] 已{(enable ? "开启" : "关闭")} {count} 个 DamageHandler 的 Debug 选项");
        }

        /// <summary>
        /// 获取状态信息
        /// </summary>
        private string GetStatusInfo()
        {
            if (CharacterComponents == null || CharacterComponents.Count == 0)
            {
                return "点击 '刷新组件列表' 按钮以扫描场景中的组件";
            }

            int totalComponents = CharacterComponents.Count + AICharacterComponents.Count + 
                                 FeedbackComponents.Count + TimeDilationComponents.Count + 
                                 DamageFlashComponents.Count + PhysicsComponents.Count + 
                                 RagdollCollisionComponents.Count + CombatComponents.Count;

            int enabledCount = CountEnabledDebug(CharacterComponents) + 
                              CountEnabledDebug(AICharacterComponents) + 
                              CountEnabledDebug(FeedbackComponents) + 
                              CountEnabledDebug(TimeDilationComponents) + 
                              CountEnabledDebug(DamageFlashComponents) + 
                              CountEnabledDebug(PhysicsComponents) + 
                              CountEnabledDebug(RagdollCollisionComponents) + 
                              CountCharacterBaseDebug(CombatComponents);

            return $"场景中共有 {totalComponents} 个组件\n" +
                   $"其中 {enabledCount} 个已开启 Debug\n" +
                   $"{totalComponents - enabledCount} 个已关闭 Debug\n\n" +
                   $"角色系统: {CharacterComponents.Count} 个玩家, {AICharacterComponents.Count} 个AI\n" +
                   $"反馈系统: {FeedbackComponents.Count} 个受击反馈, {TimeDilationComponents.Count} 个时间操控, {DamageFlashComponents.Count} 个闪光\n" +
                   $"物理系统: {PhysicsComponents.Count} 个混合动画, {RagdollCollisionComponents.Count} 个碰撞接收\n" +
                   $"战斗系统: {CombatComponents.Count} 个伤害处理";
        }

        /// <summary>
        /// 统计已开启 Debug 的组件数量
        /// </summary>
        private int CountEnabledDebug<T>(List<T> components) where T : MonoBehaviour
        {
            if (components == null) return 0;

            int count = 0;
            foreach (var component in components)
            {
                if (component == null) continue;

                var field = component.GetType().GetField("m_EnableDebugLog", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (field == null)
                {
                    field = component.GetType().GetField("_enableDebugLog", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                }

                if (field != null && (bool)field.GetValue(component))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 统计 CharacterBase 的 DamageHandler 已开启 Debug 的数量
        /// </summary>
        private int CountCharacterBaseDebug(List<CharacterBase> characters)
        {
            if (characters == null) return 0;

            int count = 0;
            foreach (var character in characters)
            {
                if (character == null) continue;

                var damageHandler = character.DamageHandler;
                if (damageHandler != null)
                {
                    var field = damageHandler.GetType().GetField("_enableDebugLog", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    
                    if (field != null && (bool)field.GetValue(damageHandler))
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        /// <summary>
        /// 设置可视化标志
        /// </summary>
        private void SetVisualizationFlags(bool moveTargets, bool movePaths, bool movementRegions, 
            bool attackRanges, bool sensorRanges, bool wallRays, bool opponentLines, bool aiDecisionInfo)
        {
            var manager = GizmosVisualizationManager.Instance;
            if (manager != null)
            {
                Undo.RecordObject(manager, "Set Visualization Flags");
                manager.showMoveTargets = moveTargets;
                manager.showMovePaths = movePaths;
                manager.showMovementRegions = movementRegions;
                manager.showAttackRanges = attackRanges;
                manager.showSensorRanges = sensorRanges;
                manager.showWallRays = wallRays;
                manager.showOpponentLines = opponentLines;
                manager.showAIDecisionInfo = aiDecisionInfo;
                EditorUtility.SetDirty(manager);
            }
        }

        #endregion
    }
}

