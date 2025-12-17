using UnityEngine;
using Boxing.Data;
using Boxing.AI.Blackboard;

namespace Boxing.AI.Scoring
{
    /// <summary>
    /// 朝向评分器
    /// 
    /// 职责：
    /// - 根据角色朝向计算动作分数
    /// - 如果角色背对对手，攻击动作应该扣分
    /// - 如果角色正对对手，攻击动作应该加分
    /// 
    /// 【第二阶段重构】不再直接访问 CharacterBase，只从 Blackboard 读取数据
    /// </summary>
    public class FacingScorer
    {
        /// <summary>
        /// 计算朝向评分
        /// 【第二阶段重构】接口变更：不再接收 CharacterBase，只接收 Blackboard
        /// 角度计算已移至 DistanceSensor，这里只负责评分
        /// </summary>
        /// <param name="action">动作配置</param>
        /// <param name="blackboard">AI黑板（包含 angleToOpponent 数据）</param>
        /// <returns>朝向评分分数</returns>
        public float CalculateScore(ActionConfigSO action, AIBlackboard blackboard)
        {
            if (action == null || blackboard == null)
            {
                return 0f;
            }
            
            // 从 Blackboard 获取角度数据（已在 DistanceSensor 中计算）
            float angle = blackboard.angleToOpponent;
            
            // 如果角度差大于90度（背对），扣分
            if (angle > 90f)
            {
                // 攻击动作：背对时大幅扣分
                if (!action.IsMovement && !action.name.Contains("Block"))
                {
                    return -100f; // 背对时攻击无效，大幅扣分
                }
                
                // 移动动作：背对时轻微扣分（移动时可以调整）
                if (action.IsMovement)
                {
                    return -30f;
                }
            }
            // 如果角度差小于30度（正对），加分
            else if (angle < 30f)
            {
                // 正对对手时，攻击动作加分
                if (!action.IsMovement && !action.name.Contains("Block"))
                {
                    return 20f; // 正对时攻击更有效
                }
            }
            
            return 0f;
        }
    }
}
