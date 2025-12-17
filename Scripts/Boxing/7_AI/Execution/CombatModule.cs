using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;
using Boxing.Commands;
using Boxing.Character;
using Boxing.AI.Blackboard;
using Boxing.AI.CommandCreation;

namespace Boxing.AI.Execution
{
    /// <summary>
    /// 战斗执行模块
    /// 
    /// 职责：
    /// - 战斗行为原子化
    /// - 封装常用的战斗执行模式
    /// - 提供统一的战斗执行接口
    /// - 支持攻击距离校正
    /// </summary>
    public class CombatModule
    {
        private MovementModule _movementModule;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="movementModule">移动模块（可选，用于距离校正）</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public CombatModule(MovementModule movementModule = null, bool enableDebugLog = true)
        {
            _movementModule = movementModule;
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 执行攻击
        /// 创建攻击命令并加入命令队列
        /// </summary>
        /// <param name="action">攻击动作配置</param>
        /// <param name="self">自身角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <returns>攻击命令，如果创建失败则返回null</returns>
        public ICommand ExecuteAttack(ActionConfigSO action, CharacterBase self, ICommandFactory commandFactory)
        {
            if (action == null || self == null || commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[CombatModule] ⚠️ ExecuteAttack: 参数为null");
                }
                return null;
            }

            // 创建攻击命令
            ICommand attackCommand = commandFactory.CreateCommand(action);
            if (attackCommand != null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[CombatModule] ⚔️ 执行攻击: {action.name}");
                }
                return attackCommand;
            }

            if (_enableDebugLog)
            {
                Debug.LogWarning($"[CombatModule] ⚠️ ExecuteAttack: 无法创建攻击命令: {action.name}");
            }
            return null;
        }

        /// <summary>
        /// 连击跟进
        /// 根据上一个动作选择连击动作
        /// </summary>
        /// <param name="previousAction">上一个动作</param>
        /// <param name="availableActions">可用动作列表</param>
        /// <param name="self">自身角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <returns>连击命令，如果没有合适的连击动作则返回null</returns>
        public ICommand ComboFollowUp(ActionConfigSO previousAction, List<ActionConfigSO> availableActions, CharacterBase self, ICommandFactory commandFactory)
        {
            if (previousAction == null || availableActions == null || availableActions.Count == 0 || self == null || commandFactory == null)
            {
                return null;
            }

            // 简化实现：基于动作名称匹配连击动作
            // 例如：LeftHook -> RightHook, Jab -> Cross
            string previousName = previousAction.name.ToLower();

            // 简单的连击规则（可以根据实际需求扩展）
            ActionConfigSO comboAction = null;

            if (previousName.Contains("lefthook"))
            {
                // 左勾拳后可以接右勾拳或直拳
                comboAction = availableActions.Find(a => a != null && 
                    (a.name.ToLower().Contains("righthook") || a.name.ToLower().Contains("cross")));
            }
            else if (previousName.Contains("righthook"))
            {
                // 右勾拳后可以接左勾拳或直拳
                comboAction = availableActions.Find(a => a != null && 
                    (a.name.ToLower().Contains("lefthook") || a.name.ToLower().Contains("jab")));
            }
            else if (previousName.Contains("jab"))
            {
                // 刺拳后可以接直拳或勾拳
                comboAction = availableActions.Find(a => a != null && 
                    (a.name.ToLower().Contains("cross") || a.name.ToLower().Contains("hook")));
            }
            else if (previousName.Contains("cross"))
            {
                // 直拳后可以接勾拳
                comboAction = availableActions.Find(a => a != null && 
                    a.name.ToLower().Contains("hook"));
            }

            if (comboAction != null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[CombatModule] 🔗 连击跟进: {previousAction.name} -> {comboAction.name}");
                }
                return ExecuteAttack(comboAction, self, commandFactory);
            }

            if (_enableDebugLog)
            {
                Debug.Log($"[CombatModule] ⚠️ ComboFollowUp: 未找到合适的连击动作: {previousAction.name}");
            }
            return null;
        }

        /// <summary>
        /// 带距离校正的攻击执行
        /// 如果距离不合适，先调整距离再执行攻击
        /// </summary>
        /// <param name="action">攻击动作配置</param>
        /// <param name="blackboard">AI黑板</param>
        /// <param name="self">自身角色</param>
        /// <param name="opponent">对手角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <returns>如果需要调整距离，返回移动命令；如果可以直接攻击，返回攻击命令；否则返回null</returns>
        public ICommand TryExecuteAttackWithRangeAdjustment(ActionConfigSO action, AIBlackboard blackboard, CharacterBase self, CharacterBase opponent, ICommandFactory commandFactory)
        {
            if (action == null || blackboard == null || self == null || opponent == null || commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[CombatModule] ⚠️ TryExecuteAttackWithRangeAdjustment: 参数为null");
                }
                return null;
            }

            // 检查是否被打断
            if (blackboard.interrupted)
            {
                blackboard.interrupted = false; // 重置标志
                if (_enableDebugLog)
                {
                    Debug.Log("[CombatModule] ⚠️ 攻击被打断，取消距离调整");
                }
                return null;
            }

            // 计算最佳距离范围
            float idealRange = action.IdealRange;
            float rangeTolerance = action.RangeTolerance;
            float bestRangeMin = idealRange - rangeTolerance;
            float bestRangeMax = idealRange + rangeTolerance;

            float currentDist = blackboard.enemyDistance;

            // 检查距离是否在最佳范围内
            if (currentDist >= bestRangeMin && currentDist <= bestRangeMax)
            {
                // 距离合适，可以直接执行攻击
                if (_enableDebugLog)
                {
                    Debug.Log($"[CombatModule] ✅ 距离合适 ({currentDist:F2}m 在 {bestRangeMin:F2}m-{bestRangeMax:F2}m 范围内)，执行攻击: {action.name}");
                }
                return ExecuteAttack(action, self, commandFactory);
            }

            // 距离不合适，需要调整距离
            if (_movementModule == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[CombatModule] ⚠️ TryExecuteAttackWithRangeAdjustment: MovementModule未设置，无法调整距离");
                }
                return null;
            }

            // 计算目标距离（范围中点）
            float targetDistance = (bestRangeMin + bestRangeMax) / 2f;

            if (_enableDebugLog)
            {
                Debug.Log($"[CombatModule] 📏 距离不合适 ({currentDist:F2}m 不在 {bestRangeMin:F2}m-{bestRangeMax:F2}m 范围内)，调整到 {targetDistance:F2}m");
            }

            // 使用MovementModule调整距离
            ICommand moveCommand = _movementModule.MoveToDistance(targetDistance, self, opponent, commandFactory);
            return moveCommand;
        }
    }
}


