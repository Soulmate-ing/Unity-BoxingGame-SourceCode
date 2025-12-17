using UnityEngine;
using Boxing.Character;
using Boxing.AI.Blackboard;

namespace Boxing.AI.Blackboard.Perception
{
    /// <summary>
    /// 距离感知器
    /// 
    /// 职责：
    /// - 感知敌人距离
    /// - 计算最佳攻击距离
    /// - 更新Blackboard中的距离相关数据
    /// 
    /// 设计原则：
    /// - 只负责"看"（写入Blackboard），不负责判断
    /// </summary>
    public class DistanceSensor
    {
        /// <summary>
        /// 更新Blackboard中的距离和环境数据
        /// 【第二阶段重构】扩展为包含距离、角度、墙壁检测
        /// </summary>
        /// <param name="blackboard">黑板</param>
        /// <param name="self">自身角色</param>
        /// <param name="opponent">对手角色</param>
        public void UpdateBlackboard(AIBlackboard blackboard, CharacterBase self, CharacterBase opponent)
        {
            if (blackboard == null || self == null || opponent == null)
            {
                return;
            }
            
            // 1. 计算敌人距离
            float distance = Vector3.Distance(self.transform.position, opponent.transform.position);
            blackboard.enemyDistance = distance;
            
            // 计算最佳攻击距离（简化：使用固定值，后续可以从配置读取）
            // TODO: 可以从AIBehaviorConfigSO读取targetAttackRange
            blackboard.bestAttackRange = 0.85f;
            
            // 2. 计算角度（self.forward 与 toEnemy 的夹角）
            Vector3 toEnemy = (opponent.transform.position - self.transform.position);
            toEnemy.y = 0; // 忽略垂直方向
            if (toEnemy.sqrMagnitude > 0.01f)
            {
                Vector3 toEnemyDir = toEnemy.normalized;
                Vector3 selfForward = self.transform.forward;
                selfForward.y = 0;
                selfForward.Normalize();
                
                // 计算角度差（0-180度）
                blackboard.angleToOpponent = Vector3.Angle(selfForward, toEnemyDir);
                
                // 同时更新朝向评分（0-1，1表示完全朝向敌人）
                blackboard.facingScore = Mathf.Clamp01(Vector3.Dot(selfForward, toEnemyDir));
            }
            else
            {
                blackboard.angleToOpponent = 0f;
                blackboard.facingScore = 0f;
            }
            
            // 3. 墙壁检测（从 SpatialSensor 搬运数据）
            if (self.Sensor != null)
            {
                blackboard.hasWallFwd = self.Sensor.IsWallFwd;
                blackboard.hasWallBack = self.Sensor.IsWallBack;
                blackboard.hasWallLeft = self.Sensor.IsWallLeft;
                blackboard.hasWallRight = self.Sensor.IsWallRight;
            }
            else
            {
                // 如果 Sensor 不可用，默认无墙
                blackboard.hasWallFwd = false;
                blackboard.hasWallBack = false;
                blackboard.hasWallLeft = false;
                blackboard.hasWallRight = false;
            }
        }
    }
}
