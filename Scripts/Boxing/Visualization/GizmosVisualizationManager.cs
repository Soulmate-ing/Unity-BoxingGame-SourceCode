using UnityEngine;
using System.Collections.Generic;
using Boxing.Character;
using Boxing.States;
using Boxing.Sensors;
using Boxing.AI;
using Boxing.AI.Config;

namespace Boxing.Visualization
{
    /// <summary>
    /// Gizmos 可视化管理器
    /// 统一管理所有场景中的可视化绘制，支持批量开启/关闭
    /// 支持玩家和敌人的可视化
    /// </summary>
    public class GizmosVisualizationManager : MonoBehaviour
    {
        #region Singleton
        
        private static GizmosVisualizationManager _instance;
        public static GizmosVisualizationManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<GizmosVisualizationManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("GizmosVisualizationManager");
                        _instance = go.AddComponent<GizmosVisualizationManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }
        
        #endregion
        
        #region Visualization Settings
        
        [Header("可视化开关")]
        [Tooltip("是否启用所有可视化")]
        public bool enableAllVisualizations = true;
        
        [Tooltip("显示移动目标点")]
        public bool showMoveTargets = true;
        
        [Tooltip("显示移动路径")]
        public bool showMovePaths = true;
        
        [Tooltip("显示移动区域（矩形）")]
        public bool showMovementRegions = true;
        
        [Tooltip("显示攻击范围")]
        public bool showAttackRanges = true;
        
        [Tooltip("显示感知范围")]
        public bool showSensorRanges = false;
        
        [Tooltip("显示墙壁检测射线")]
        public bool showWallRays = true;
        
        [Tooltip("显示对手距离线")]
        public bool showOpponentLines = true;
        
        [Tooltip("显示AI决策信息")]
        public bool showAIDecisionInfo = false;
        
        [Header("可视化颜色")]
        public Color moveTargetColor = Color.green;
        public Color movePathColor = Color.yellow;
        public Color arrivalToleranceColor = Color.red;
        public Color movementRegionColor = new Color(1f, 0.5f, 0f, 0.3f); // 半透明橙色
        public Color attackRangeMinColor = new Color(1f, 0f, 0f, 0.2f); // 半透明红色
        public Color attackRangeMaxColor = new Color(1f, 1f, 0f, 0.2f); // 半透明黄色
        public Color sensorRangeColor = new Color(0f, 1f, 1f, 0.2f); // 半透明青色
        public Color wallRayHitColor = Color.red;
        public Color wallRaySafeColor = Color.green;
        public Color opponentLineColor = Color.magenta;
        
        [Header("可视化尺寸")]
        [Tooltip("目标点球体半径")]
        public float targetPointRadius = 0.2f;
        
        [Tooltip("到达容差范围半径")]
        public float arrivalToleranceRadius = 0.3f;
        
        [Tooltip("攻击范围线宽度")]
        public float attackRangeLineWidth = 0.05f;
        
        [Tooltip("移动区域线宽度")]
        public float movementRegionLineWidth = 0.02f;
        
        #endregion
        
        #region Unity Lifecycle
        
        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }
        
        private void OnDrawGizmos()
        {
            if (!enableAllVisualizations) return;
            
            // 绘制所有角色可视化（玩家和敌人）
            DrawAllCharacterVisualizations();
            
            // 绘制传感器可视化
            DrawSensorVisualizations();
        }
        
        #endregion
        
        #region Character Visualizations
        
        /// <summary>
        /// 绘制所有角色的可视化
        /// </summary>
        private void DrawAllCharacterVisualizations()
        {
            // 绘制玩家可视化
            var playerControllers = FindObjectsOfType<PlayerCharacterController>();
            foreach (var controller in playerControllers)
            {
                if (controller != null && controller.Character != null)
                {
                    DrawCharacterVisualization(controller.Character, controller.transform, true);
                }
            }
            
            // 绘制AI敌人可视化
            var aiControllers = FindObjectsOfType<AICharacterController>();
            foreach (var controller in aiControllers)
            {
                if (controller != null && controller.Character != null)
                {
                    DrawCharacterVisualization(controller.Character, controller.transform, false);
                }
            }
        }
        
        /// <summary>
        /// 绘制单个角色的可视化
        /// </summary>
        private void DrawCharacterVisualization(CharacterBase character, Transform characterTransform, bool isPlayer)
        {
            if (character == null || characterTransform == null || character.StateMachine == null)
            {
                return;
            }
            
            Vector3 characterPos = characterTransform.position;
            var currentState = character.StateMachine.GetCurrentState();
            
            // 绘制移动目标点和路径
            if (currentState is MoveState moveState && moveState.TargetPosition.HasValue)
            {
                Vector3 targetPos = moveState.TargetPosition.Value;
                
                if (showMoveTargets)
                {
                    DrawMoveTarget(targetPos, isPlayer);
                }
                
                if (showMovePaths)
                {
                    DrawMovePath(characterPos, targetPos, isPlayer);
                }
                
                if (showMovementRegions)
                {
                    DrawMovementRegion(characterPos, targetPos, character, isPlayer);
                }
            }
            
            // 绘制攻击范围
            if (showAttackRanges)
            {
                DrawAttackRange(characterPos, character, isPlayer);
            }
            
            // 绘制AI决策信息
            if (showAIDecisionInfo && !isPlayer)
            {
                DrawAIDecisionInfo(character, characterTransform);
            }
        }
        
        /// <summary>
        /// 绘制移动目标点
        /// </summary>
        private void DrawMoveTarget(Vector3 targetPos, bool isPlayer)
        {
            // 目标位置标记
            Gizmos.color = isPlayer ? moveTargetColor : new Color(moveTargetColor.r * 0.7f, moveTargetColor.g, moveTargetColor.b * 0.7f);
            Gizmos.DrawWireSphere(targetPos, targetPointRadius);
            
            // 到达容差范围
            Gizmos.color = arrivalToleranceColor;
            Gizmos.DrawWireSphere(targetPos, arrivalToleranceRadius);
        }
        
        /// <summary>
        /// 绘制移动路径
        /// </summary>
        private void DrawMovePath(Vector3 startPos, Vector3 targetPos, bool isPlayer)
        {
            Gizmos.color = isPlayer ? movePathColor : new Color(movePathColor.r * 0.7f, movePathColor.g * 0.7f, movePathColor.b);
            Gizmos.DrawLine(startPos, targetPos);
        }
        
        /// <summary>
        /// 绘制移动区域（矩形）
        /// </summary>
        private void DrawMovementRegion(Vector3 startPos, Vector3 targetPos, CharacterBase character, bool isPlayer)
        {
            // 获取角色宽度和安全边距（从AI配置或使用默认值）
            float characterWidth = 0.5f;
            float safetyMargin = 0.2f;
            
            // 尝试从AI配置获取（支持玩家和敌人）
            if (character.transform != null)
            {
                UtilityAIStrategy utilityAI = null;
                
                // 先尝试从 AICharacterController 获取（敌人）
                var aiController = character.transform.GetComponent<AICharacterController>();
                if (aiController != null && aiController.AIStrategy is UtilityAIStrategy aiUtilityAI)
                {
                    utilityAI = aiUtilityAI;
                }
                // 再尝试从 PlayerCharacterController 获取（玩家）
                else
                {
                    var playerController = character.transform.GetComponent<PlayerCharacterController>();
                    if (playerController != null)
                    {
                        // 通过反射获取 m_SelfDrivingAI（私有字段）
                        var field = typeof(PlayerCharacterController).GetField("m_SelfDrivingAI", 
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (field != null)
                        {
                            var selfDrivingAI = field.GetValue(playerController) as UtilityAIStrategy;
                            if (selfDrivingAI != null)
                            {
                                utilityAI = selfDrivingAI;
                            }
                        }
                    }
                }
                
                // 如果找到了 AI 策略，尝试获取距离配置
                if (utilityAI != null)
                {
                    // 通过反射获取距离配置
                    var field = typeof(UtilityAIStrategy).GetField("_behaviorConfig", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (field != null)
                    {
                        var behaviorConfig = field.GetValue(utilityAI) as AIBehaviorConfigSO;
                        if (behaviorConfig != null)
                        {
                            characterWidth = behaviorConfig.characterWidth;
                            safetyMargin = behaviorConfig.movementRegionSafetyMargin;
                        }
                    }
                }
            }
            
            float regionWidth = characterWidth + safetyMargin;
            float halfWidth = regionWidth * 0.5f;
            
            // 计算矩形方向
            Vector3 direction = (targetPos - startPos);
            direction.y = 0;
            if (direction.sqrMagnitude < 0.01f) return;
            
            direction.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
            
            // 计算矩形的四个角点
            Vector3 corner1 = startPos + right * halfWidth;
            Vector3 corner2 = startPos - right * halfWidth;
            Vector3 corner3 = targetPos + right * halfWidth;
            Vector3 corner4 = targetPos - right * halfWidth;
            
            // 绘制矩形边框
            Gizmos.color = isPlayer ? movementRegionColor : new Color(movementRegionColor.r * 0.7f, movementRegionColor.g * 0.7f, movementRegionColor.b, movementRegionColor.a);
            Gizmos.DrawLine(corner1, corner3);
            Gizmos.DrawLine(corner2, corner4);
            Gizmos.DrawLine(corner1, corner2);
            Gizmos.DrawLine(corner3, corner4);
        }
        
        /// <summary>
        /// 绘制攻击范围
        /// </summary>
        private void DrawAttackRange(Vector3 characterPos, CharacterBase character, bool isPlayer)
        {
            float minAttackRange = 0.7f;
            float maxAttackRange = 1.0f;
            float optimalRange = 0.85f;
            
            // 尝试从AI配置获取（支持玩家和敌人）
            if (character.transform != null)
            {
                UtilityAIStrategy utilityAI = null;
                
                // 先尝试从 AICharacterController 获取（敌人）
                var aiController = character.transform.GetComponent<AICharacterController>();
                if (aiController != null && aiController.AIStrategy is UtilityAIStrategy aiUtilityAI)
                {
                    utilityAI = aiUtilityAI;
                }
                // 再尝试从 PlayerCharacterController 获取（玩家）
                else
                {
                    var playerController = character.transform.GetComponent<PlayerCharacterController>();
                    if (playerController != null)
                    {
                        // 通过反射获取 m_SelfDrivingAI（私有字段）
                        var field = typeof(PlayerCharacterController).GetField("m_SelfDrivingAI", 
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (field != null)
                        {
                            var selfDrivingAI = field.GetValue(playerController) as UtilityAIStrategy;
                            if (selfDrivingAI != null)
                            {
                                utilityAI = selfDrivingAI;
                            }
                        }
                    }
                }
                
                // 如果找到了 AI 策略，尝试获取距离配置
                if (utilityAI != null)
                {
                    // 通过反射获取距离配置
                    var field = typeof(UtilityAIStrategy).GetField("_behaviorConfig", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (field != null)
                    {
                        var behaviorConfig = field.GetValue(utilityAI) as AIBehaviorConfigSO;
                        if (behaviorConfig != null)
                        {
                            minAttackRange = behaviorConfig.minAttackRange;
                            maxAttackRange = behaviorConfig.maxAttackRange;
                            optimalRange = behaviorConfig.targetAttackRange;
                        }
                    }
                }
            }
            
            // 绘制最小攻击范围（红色圆圈）
            Gizmos.color = isPlayer ? attackRangeMinColor : new Color(attackRangeMinColor.r * 0.7f, attackRangeMinColor.g, attackRangeMinColor.b, attackRangeMinColor.a);
            DrawWireCircle(characterPos, minAttackRange);
            
            // 绘制最大攻击范围（黄色圆圈）
            Gizmos.color = isPlayer ? attackRangeMaxColor : new Color(attackRangeMaxColor.r * 0.7f, attackRangeMaxColor.g * 0.7f, attackRangeMaxColor.b, attackRangeMaxColor.a);
            DrawWireCircle(characterPos, maxAttackRange);
            
            // 绘制最佳攻击距离（绿色圆圈）
            Gizmos.color = isPlayer ? moveTargetColor : new Color(moveTargetColor.r * 0.7f, moveTargetColor.g, moveTargetColor.b * 0.7f);
            DrawWireCircle(characterPos, optimalRange);
        }
        
        /// <summary>
        /// 绘制AI决策信息
        /// </summary>
        private void DrawAIDecisionInfo(CharacterBase character, Transform characterTransform)
        {
            // 这里可以添加更多AI决策相关的可视化
            // 例如：候选目标位置、评分信息等
        }
        
        #endregion
        
        #region Sensor Visualizations
        
        /// <summary>
        /// 绘制传感器可视化
        /// </summary>
        private void DrawSensorVisualizations()
        {
            var sensors = FindObjectsOfType<SpatialSensor>();
            foreach (var sensor in sensors)
            {
                if (sensor == null) continue;
                
                // 绘制墙壁检测射线
                if (showWallRays)
                {
                    DrawWallRays(sensor);
                }
                
                // 绘制对手距离线
                if (showOpponentLines && sensor.Opponent != null)
                {
                    DrawOpponentLine(sensor);
                }
            }
        }
        
        /// <summary>
        /// 绘制墙壁检测射线
        /// </summary>
        private void DrawWallRays(SpatialSensor sensor)
        {
            if (sensor.WallCheckDist <= 0) return;
            
            Vector3 origin = sensor.transform.position + Vector3.up;
            
            // 前方射线
            Gizmos.color = sensor.IsWallFwd ? wallRayHitColor : wallRaySafeColor;
            Gizmos.DrawRay(origin, sensor.transform.forward * sensor.WallCheckDist);
            
            // 后方射线
            Gizmos.color = sensor.IsWallBack ? wallRayHitColor : Color.blue;
            Gizmos.DrawRay(origin, -sensor.transform.forward * sensor.WallCheckDist);
            
            // 左侧射线
            Gizmos.color = sensor.IsWallLeft ? wallRayHitColor : Color.yellow;
            Gizmos.DrawRay(origin, -sensor.transform.right * sensor.WallCheckDist);
            
            // 右侧射线
            Gizmos.color = sensor.IsWallRight ? wallRayHitColor : Color.cyan;
            Gizmos.DrawRay(origin, sensor.transform.right * sensor.WallCheckDist);
        }
        
        /// <summary>
        /// 绘制对手距离线
        /// </summary>
        private void DrawOpponentLine(SpatialSensor sensor)
        {
            if (sensor.Opponent == null) return;
            
            Gizmos.color = opponentLineColor;
            Gizmos.DrawLine(sensor.transform.position, sensor.Opponent.position);
        }
        
        #endregion
        
        #region Helper Methods
        
        /// <summary>
        /// 绘制圆形线框
        /// </summary>
        private void DrawWireCircle(Vector3 center, float radius, int segments = 32)
        {
            if (radius <= 0) return;
            
            float angleStep = 360f / segments;
            Vector3 prevPoint = center + Vector3.forward * radius;
            
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 newPoint = center + new Vector3(Mathf.Sin(angle) * radius, 0, Mathf.Cos(angle) * radius);
                Gizmos.DrawLine(prevPoint, newPoint);
                prevPoint = newPoint;
            }
        }
        
        #endregion
    }
}

