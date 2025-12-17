using System;
using System.Collections.Generic;
using Boxing.Commands;
using UnityEngine;

namespace BoxingAI.Input.Mapping
{
    /// <summary>
    /// 命令参数应用器
    /// 
    /// 职责：
    /// - 将 CommandData 中的参数应用到命令对象
    /// - 通过反射设置属性或调用方法
    /// - 与 CommandFactory 解耦，专注于参数应用逻辑
    /// </summary>
    public class CommandParameterApplier
    {
        private bool _enableDebugLog;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        public CommandParameterApplier(bool enableDebugLog = false)
        {
            _enableDebugLog = enableDebugLog;
        }
        
        /// <summary>
        /// 应用命令参数（通过反射设置属性或调用方法）
        /// </summary>
        /// <param name="command">命令对象</param>
        /// <param name="parameters">参数字典</param>
        public void ApplyParameters(ICommand command, Dictionary<string, float> parameters)
        {
            if (command == null || parameters == null || parameters.Count == 0)
            {
                return;
            }
            
            Type commandType = command.GetType();
            
            foreach (var param in parameters)
            {
                // 尝试设置属性
                var property = commandType.GetProperty(param.Key, 
                    System.Reflection.BindingFlags.Public | 
                    System.Reflection.BindingFlags.Instance | 
                    System.Reflection.BindingFlags.IgnoreCase);
                
                if (property != null && property.CanWrite && property.PropertyType == typeof(float))
                {
                    property.SetValue(command, param.Value);
                    if (_enableDebugLog)
                    {
                        Debug.Log($"[CommandParameterApplier] 设置参数: {param.Key} = {param.Value}");
                    }
                }
                else
                {
                    // 尝试调用 SetParameter 方法
                    var method = commandType.GetMethod("SetParameter",
                        System.Reflection.BindingFlags.Public | 
                        System.Reflection.BindingFlags.Instance,
                        null,
                        new[] { typeof(string), typeof(float) },
                        null);
                    
                    if (method != null)
                    {
                        method.Invoke(command, new object[] { param.Key, param.Value });
                        if (_enableDebugLog)
                        {
                            Debug.Log($"[CommandParameterApplier] 调用 SetParameter: {param.Key} = {param.Value}");
                        }
                    }
                }
            }
        }
    }
}

