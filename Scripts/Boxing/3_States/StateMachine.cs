using UnityEngine;
using Boxing.Commands;
using Boxing.Character;

namespace Boxing.States
{
    /// <summary>
    /// 状态机
    /// 
    /// 职责：角色状态机。管理角色的所有行为状态，负责状态的切换、更新和命令处理。
    /// 
    /// StateMachine 是角色行为系统的核心控制器，它：
    /// - 管理当前活动状态（IState）
    /// - 处理状态之间的切换（ChangeState）
    /// - 每帧更新当前状态（Update）
    /// - 处理状态中途的命令输入（OnCommand）
    /// - 提供状态查询和转换检查功能
    /// </summary>
    public class StateMachine
    {
        #region Private Fields
        
        /// <summary>
        /// 当前活动状态
        /// </summary>
        private IState _currentState;
        
        /// <summary>
        /// 宿主角色引用（用于状态可能需要访问角色信息）
        /// </summary>
        private CharacterBase _owner;
        
        /// <summary>
        /// 是否启用调试日志
        /// </summary>
        private bool _enableDebugLog = true;
        
        /// <summary>
        /// 上一个状态（用于调试和回退）
        /// </summary>
        private IState _previousState;
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// 初始化状态机
        /// </summary>
        /// <param name="owner">宿主角色</param>
        /// <param name="initialState">初始状态（可选，如果为 null 则从 Idle 开始）</param>
        public StateMachine(CharacterBase owner, IState initialState = null)
        {
            _owner = owner;
            _currentState = initialState;
            _previousState = null;
            
            if (_enableDebugLog)
            {
                Debug.Log($"[StateMachine] 初始化完成 - 宿主角色: {(_owner != null ? _owner.Name : "null")}, 初始状态: {(_currentState != null ? _currentState.GetType().Name : "null")}");
            }
            
            // 如果有初始状态，进入该状态
            if (_currentState != null)
            {
                _currentState.Enter();
            }
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 切换状态
        /// </summary>
        /// <param name="newState">要切换到的新状态</param>
        /// <returns>是否成功切换状态</returns>
        public bool ChangeState(IState newState)
        {
            // 如果新状态为空，不允许切换
            if (newState == null)
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning("[StateMachine] 尝试切换到空状态，已忽略");
                }
                return false;
            }
            
            // 如果新状态与当前状态相同，不需要切换
            if (_currentState == newState)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[StateMachine] 新状态与当前状态相同，无需切换 - {newState.GetType().Name}");
                }
                return false;
            }
            
            // 检查是否可以转换
            if (!CanTransition(newState))
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[StateMachine] 不允许从 {(_currentState != null ? _currentState.GetType().Name : "null")} 转换到 {newState.GetType().Name}");
                }
                return false;
            }
            
            // 保存当前状态为上一个状态
            _previousState = _currentState;
            
            // 退出当前状态
            if (_currentState != null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[StateMachine] 🔄 退出状态 - {_currentState.GetType().Name}");
                }
                _currentState.Exit();
            }
            
            // 切换到新状态
            _currentState = newState;
            
            if (_enableDebugLog)
            {
                Debug.Log($"[StateMachine] ▶️ 进入状态 - {_currentState.GetType().Name}");
            }
            
            // 进入新状态
            _currentState.Enter();
            
            return true;
        }
        
        /// <summary>
        /// 获取当前状态
        /// </summary>
        /// <returns>当前活动状态，如果不存在则返回 null</returns>
        public IState GetCurrentState()
        {
            return _currentState;
        }
        
        /// <summary>
        /// 获取上一个状态
        /// </summary>
        /// <returns>上一个状态，如果不存在则返回 null</returns>
        public IState GetPreviousState()
        {
            return _previousState;
        }
        
        /// <summary>
        /// 检查是否可以转换到指定状态
        /// </summary>
        /// <param name="newState">要转换到的状态</param>
        /// <returns>如果可以转换返回 true，否则返回 false</returns>
        /// <remarks>
        /// 当前实现：允许所有状态转换
        /// 后续可以根据业务需求添加转换规则（如：某些状态不能直接转换到其他状态）
        /// </remarks>
        public bool CanTransition(IState newState)
        {
            if (newState == null)
            {
                return false;
            }
            
            // 当前实现：允许所有状态转换
            // 后续可以添加状态转换规则，例如：
            // - KO 状态不能转换到其他状态
            // - 某些状态需要特定条件才能转换
            // - 状态转换表/图
            
            return true;
        }
        
        /// <summary>
        /// 检查是否可以转换到指定状态类型
        /// </summary>
        /// <typeparam name="T">状态类型</typeparam>
        /// <returns>如果可以转换返回 true</returns>
        public bool CanTransition<T>() where T : class, IState
        {
            // 这是一个辅助方法，用于类型检查
            // 实际转换规则由 CanTransition(IState) 决定
            return true;
        }
        
        /// <summary>
        /// 更新当前状态（每帧调用）
        /// </summary>
        public void Update()
        {
            if (_currentState != null)
            {
                _currentState.Update();
            }
        }
        
        /// <summary>
        /// 向当前状态发送命令（用于处理状态中途的命令输入）
        /// </summary>
        /// <param name="command">接收到的命令</param>
        public void OnCommand(ICommand command)
        {
            if (command == null)
            {
                return;
            }
            
            if (_currentState != null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[StateMachine] 📨 向状态 {_currentState.GetType().Name} 发送命令 - {command.Id}");
                }
                _currentState.OnCommand(command);
            }
            else
            {
                if (_enableDebugLog)
                {
                    Debug.LogWarning($"[StateMachine] 当前没有活动状态，无法处理命令 - {command.Id}");
                }
            }
        }
        
        /// <summary>
        /// 返回到上一个状态
        /// </summary>
        /// <returns>是否成功返回</returns>
        public bool ReturnToPreviousState()
        {
            if (_previousState != null)
            {
                return ChangeState(_previousState);
            }
            
            if (_enableDebugLog)
            {
                Debug.LogWarning("[StateMachine] 没有上一个状态可以返回");
            }
            
            return false;
        }
        
        /// <summary>
        /// 清除当前状态（用于重置或错误恢复）
        /// </summary>
        public void ClearState()
        {
            if (_currentState != null)
            {
                if (_enableDebugLog)
                {
                    Debug.Log($"[StateMachine] 🗑️ 清除当前状态 - {_currentState.GetType().Name}");
                }
                _currentState.Exit();
                _currentState = null;
            }
        }
        
        /// <summary>
        /// 检查当前状态是否为指定类型
        /// </summary>
        /// <typeparam name="T">要检查的状态类型</typeparam>
        /// <returns>如果当前状态是指定类型返回 true</returns>
        public bool IsInState<T>() where T : class, IState
        {
            return _currentState is T;
        }
        
        /// <summary>
        /// 检查当前状态是否为指定状态实例
        /// </summary>
        /// <param name="state">要检查的状态</param>
        /// <returns>如果当前状态是指定状态返回 true</returns>
        public bool IsInState(IState state)
        {
            return _currentState == state;
        }
        
        #endregion
        
        #region Public Properties
        
        /// <summary>
        /// 获取当前状态（属性形式）
        /// </summary>
        public IState CurrentState => _currentState;
        
        /// <summary>
        /// 获取上一个状态（属性形式）
        /// </summary>
        public IState PreviousState => _previousState;
        
        /// <summary>
        /// 检查是否有当前状态
        /// </summary>
        public bool HasState => _currentState != null;
        
        #endregion
    }
}

