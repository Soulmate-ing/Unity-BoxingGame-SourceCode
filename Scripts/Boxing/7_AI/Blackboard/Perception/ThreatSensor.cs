using UnityEngine;
using Boxing.Character;
using Boxing.AI.Blackboard;

namespace Boxing.AI.Blackboard.Perception
{
    /// <summary>
    /// 威胁感知器
    /// 
    /// 职责：
    /// - 感知威胁等级（对手攻击意图、距离等）
    /// - 更新Blackboard中的威胁相关数据
    /// 
    /// 设计原则：
    /// - 只负责"看"（写入Blackboard），不负责判断
    /// </summary>
    public class ThreatSensor
    {
        /// <summary>
        /// 更新Blackboard中的威胁数据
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
            
            // 计算威胁等级（改进：基于距离、对手状态和对手血量）
            float threatLevel = 0f;
            
            // 距离越近，威胁越大
            float distance = blackboard.enemyDistance;
            if (distance < 1.5f) // 【优化】扩大威胁距离范围
            {
                threatLevel += (1.5f - distance) / 1.5f * 0.6f; // 距离越近，威胁越大（最高0.6）
            }
            
            // 【新增】对手正在攻击时，威胁大幅增加
            if (opponent.StateMachine != null)
            {
                var opponentState = opponent.StateMachine.GetCurrentState();
                if (opponentState != null)
                {
                    // 检查是否为攻击状态（通过类型名判断，避免直接依赖）
                    string stateTypeName = opponentState.GetType().Name;
                    if (stateTypeName.Contains("Attack") || stateTypeName.Contains("Combat"))
                    {
                        threatLevel += 0.4f; // 对手正在攻击，威胁大幅增加
                    }
                }
            }
            
            // 【新增】对手血量高时，威胁增加（对手越强，威胁越大）
            if (opponent.HealthSystem != null)
            {
                float opponentHealth = opponent.HealthSystem.GetHealthPercentage();
                threatLevel += opponentHealth * 0.2f; // 对手血量越高，威胁越大（最高0.2）
            }
            
            // 对手移动速度快时，威胁增加
            // 注意：CharacterBase没有直接访问Rigidbody，需要通过Transform计算速度
            // 简化处理：暂时不计算速度，后续可以通过其他方式获取
            // TODO: 如果需要速度信息，可以通过Transform位置变化计算，或从其他系统获取
            
            blackboard.threatLevel = Mathf.Clamp01(threatLevel);
            
            // 更新目标速度（简化：暂时设为零，后续可以通过位置变化计算）
            blackboard.targetVelocity = Vector3.zero;
        }
    }
}
