using System;
using System.Collections.Generic;
using Boxing.Commands;
using BoxingAI.Input.Data;
using BoxingAI.Input.Mapping;

namespace BoxingAI.Input.Core
{
    /// <summary>
    /// 命令执行器
    /// 
    /// 职责：
    /// - 处理命令执行流程
    /// - 将 CommandData 转换为 ICommand 并执行
    /// - 与 VoiceInputSystemManager 解耦，专注于命令执行逻辑
    /// </summary>
    public class CommandExecutor
    {
        private CommandFactory _commandFactory;
        private Action<ICommand> _onCommandReady;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        public CommandExecutor(CommandFactory commandFactory, Action<ICommand> onCommandReady = null)
        {
            _commandFactory = commandFactory;
            _onCommandReady = onCommandReady;
        }
        
        /// <summary>
        /// 执行命令数据列表
        /// </summary>
        /// <param name="commandDataList">命令数据列表</param>
        /// <returns>成功执行的命令数量</returns>
        public int ExecuteCommands(List<CommandData> commandDataList)
        {
            if (commandDataList == null || commandDataList.Count == 0)
            {
                return 0;
            }
            
            if (_commandFactory == null)
            {
                UnityEngine.Debug.LogError("[CommandExecutor] CommandFactory 未设置");
                return 0;
            }
            
            int successCount = 0;
            
            foreach (var cmdData in commandDataList)
            {
                try
                {
                    // 通过命令工厂创建命令
                    var command = _commandFactory.CreateCommand(cmdData.commandID, cmdData);
                    if (command != null)
                    {
                        // 触发命令就绪事件
                        _onCommandReady?.Invoke(command);
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError($"[CommandExecutor] ❌ 命令执行失败: {cmdData.commandID}, 错误: {ex.Message}");
                }
            }
            
            return successCount;
        }
        
        /// <summary>
        /// 执行单个命令数据
        /// </summary>
        /// <param name="commandData">命令数据</param>
        /// <returns>是否执行成功</returns>
        public bool ExecuteCommand(CommandData commandData)
        {
            if (commandData == null)
            {
                return false;
            }
            
            if (_commandFactory == null)
            {
                UnityEngine.Debug.LogError("[CommandExecutor] CommandFactory 未设置");
                return false;
            }
            
            try
            {
                var command = _commandFactory.CreateCommand(commandData.commandID, commandData);
                if (command != null)
                {
                    _onCommandReady?.Invoke(command);
                    return true;
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[CommandExecutor] ❌ 命令执行失败: {commandData.commandID}, 错误: {ex.Message}");
            }
            
            return false;
        }
        
        /// <summary>
        /// 设置命令就绪回调
        /// </summary>
        public void SetCommandReadyCallback(Action<ICommand> callback)
        {
            _onCommandReady = callback;
        }
    }
}

