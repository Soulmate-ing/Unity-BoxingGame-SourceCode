using UnityEngine;
using Boxing.Character;
using Boxing.Sensors;
using Boxing.AI.Config;
using Boxing.States;
using System.Collections.Generic;

namespace Boxing.AI.Positioning
{
    /// <summary>
    /// 移动区域碰撞检测器
    /// 
    /// 职责：
    /// - 检测两个角色的移动矩形区域是否重叠
    /// - 提供智能重规划功能，找到不重叠的目标位置
    /// 
    /// 从 UtilityAIStrategy 中拆分出的组件，减少主类复杂度
    /// </summary>
    public class MovementRegionCollisionDetector
    {
        private CharacterBase _self;
        private AIBehaviorConfigSO _behaviorConfig;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        public MovementRegionCollisionDetector(CharacterBase self, AIBehaviorConfigSO behaviorConfig, bool enableDebugLog = true)
        {
            _self = self;
            _behaviorConfig = behaviorConfig;
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 检查两个角色的移动矩形区域是否重叠
        /// </summary>
        public bool CheckMovementRegionOverlap(
            Vector3 startPos, 
            Vector3 targetPos, 
            Vector3 opponentStartPos, 
            Vector3? opponentTargetPos, 
            float characterWidth, 
            float safetyMargin)
        {
            float regionWidth = characterWidth + safetyMargin;
            float regionRadius = regionWidth * 0.5f;

            // 如果对手不在移动（opponentTargetPos 为 null），将对手视为静态圆形
            if (!opponentTargetPos.HasValue)
            {
                return CheckRectangleCircleOverlap(startPos, targetPos, regionWidth, opponentStartPos, regionRadius);
            }

            // 两个角色都在移动，进行矩形-矩形检测
            return CheckRectangleRectangleOverlap(
                startPos, targetPos, regionWidth,
                opponentStartPos, opponentTargetPos.Value, regionWidth);
        }

        /// <summary>
        /// 尝试找到不重叠的目标位置（智能重规划）
        /// </summary>
        public Vector3? TryFindAlternativeTargetPosition(
            Vector3 baseTargetPos, 
            Vector3 selfPos, 
            Vector3 enemyPos, 
            SpatialSensor sensor,
            float characterWidth,
            float safetyMargin,
            float minAttackRange,
            float maxAttackRange)
        {
            if (sensor?.Opponent == null)
            {
                return baseTargetPos;
            }

            Vector3 opponentStartPos = sensor.Opponent.position;
            Vector3? opponentTargetPos = GetOpponentTargetPosition(sensor.Opponent);

            Vector3 toEnemy = enemyPos - selfPos;
            toEnemy.y = 0;
            if (toEnemy.sqrMagnitude < 0.01f)
            {
                return null;
            }
            Vector3 toEnemyDir = toEnemy.normalized;
            Vector3 rightDir = Vector3.Cross(Vector3.up, toEnemyDir).normalized;

            // 生成候选位置列表
            List<Vector3> candidates = new List<Vector3>();

            // 1. 侧向偏移（左/右，偏移量递增：0.15m, 0.3m, 0.45m）【降低严格程度：从0.3/0.6/0.9降低到0.15/0.3/0.45】
            float[] lateralOffsets = { 0.15f, 0.3f, 0.45f };
            foreach (float offset in lateralOffsets)
            {
                candidates.Add(baseTargetPos + rightDir * offset);
                candidates.Add(baseTargetPos - rightDir * offset);
            }

            // 2. 距离调整（更远/更近，调整量：±0.1m, ±0.2m）【降低严格程度：从±0.2/±0.4降低到±0.1/±0.2】
            float[] distanceAdjustments = { 0.1f, 0.2f, -0.1f, -0.2f };
            foreach (float adjustment in distanceAdjustments)
            {
                candidates.Add(baseTargetPos + toEnemyDir * adjustment);
            }

            // 3. 组合：侧向 + 距离【降低严格程度：从0.3/0.6和±0.2降低到0.15/0.3和±0.1】
            foreach (float lateralOffset in new float[] { 0.15f, 0.3f })
            {
                foreach (float distAdjust in new float[] { 0.1f, -0.1f })
                {
                    candidates.Add(baseTargetPos + rightDir * lateralOffset + toEnemyDir * distAdjust);
                    candidates.Add(baseTargetPos - rightDir * lateralOffset + toEnemyDir * distAdjust);
                }
            }

            // 评估每个候选位置
            Vector3? bestCandidate = null;
            bool foundNonOverlapping = false;
            float minOverlapScore = float.MaxValue;

            foreach (Vector3 candidate in candidates)
            {
                Vector3 adjustedCandidate = candidate;
                adjustedCandidate.y = selfPos.y; // 保持相同高度

                // 检查候选位置是否在攻击范围内
                float candidateDist = Vector3.Distance(adjustedCandidate, enemyPos);
                if (candidateDist < minAttackRange || candidateDist > maxAttackRange)
                {
                    continue;
                }

                // 【新功能：检查候选位置是否在对手的圆形区域内】
                float opponentRadius = _behaviorConfig != null ? _behaviorConfig.characterPositionRadius : 0.3f;
                Vector3 toOpponentFromCandidate = adjustedCandidate - opponentStartPos;
                toOpponentFromCandidate.y = 0;
                float distanceToOpponentFromCandidate = toOpponentFromCandidate.magnitude;
                
                if (distanceToOpponentFromCandidate < opponentRadius)
                {
                    // 候选位置在对手的圆形区域内，跳过
                    continue;
                }

                // 检查移动区域重叠
                bool overlaps = CheckMovementRegionOverlap(
                    selfPos, adjustedCandidate, opponentStartPos, opponentTargetPos, 
                    characterWidth, safetyMargin);

                if (!overlaps)
                {
                    if (!foundNonOverlapping)
                    {
                        bestCandidate = adjustedCandidate;
                        foundNonOverlapping = true;
                    }
                }
                else if (!foundNonOverlapping)
                {
                    // 记录重叠最小的位置
                    float overlapScore = float.MaxValue;
                    if (opponentTargetPos.HasValue)
                    {
                        overlapScore = Vector3.Distance(adjustedCandidate, opponentTargetPos.Value);
                    }
                    else
                    {
                        overlapScore = Vector3.Distance(adjustedCandidate, opponentStartPos);
                    }

                    if (overlapScore < minOverlapScore)
                    {
                        minOverlapScore = overlapScore;
                        bestCandidate = candidate;
                    }
                }
            }

            if (foundNonOverlapping && bestCandidate.HasValue)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[MovementRegionCollisionDetector] ✅ 重规划成功：找到不重叠的目标位置");
                }
                return bestCandidate;
            }

            if (bestCandidate.HasValue)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[MovementRegionCollisionDetector] ⚠️ 重规划部分成功：所有候选位置都重叠，返回重叠最小的位置");
                }
                return bestCandidate;
            }

            if (_enableDebugLog)
            {
                Debug.LogWarning($"[MovementRegionCollisionDetector] ⚠️ 重规划失败：无法找到合适的目标位置");
            }
            return null;
        }

        /// <summary>
        /// 检查矩形与圆形的重叠
        /// </summary>
        private bool CheckRectangleCircleOverlap(
            Vector3 rectStart, Vector3 rectEnd, float rectWidth,
            Vector3 circleCenter, float circleRadius)
        {
            Vector3 rectDir = (rectEnd - rectStart);
            rectDir.y = 0;
            float rectLength = rectDir.magnitude;
            
            if (rectLength < 0.01f)
            {
                float dist = Vector3.Distance(rectStart, circleCenter);
                return dist < (rectWidth * 0.5f + circleRadius);
            }

            rectDir.Normalize();
            Vector3 rectRight = Vector3.Cross(Vector3.up, rectDir).normalized;
            float halfWidth = rectWidth * 0.5f;

            Vector3 toCircle = circleCenter - rectStart;
            toCircle.y = 0;
            
            float projection = Vector3.Dot(toCircle, rectDir);
            projection = Mathf.Clamp(projection, 0f, rectLength);
            
            Vector3 projectionPoint = rectStart + rectDir * projection;
            Vector3 toProjection = circleCenter - projectionPoint;
            toProjection.y = 0;
            float distToRect = toProjection.magnitude;

            return distToRect < (halfWidth + circleRadius);
        }

        /// <summary>
        /// 检查两个矩形的重叠
        /// </summary>
        private bool CheckRectangleRectangleOverlap(
            Vector3 startPos1, Vector3 targetPos1, float width1,
            Vector3 startPos2, Vector3 targetPos2, float width2)
        {
            Vector3 dir1 = (targetPos1 - startPos1);
            dir1.y = 0;
            float len1 = dir1.magnitude;
            
            Vector3 dir2 = (targetPos2 - startPos2);
            dir2.y = 0;
            float len2 = dir2.magnitude;

            if (len1 < 0.01f)
            {
                return CheckRectangleCircleOverlap(startPos2, targetPos2, width2, startPos1, width1 * 0.5f);
            }
            if (len2 < 0.01f)
            {
                return CheckRectangleCircleOverlap(startPos1, targetPos1, width1, startPos2, width2 * 0.5f);
            }

            dir1.Normalize();
            dir2.Normalize();
            
            float halfWidth1 = width1 * 0.5f;
            float halfWidth2 = width2 * 0.5f;

            Vector3 right1 = Vector3.Cross(Vector3.up, dir1).normalized;
            Vector3 corner1_1 = startPos1 + right1 * halfWidth1;
            Vector3 corner1_2 = startPos1 - right1 * halfWidth1;
            Vector3 corner1_3 = targetPos1 + right1 * halfWidth1;
            Vector3 corner1_4 = targetPos1 - right1 * halfWidth1;

            Vector3 right2 = Vector3.Cross(Vector3.up, dir2).normalized;
            Vector3 corner2_1 = startPos2 + right2 * halfWidth2;
            Vector3 corner2_2 = startPos2 - right2 * halfWidth2;
            Vector3 corner2_3 = targetPos2 + right2 * halfWidth2;
            Vector3 corner2_4 = targetPos2 - right2 * halfWidth2;

            // 计算矩形1的AABB
            float minX1 = Mathf.Min(corner1_1.x, corner1_2.x, corner1_3.x, corner1_4.x);
            float maxX1 = Mathf.Max(corner1_1.x, corner1_2.x, corner1_3.x, corner1_4.x);
            float minZ1 = Mathf.Min(corner1_1.z, corner1_2.z, corner1_3.z, corner1_4.z);
            float maxZ1 = Mathf.Max(corner1_1.z, corner1_2.z, corner1_3.z, corner1_4.z);

            // 计算矩形2的AABB
            float minX2 = Mathf.Min(corner2_1.x, corner2_2.x, corner2_3.x, corner2_4.x);
            float maxX2 = Mathf.Max(corner2_1.x, corner2_2.x, corner2_3.x, corner2_4.x);
            float minZ2 = Mathf.Min(corner2_1.z, corner2_2.z, corner2_3.z, corner2_4.z);
            float maxZ2 = Mathf.Max(corner2_1.z, corner2_2.z, corner2_3.z, corner2_4.z);

            // AABB 不相交，则矩形不相交
            if (maxX1 < minX2 || maxX2 < minX1 || maxZ1 < minZ2 || maxZ2 < minZ1)
            {
                return false;
            }

            // AABB 相交，进行更精确的检测
            Vector3 center1 = (startPos1 + targetPos1) * 0.5f;
            Vector3 center2 = (startPos2 + targetPos2) * 0.5f;
            
            Vector3 toCenter = center2 - center1;
            toCenter.y = 0;
            
            float centerDist = toCenter.magnitude;
            if (centerDist < (halfWidth1 + halfWidth2))
            {
                return true;
            }

            // 更精确的检测：检查矩形1的中心线到矩形2的最短距离
            Vector3 toCenter2 = center2 - startPos1;
            toCenter2.y = 0;
            float proj1 = Vector3.Dot(toCenter2, dir1);
            proj1 = Mathf.Clamp(proj1, -len1 * 0.5f, len1 * 0.5f);
            
            Vector3 projPoint1 = center1 + dir1 * proj1;
            Vector3 toProj1 = center2 - projPoint1;
            toProj1.y = 0;
            float dist1 = toProj1.magnitude;
            
            if (dist1 < (halfWidth1 + halfWidth2))
            {
                return true;
            }

            // 检查矩形2的中心线到矩形1的最短距离
            Vector3 toCenter1 = center1 - startPos2;
            toCenter1.y = 0;
            float proj2 = Vector3.Dot(toCenter1, dir2);
            proj2 = Mathf.Clamp(proj2, -len2 * 0.5f, len2 * 0.5f);
            
            Vector3 projPoint2 = center2 + dir2 * proj2;
            Vector3 toProj2 = center1 - projPoint2;
            toProj2.y = 0;
            float dist2 = toProj2.magnitude;
            
            return dist2 < (halfWidth1 + halfWidth2);
        }

        /// <summary>
        /// 获取对手的目标位置（如果对手也在移动状态）
        /// </summary>
        private Vector3? GetOpponentTargetPosition(Transform opponent)
        {
            if (opponent == null)
            {
                return null;
            }

            CharacterBase opponentCharacter = null;
            
            var aiController = opponent.GetComponent<AICharacterController>();
            if (aiController != null)
            {
                opponentCharacter = aiController.Character;
            }
            else
            {
                var playerController = opponent.GetComponent<PlayerCharacterController>();
                if (playerController != null)
                {
                    opponentCharacter = playerController.Character;
                }
            }

            if (opponentCharacter == null || opponentCharacter.StateMachine == null)
            {
                return null;
            }

            var opponentState = opponentCharacter.StateMachine.GetCurrentState();
            if (opponentState is MoveState moveState)
            {
                return moveState.TargetPosition;
            }

            return null;
        }
    }
}
