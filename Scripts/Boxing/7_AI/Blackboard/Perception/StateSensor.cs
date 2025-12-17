using UnityEngine;
using Boxing.Character;
using Boxing.AI.Blackboard;
using Boxing.States;

namespace Boxing.AI.Blackboard.Perception
{
    /// <summary>
    /// 状态感知器
    /// 
    /// 职责：
    /// - 感知自身状态（硬直、KO、格挡等）
    /// - 更新体力、血量等状态数据
    /// - 更新动作历史和时间戳
    /// 
    /// 设计原则：
    /// - 只负责"看"（写入Blackboard），不负责判断
    /// </summary>
    public class StateSensor
    {
        /// <summary>
        /// 更新Blackboard中的状态数据
        /// </summary>
        /// <param name="blackboard">黑板</param>
        /// <param name="self">自身角色</param>
        public void UpdateBlackboard(AIBlackboard blackboard, CharacterBase self)
        {
            if (blackboard == null || self == null)
            {
                return;
            }
            
            // 1. 状态机检查
            if (self.StateMachine != null)
            {
                var currentState = self.StateMachine.GetCurrentState();
                if (currentState != null)
                {
                    blackboard.isStunned = currentState is StunState;
                    blackboard.isKO = currentState is KOState;
                    blackboard.isBlocking = currentState is BlockState;
                }
                else
                {
                    blackboard.isStunned = false;
                    blackboard.isKO = false;
                    blackboard.isBlocking = false;
                }
            }
            
            // 2. 体力更新
            if (self.StaminaSystem != null)
            {
                blackboard.stamina = self.StaminaSystem.GetStaminaPercentage();
            }
            
            // 3. 血量更新
            if (self.HealthSystem != null)
            {
                blackboard.healthPercentage = self.HealthSystem.GetHealthPercentage();
            }
            
            // 4. 移动状态检查（如果当前状态是 MoveState）
            if (self.StateMachine != null)
            {
                var currentState = self.StateMachine.GetCurrentState();
                if (currentState is MoveState moveState)
                {
                    blackboard.isMoving = true;
                    blackboard.currentTargetPosition = moveState.TargetPosition;
                }
                else
                {
                    blackboard.isMoving = false;
                    blackboard.currentTargetPosition = null;
                }
            }
        }
    }
}

