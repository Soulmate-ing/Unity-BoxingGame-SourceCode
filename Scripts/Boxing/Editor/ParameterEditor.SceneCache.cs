#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boxing.Character;
using Boxing.Physics;
using Boxing.Feedback;
using Boxing.Visualization;

namespace Boxing.Editor
{
    /// <summary>
    /// 场景对象缓存系统
    /// 用于缓存场景中的对象查找结果，减少重复查找开销
    /// </summary>
    public static class SceneCache
    {
        #region Private Fields

        private static float s_LastRefreshTime = 0f;
        private static bool s_IsDirty = true;

        // 缓存的场景对象列表
        private static List<PlayerCharacterController> s_PlayerControllers = new List<PlayerCharacterController>();
        private static List<AICharacterController> s_AIControllers = new List<AICharacterController>();
        private static List<HybridAnimationPhysicsController> s_HybridControllers = new List<HybridAnimationPhysicsController>();
        private static List<RagdollCollisionReceiver> s_CollisionReceivers = new List<RagdollCollisionReceiver>();
        private static List<HitReactionFeedbackSystem> s_HitReactionSystems = new List<HitReactionFeedbackSystem>();
        private static List<TimeDilationSystem> s_TimeDilationSystems = new List<TimeDilationSystem>();
        private static List<DamageFlashSystem> s_DamageFlashSystems = new List<DamageFlashSystem>();
        private static List<GizmosVisualizationManager> s_VisualizationManagers = new List<GizmosVisualizationManager>();

        #endregion

        #region Public Methods

        /// <summary>
        /// 刷新场景对象（带时间间隔限制）
        /// </summary>
        public static void RefreshSceneObjects(bool forceRefresh = false)
        {
            float currentTime = Time.realtimeSinceStartup;
            
            // 检查是否需要刷新
            if (!forceRefresh && !s_IsDirty)
            {
                float timeSinceLastRefresh = currentTime - s_LastRefreshTime;
                if (timeSinceLastRefresh < ParameterEditorConstants.SCENE_REFRESH_MIN_INTERVAL)
                {
                    return; // 距离上次刷新时间太短，跳过
                }
            }

            try
            {
                // 查找所有对象（包括未激活的）
                s_PlayerControllers = Object.FindObjectsOfType<PlayerCharacterController>(true).ToList();
                s_AIControllers = Object.FindObjectsOfType<AICharacterController>(true).ToList();
                s_HybridControllers = Object.FindObjectsOfType<HybridAnimationPhysicsController>(true).ToList();
                s_CollisionReceivers = Object.FindObjectsOfType<RagdollCollisionReceiver>(true).ToList();
                s_HitReactionSystems = Object.FindObjectsOfType<HitReactionFeedbackSystem>(true).ToList();
                s_TimeDilationSystems = Object.FindObjectsOfType<TimeDilationSystem>(true).ToList();
                s_DamageFlashSystems = Object.FindObjectsOfType<DamageFlashSystem>(true).ToList();
                s_VisualizationManagers = Object.FindObjectsOfType<GizmosVisualizationManager>(true).ToList();

                s_LastRefreshTime = currentTime;
                s_IsDirty = false;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[SceneCache] 刷新场景对象失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 标记缓存为脏，强制下次刷新
        /// </summary>
        public static void MarkDirty()
        {
            s_IsDirty = true;
        }

        /// <summary>
        /// 获取玩家控制器列表
        /// </summary>
        public static IEnumerable<PlayerCharacterController> GetPlayerControllers()
        {
            RefreshSceneObjects();
            return s_PlayerControllers?.Where(p => p != null) ?? Enumerable.Empty<PlayerCharacterController>();
        }

        /// <summary>
        /// 获取AI控制器列表
        /// </summary>
        public static IEnumerable<AICharacterController> GetAIControllers()
        {
            RefreshSceneObjects();
            return s_AIControllers?.Where(a => a != null) ?? Enumerable.Empty<AICharacterController>();
        }

        /// <summary>
        /// 获取混合动画物理控制器列表
        /// </summary>
        public static IEnumerable<HybridAnimationPhysicsController> GetHybridControllers()
        {
            RefreshSceneObjects();
            return s_HybridControllers?.Where(h => h != null) ?? Enumerable.Empty<HybridAnimationPhysicsController>();
        }

        /// <summary>
        /// 获取碰撞接收器列表
        /// </summary>
        public static IEnumerable<RagdollCollisionReceiver> GetCollisionReceivers()
        {
            RefreshSceneObjects();
            return s_CollisionReceivers?.Where(r => r != null) ?? Enumerable.Empty<RagdollCollisionReceiver>();
        }

        /// <summary>
        /// 获取受击反馈系统列表
        /// </summary>
        public static IEnumerable<HitReactionFeedbackSystem> GetHitReactionSystems()
        {
            RefreshSceneObjects();
            return s_HitReactionSystems?.Where(h => h != null) ?? Enumerable.Empty<HitReactionFeedbackSystem>();
        }

        /// <summary>
        /// 获取时间操控系统列表
        /// </summary>
        public static IEnumerable<TimeDilationSystem> GetTimeDilationSystems()
        {
            RefreshSceneObjects();
            return s_TimeDilationSystems?.Where(t => t != null) ?? Enumerable.Empty<TimeDilationSystem>();
        }

        /// <summary>
        /// 获取受击闪光系统列表
        /// </summary>
        public static IEnumerable<DamageFlashSystem> GetDamageFlashSystems()
        {
            RefreshSceneObjects();
            return s_DamageFlashSystems?.Where(d => d != null) ?? Enumerable.Empty<DamageFlashSystem>();
        }

        /// <summary>
        /// 获取可视化管理器列表
        /// </summary>
        public static IEnumerable<GizmosVisualizationManager> GetVisualizationManagers()
        {
            RefreshSceneObjects();
            return s_VisualizationManagers?.Where(g => g != null) ?? Enumerable.Empty<GizmosVisualizationManager>();
        }

        /// <summary>
        /// 清除所有缓存
        /// </summary>
        public static void ClearCache()
        {
            s_PlayerControllers.Clear();
            s_AIControllers.Clear();
            s_HybridControllers.Clear();
            s_CollisionReceivers.Clear();
            s_HitReactionSystems.Clear();
            s_TimeDilationSystems.Clear();
            s_DamageFlashSystems.Clear();
            s_VisualizationManagers.Clear();
            s_IsDirty = true;
        }

        #endregion
    }
}
#endif


