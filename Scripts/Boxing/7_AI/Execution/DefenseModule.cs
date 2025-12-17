using UnityEngine;
using System.Collections.Generic;
using Boxing.Data;
using Boxing.Commands;
using Boxing.Character;
using Boxing.AI.CommandCreation;

namespace Boxing.AI.Execution
{
    /// <summary>
    /// 防御执行模块
    /// 
    /// 职责：
    /// - 防御行为原子化
    /// - 封装常用的防御执行模式
    /// - 提供统一的防御执行接口
    /// - 与CombatModule和MovementModule协作
    /// </summary>
    public class DefenseModule
    {
        private List<ActionConfigSO> _availableActions;
        private CombatModule _combatModule;
        private MovementModule _movementModule;
        private bool _enableDebugLog;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="availableActions">可用动作列表（用于查找防御动作）</param>
        /// <param name="combatModule">战斗模块（可选，用于反击）</param>
        /// <param name="movementModule">移动模块（可选，用于闪避）</param>
        /// <param name="enableDebugLog">是否启用调试日志</param>
        public DefenseModule(List<ActionConfigSO> availableActions, CombatModule combatModule = null, MovementModule movementModule = null, bool enableDebugLog = true)
        {
            _availableActions = availableActions ?? new List<ActionConfigSO>();
            _combatModule = combatModule;
            _movementModule = movementModule;
            _enableDebugLog = enableDebugLog;
        }

        /// <summary>
        /// 格挡
        /// 查找Block动作配置并创建防御命令
        /// </summary>
        /// <param name="self">自身角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <returns>防御命令，如果创建失败则返回null</returns>
        public ICommand Block(CharacterBase self, ICommandFactory commandFactory)
        {
            if (self == null || commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DefenseModule] ⚠️ Block: 参数为null");
                }
                return null;
            }

            // 查找Block动作配置
            ActionConfigSO blockAction = FindDefenseAction("Block");
            if (blockAction == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DefenseModule] ⚠️ Block: 未找到Block动作配置");
                }
                return null;
            }

            // 创建防御命令
            ICommand blockCommand = commandFactory.CreateCommand(blockAction);
            if (blockCommand != null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[DefenseModule] 🛡️ 格挡: {blockAction.name}");
                }
                return blockCommand;
            }

            return null;
        }

        /// <summary>
        /// 闪避
        /// 创建侧移命令
        /// </summary>
        /// <param name="direction">闪避方向（世界坐标）</param>
        /// <param name="self">自身角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <returns>移动命令，如果创建失败则返回null</returns>
        public ICommand Dodge(Vector3 direction, CharacterBase self, ICommandFactory commandFactory)
        {
            if (self == null || commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DefenseModule] ⚠️ Dodge: 参数为null");
                }
                return null;
            }

            // 优先使用MovementModule（如果可用）
            if (_movementModule != null)
            {
                ICommand dodgeCommand = _movementModule.Strafe(direction, self, commandFactory, 0.5f);
                if (dodgeCommand != null)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[DefenseModule] 🏃 闪避: 方向 {direction}");
                    }
                    return dodgeCommand;
                }
            }

            // 降级方案：查找Dodge动作配置
            ActionConfigSO dodgeAction = FindDefenseAction("Dodge");
            if (dodgeAction != null)
            {
                ICommand dodgeCommand = commandFactory.CreateCommand(dodgeAction);
                if (dodgeCommand != null)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[DefenseModule] 🏃 闪避: {dodgeAction.name}");
                    }
                    return dodgeCommand;
                }
            }

            if (_enableDebugLog)
            {
                Debug.LogWarning("[DefenseModule] ⚠️ Dodge: 无法创建闪避命令");
            }
            return null;
        }

        /// <summary>
        /// 反击
        /// 执行反击攻击
        /// </summary>
        /// <param name="counterAction">反击动作配置</param>
        /// <param name="self">自身角色</param>
        /// <param name="commandFactory">命令工厂</param>
        /// <returns>攻击命令，如果创建失败则返回null</returns>
        public ICommand Counter(ActionConfigSO counterAction, CharacterBase self, ICommandFactory commandFactory)
        {
            if (counterAction == null || self == null || commandFactory == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[DefenseModule] ⚠️ Counter: 参数为null");
                }
                return null;
            }

            // 优先使用CombatModule（如果可用）
            if (_combatModule != null)
            {
                ICommand counterCommand = _combatModule.ExecuteAttack(counterAction, self, commandFactory);
                if (counterCommand != null)
                {
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[DefenseModule] ⚔️ 反击: {counterAction.name}");
                    }
                    return counterCommand;
                }
            }

            // 降级方案：直接创建攻击命令
            ICommand attackCommand = commandFactory.CreateCommand(counterAction);
            if (attackCommand != null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[DefenseModule] ⚔️ 反击: {counterAction.name}");
                }
                return attackCommand;
            }

            return null;
        }

        /// <summary>
        /// 查找防御动作配置
        /// </summary>
        /// <param name="actionName">动作名称（如"Block"、"Dodge"、"Defense"）</param>
        /// <returns>防御动作配置，如果未找到则返回null</returns>
        private ActionConfigSO FindDefenseAction(string actionName)
        {
            if (string.IsNullOrEmpty(actionName) || _availableActions == null)
            {
                return null;
            }

            string searchName = actionName.ToLower();

            foreach (var action in _availableActions)
            {
                if (action == null)
                {
                    continue;
                }

                string actionNameLower = action.name.ToLower();

                // 检查动作名称是否包含搜索关键词
                if (actionNameLower.Contains(searchName))
                {
                    return action;
                }
            }

            return null;
        }
    }
}


