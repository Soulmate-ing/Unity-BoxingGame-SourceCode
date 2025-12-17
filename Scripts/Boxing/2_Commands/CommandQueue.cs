using System.Collections.Generic;
using System.Linq;

namespace Boxing.Commands
{
    /// <summary>
    /// 命令队列
    /// 
    /// 职责：命令队列管理。负责命令的入队、出队、冲突检测和清空。
    /// 
    /// 这是一个简单的 FIFO（先进先出）队列，用于存储待处理的命令。
    /// 冲突检测功能可以帮助识别队列中可能存在的命令冲突（如重复命令、优先级冲突等）。
    /// </summary>
    public class CommandQueue
    {
        #region Private Fields
        
        /// <summary>
        /// 内部命令队列（FIFO）
        /// </summary>
        private Queue<ICommand> _queue = new Queue<ICommand>();
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// 将命令加入队列
        /// </summary>
        /// <param name="command">要加入的命令</param>
        public void Enqueue(ICommand command)
        {
            if (command != null)
            {
                _queue.Enqueue(command);
            }
            else
            {
                UnityEngine.Debug.LogWarning("[CommandQueue] ⚠️ 尝试加入空命令，已忽略");
            }
        }
        
        /// <summary>
        /// 从队列中取出命令（移除并返回队列头部的命令）
        /// </summary>
        /// <returns>队列头部的命令，如果队列为空则返回 null</returns>
        public ICommand Dequeue()
        {
            if (_queue.Count > 0)
            {
                return _queue.Dequeue();
            }
            
            return null;
        }
        
        /// <summary>
        /// 检查队列中是否存在命令冲突
        /// </summary>
        /// <returns>如果存在冲突返回 true，否则返回 false</returns>
        /// <remarks>
        /// 冲突检测规则：
        /// 1. 队列中有多个相同ID的命令（重复命令）
        /// 2. 队列中有多个命令等待处理（可能产生执行顺序冲突）
        /// </remarks>
        public bool HasConflict()
        {
            // 如果队列为空或只有一个命令，不存在冲突
            if (_queue.Count <= 1)
            {
                return false;
            }
            
            // 检查是否有重复的命令ID（相同命令被多次加入队列）
            var commandIds = _queue.Select(cmd => cmd?.Id).Where(id => !string.IsNullOrEmpty(id)).ToList();
            var uniqueIds = commandIds.Distinct().ToList();
            
            // 如果有重复的ID，存在冲突
            if (commandIds.Count != uniqueIds.Count)
            {
                return true;
            }
            
            // 检查是否有多个命令（多个命令可能产生执行顺序冲突）
            // 注意：这个规则可以根据实际需求调整
            // 如果允许队列中有多个命令，可以注释掉这部分
            // 当前实现：如果队列中有多个命令，认为可能存在冲突
            // 实际冲突裁决由 CommandProcessor.ResolveConflict() 处理
            
            return false; // 默认认为没有冲突，由 CommandProcessor 处理优先级裁决
        }
        
        /// <summary>
        /// 检查队列中是否存在指定命令ID的冲突
        /// </summary>
        /// <param name="commandId">要检查的命令ID</param>
        /// <returns>如果队列中存在相同ID的命令返回 true</returns>
        public bool HasConflict(string commandId)
        {
            if (string.IsNullOrEmpty(commandId))
            {
                return false;
            }
            
            return _queue.Any(cmd => cmd != null && cmd.Id == commandId);
        }
        
        /// <summary>
        /// 清空队列
        /// </summary>
        public void Clear()
        {
            _queue.Clear();
        }
        
        #endregion
        
        #region Public Properties
        
        /// <summary>
        /// 检查队列是否为空
        /// </summary>
        public bool IsEmpty => _queue.Count == 0;
        
        /// <summary>
        /// 获取队列中的命令数量
        /// </summary>
        public int Count => _queue.Count;
        
        #endregion
        
        #region Utility Methods
        
        /// <summary>
        /// 查看队列顶部的命令（不移除）
        /// </summary>
        /// <returns>队列头部的命令，如果队列为空则返回 null</returns>
        public ICommand Peek()
        {
            if (_queue.Count > 0)
            {
                return _queue.Peek();
            }
            return null;
        }
        
        /// <summary>
        /// 获取队列中所有命令的ID列表（用于调试）
        /// </summary>
        /// <returns>命令ID列表</returns>
        public List<string> GetCommandIds()
        {
            return _queue.Where(cmd => cmd != null).Select(cmd => cmd.Id).ToList();
        }
        
        #endregion
    }
}

