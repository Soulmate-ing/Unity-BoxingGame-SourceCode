using UnityEngine;
using Boxing.Commands;
using Boxing.Character;
using Boxing.Data;
using Boxing.Events;

namespace Boxing.States
{
    /// <summary>
    /// 防御状态
    /// 
    /// 职责：处理防御逻辑。当角色执行防御命令时，进入防御姿态，减少受到的伤害。
    /// 
    /// BlockState 是状态机中的"防御"状态，用于实现防御机制。
    /// 它的职责是高度内聚的：维持角色的防御姿态，并在防御期间提供伤害减免。
    /// 在 Enter() 时，它必须启动防御动画并发布防御状态进入事件；
    /// 在 Update() 中，它持续消耗体力并检查防御是否应该结束；
    /// 在 Exit() 时，它清理防御效果并发布防御状态退出事件。
    /// </summary>
    public class BlockState : IState
    {
        #region Private Fields
        
        /// <summary>
        /// 缓存所属角色的引用
        /// </summary>
        private CharacterBase _owner;
        
        /// <summary>
        /// 防御动作的配置数据（由 Command 传入）
        /// </summary>
        private ActionConfigSO _config;
        
        /// <summary>
        /// 跟踪防御流逝的时间
        /// </summary>
        private float _elapsedTime;
        
        /// <summary>
        /// 防御持续时间（如果为 -1，则表示持续防御直到命令结束）
        /// </summary>
        private float _blockDuration;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;
        
        /// <summary>
        /// 状态机引用（用于切换回 IdleState）
        /// </summary>
        private StateMachine _stateMachine;
        
        /// <summary>
        /// 防御伤害减免倍率（0.0-1.0，0.5 表示减少 50% 伤害）
        /// </summary>
        private float _damageReduction = 0.5f;
        
        /// <summary>
        /// 防御状态下每秒消耗的体力
        /// </summary>
        private float _staminaConsumptionPerSecond = 5.0f;
        
        /// <summary>
        /// 移动速度倍率（防御状态下移动速度会降低）
        /// </summary>
        private float _movementSpeedMultiplier = 0.3f;
        
        /// <summary>
        /// 上次体力消耗时间
        /// </summary>
        private float _lastStaminaConsumptionTime = 0f;
        
        /// <summary>
        /// 体力消耗间隔（秒）
        /// </summary>
        private float _staminaConsumptionInterval = 0.1f;
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 初始化防御状态
        /// </summary>
        /// <param name="owner">所属角色</param>
        /// <param name="config">防御动作配置数据（必须提供）</param>
        /// <param name="stateMachine">状态机引用（用于切换状态）</param>
        /// <param name="duration">防御持续时间（-1 表示持续防御直到命令结束）</param>
        /// <param name="damageReduction">防御伤害减免倍率（0.0-1.0）</param>
        /// <param name="staminaConsumptionPerSecond">每秒消耗的体力</param>
        /// <param name="movementSpeedMultiplier">移动速度倍率</param>
        public BlockState(CharacterBase owner, ActionConfigSO config, StateMachine stateMachine, 
            float duration = -1f, float damageReduction = 0.5f, float staminaConsumptionPerSecond = 5.0f, float movementSpeedMultiplier = 0.3f)
        {
            if (config == null)
            {
                Debug.LogError("[BlockState] ActionConfigSO 不能为空");
            }
            
            _owner = owner;
            _config = config;
            _stateMachine = stateMachine;
            _blockDuration = duration;
            _damageReduction = Mathf.Clamp01(damageReduction);
            _staminaConsumptionPerSecond = Mathf.Max(0f, staminaConsumptionPerSecond);
            _movementSpeedMultiplier = Mathf.Clamp01(movementSpeedMultiplier);
            _elapsedTime = 0f;
            _lastStaminaConsumptionTime = Time.time;
        }
        
        #endregion
        
        #region IState Implementation
        
        /// <summary>
        /// 状态被切换进来时执行，进行初始化和资源启动
        /// </summary>
        public void Enter()
        {
            if (_config == null)
            {
                Debug.LogError("[BlockState] 进入防御状态失败：ActionConfigSO 为空");
                return;
            }
            
            if (_owner == null)
            {
                Debug.LogError("[BlockState] 进入防御状态失败：角色引用为空");
                return;
            }
            
            // 重置计时器
            _elapsedTime = 0f;
            _lastStaminaConsumptionTime = Time.time;
            
            if (_enableDebugLog)
            {
                string durationText = _blockDuration < 0 ? "持续防御" : $"{_blockDuration}秒";
                Debug.Log($"[BlockState] 🛡️ 进入防御状态 - {_owner.Name}, 动作: {_config.name}, 持续时间: {durationText}, 伤害减免: {_damageReduction * 100:F0}%, 移动速度: {_movementSpeedMultiplier * 100:F0}%");
            }
            
            // 【核心功能】发布动作执行事件，让 PlayerCharacterController 调用 HybridController.ExecuteAction()
            // 防御状态也使用 ActionExecuteEvent 来播放防御动画
            ActionExecuteEvent actionEvent = new ActionExecuteEvent(_owner, _config);
            EventBus.Publish(actionEvent);
            
            // 【新增】发布防御状态进入事件，用于 UI 显示和移动速度限制
            BlockStateEnterEvent blockEvent = new BlockStateEnterEvent(_owner, _damageReduction, _movementSpeedMultiplier);
            EventBus.Publish(blockEvent);
            
            if (_enableDebugLog)
            {
                Debug.Log($"[BlockState] 🎬 已发布防御动作执行事件和防御状态进入事件 - 动画: {_config.AnimationName}");
            }
        }
        
        /// <summary>
        /// 状态被切换出去时执行，进行清理和资源释放
        /// </summary>
        public void Exit()
        {
            if (_owner == null)
            {
                return;
            }
            
            if (_enableDebugLog)
            {
                Debug.Log($"[BlockState] 🔄 退出防御状态 - {_owner.Name}, 已防御时间: {_elapsedTime:F2}秒");
            }
            
            // 【修复】停止动画/物理驱动，确保防御动作被正确中断
            // 发布动作停止事件
            ActionStopEvent stopEvent = new ActionStopEvent(_owner);
            EventBus.Publish(stopEvent);
            
            // 【新增】发布防御状态退出事件，用于恢复移动速度
            BlockStateExitEvent blockEvent = new BlockStateExitEvent(_owner);
            EventBus.Publish(blockEvent);
            
            if (_enableDebugLog)
            {
                Debug.Log($"[BlockState] 🛑 已发布动作停止事件和防御状态退出事件 - {_config?.name}");
            }
        }
        
        /// <summary>
        /// 每帧持续执行的逻辑，用于计时、检测和状态退出
        /// </summary>
        public void Update()
        {
            if (_config == null || _owner == null)
            {
                Debug.LogError("[BlockState] Update 失败：ActionConfigSO 或角色引用为空");
                return;
            }
            
            // 【修复问题一、问题七】多重检查，确保防御状态能够退出
            bool shouldExit = false;
            string exitReason = "";
            
            // 检查1：体力不足（提前检查，避免死循环）
            if (_owner.StaminaSystem != null && _staminaConsumptionPerSecond > 0f)
            {
                float staminaToConsume = _staminaConsumptionPerSecond * _staminaConsumptionInterval;
                float currentStamina = _owner.StaminaSystem.GetCurrentStamina();
                
                // 如果当前体力不足以支持下一次消耗，立即退出
                if (currentStamina < staminaToConsume)
                {
                    shouldExit = true;
                    exitReason = $"体力不足（当前: {currentStamina:F2}, 需要: {staminaToConsume:F2}）";
                }
            }
            
            // 检查2：体力完全耗尽
            if (!shouldExit && _owner.StaminaSystem != null && _owner.StaminaSystem.GetCurrentStamina() <= 0f)
            {
                shouldExit = true;
                exitReason = "体力完全耗尽";
            }
            
            // 检查3：持续时间结束
            if (!shouldExit && _blockDuration > 0 && _elapsedTime >= _blockDuration)
            {
                shouldExit = true;
                exitReason = "防御时间结束";
            }
            
            // 如果应该退出，立即退出
            if (shouldExit)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[BlockState] ⚠️ 退出防御状态 - {_owner.Name}, 原因: {exitReason}");
                }
                
                ReturnToIdle();
                return; // 重要：退出后不再继续执行
            }
            
            // 更新计时器
            _elapsedTime += Time.deltaTime;
            
            // 持续消耗体力
            ConsumeStamina();
            
            // 注意：如果 _blockDuration < 0，防御将持续直到被命令打断或体力耗尽
            // 防御状态下的伤害减免逻辑应该在 DamageHandler 中处理
        }
        
        /// <summary>
        /// 接收 ICommand，用于处理状态中途被打断或执行新命令的逻辑
        /// </summary>
        /// <param name="command">接收到的命令</param>
        /// <remarks>
        /// 在防御状态下，如果接收到更高优先级的命令，可能会被打断。
        /// 实际打断逻辑由 CommandProcessor 和 StateMachine 处理。
        /// </remarks>
        public void OnCommand(ICommand command)
        {
            if (command == null)
            {
                return;
            }
            
            if (_enableDebugLog)
            {
                Debug.Log($"[BlockState] 📨 在防御状态下接收到命令 - {command.Id} (优先级: {command.Priority})");
            }
            
            // 在防御状态下，命令的打断逻辑由 CommandProcessor 和 StateMachine 处理
            // 如果新命令优先级更高，StateMachine 会调用 Exit() 然后切换到新状态
        }
        
        #endregion
        
        #region Private Methods
        
        /// <summary>
        /// 持续消耗体力
        /// </summary>
        private void ConsumeStamina()
        {
            if (_staminaConsumptionPerSecond <= 0f)
            {
                return; // 不需要消耗体力
            }
            
            if (_owner == null || _owner.StaminaSystem == null)
            {
                return;
            }
            
            // 按间隔消耗体力（避免每帧都消耗）
            float currentTime = Time.time;
            if (currentTime - _lastStaminaConsumptionTime >= _staminaConsumptionInterval)
            {
                float staminaToConsume = _staminaConsumptionPerSecond * _staminaConsumptionInterval;
                
                bool consumed = _owner.StaminaSystem.Consume(staminaToConsume);
                
                if (!consumed)
                {
                    // 【修复问题一】体力不足时不再打印警告（因为 Update() 已经提前检查并退出）
                    // 这里只记录日志，不重复输出警告
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[BlockState] 💡 防御状态下体力不足，已由 Update() 处理退出 - {_owner.Name}");
                    }
                }
                else if (_enableDebugLog && (int)(currentTime * 10) % 10 == 0) // 每秒打印一次日志
                {
                    Debug.Log($"[BlockState] 💪 防御状态下消耗体力: {staminaToConsume:F2}, 剩余: {_owner.StaminaSystem.GetCurrentStamina():F1} - {_owner.Name}");
                }
                
                _lastStaminaConsumptionTime = currentTime;
            }
        }
        
        /// <summary>
        /// 切换回待机状态
        /// </summary>
        private void ReturnToIdle()
        {
            if (_stateMachine == null)
            {
                Debug.LogError("[BlockState] 无法切换回待机状态：状态机引用为空");
                
                // 【修复问题七】如果状态机为空，至少清理资源
                NotifyCommandCompleted();
                return;
            }
            
            if (_owner == null)
            {
                Debug.LogError("[BlockState] 无法切换回待机状态：角色引用为空");
                return;
            }
            
            // 创建新的 IdleState 并切换
            IdleState idleState = new IdleState(_owner);
            bool changed = _stateMachine.ChangeState(idleState);
            
            if (!changed)
            {
                // 【修复问题七】如果切换失败，强制清理防御状态
                Debug.LogWarning($"[BlockState] ⚠️ 状态切换失败，强制清理防御状态 - {_owner.Name}");
                
                // 通知 CommandProcessor 命令已完成
                NotifyCommandCompleted();
                
                // 【重要】直接调用 Exit() 清理资源
                Exit();
            }
            else
            {
                // 通知 CommandProcessor 命令已完成
                NotifyCommandCompleted();
            }
        }
        
        /// <summary>
        /// 通知 CommandProcessor 命令已完成
        /// </summary>
        private void NotifyCommandCompleted()
        {
            _owner?.CommandProcessor?.NotifyCommandCompleted();
        }
        
        #endregion
        
        #region Public Properties
        
        /// <summary>
        /// 获取已流逝的时间
        /// </summary>
        public float ElapsedTime => _elapsedTime;
        
        /// <summary>
        /// 获取防御动作配置
        /// </summary>
        public ActionConfigSO Config => _config;
        
        /// <summary>
        /// 获取防御进度（0-1，如果持续防御则返回 -1）
        /// </summary>
        public float Progress
        {
            get
            {
                if (_blockDuration < 0)
                {
                    return -1f; // 持续防御
                }
                
                if (_config == null || _blockDuration <= 0)
                {
                    return 0f;
                }
                
                return Mathf.Clamp01(_elapsedTime / _blockDuration);
            }
        }
        
        /// <summary>
        /// 获取伤害减免倍率
        /// </summary>
        public float DamageReduction => _damageReduction;
        
        /// <summary>
        /// 检查是否处于持续防御模式
        /// </summary>
        public bool IsContinuousBlock => _blockDuration < 0;
        
        /// <summary>
        /// 获取移动速度倍率
        /// </summary>
        public float MovementSpeedMultiplier => _movementSpeedMultiplier;
        
        #endregion
    }
}

