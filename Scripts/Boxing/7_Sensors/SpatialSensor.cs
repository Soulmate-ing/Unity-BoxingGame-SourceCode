using UnityEngine;

namespace Boxing.Sensors
{
    /// <summary>
    /// 空间感知器组件
    /// 
    /// 职责：为 AI 决策系统提供环境感知数据
    /// - 检测与对手的距离
    /// - 检测四个方向（前、后、左、右）的墙壁/障碍物
    /// - 通过 Gizmos 可视化检测射线（仅在编辑器中）
    /// </summary>
    public class SpatialSensor : MonoBehaviour
    {
        [Header("检测设置")]
        [Tooltip("对手引用 (需要在 Inspector 或初始化时赋值)")]
        public Transform Opponent;
        
        [Tooltip("墙壁检测射线的长度（米）")]
        public float WallCheckDist = 1.5f;
        
        [Tooltip("墙壁/障碍物所在的层。设置为 Environment/Wall 层")]
        public LayerMask WallLayer;

        // =======================================================
        // 只读属性供 Command 和 AI 调用
        // =======================================================
        
        /// <summary>
        /// 前方是否有墙壁/障碍物
        /// </summary>
        public bool IsWallFwd { get; private set; }
        
        /// <summary>
        /// 后方是否有墙壁/障碍物
        /// </summary>
        public bool IsWallBack { get; private set; }
        
        /// <summary>
        /// 左侧是否有墙壁/障碍物
        /// </summary>
        public bool IsWallLeft { get; private set; }
        
        /// <summary>
        /// 右侧是否有墙壁/障碍物
        /// </summary>
        public bool IsWallRight { get; private set; }
        
        /// <summary>
        /// 与对手的距离（米）
        /// </summary>
        public float DistToOpponent { get; private set; }

        void Update()
        {
            // 1. 更新距离
            if (Opponent != null)
            {
                DistToOpponent = Vector3.Distance(transform.position, Opponent.position);
            }
            else
            {
                DistToOpponent = float.MaxValue; // 没有对手时返回最大值
            }

            // 2. 更新墙壁检测 (从身体中心向四个方向发射射线)
            Vector3 origin = transform.position + Vector3.up; // 抬高一点，从胸口发射
            
            // 使用 UnityEngine.Physics 避免与 Boxing.Physics 命名空间冲突
            IsWallFwd = UnityEngine.Physics.Raycast(origin, transform.forward, WallCheckDist, WallLayer);
            IsWallBack = UnityEngine.Physics.Raycast(origin, -transform.forward, WallCheckDist, WallLayer);
            IsWallLeft = UnityEngine.Physics.Raycast(origin, -transform.right, WallCheckDist, WallLayer);
            IsWallRight = UnityEngine.Physics.Raycast(origin, transform.right, WallCheckDist, WallLayer);
        }
        
        // 可视化已移至 GizmosVisualizationManager 统一管理
        // 此方法保留为空，避免与统一管理器冲突
    }
}

