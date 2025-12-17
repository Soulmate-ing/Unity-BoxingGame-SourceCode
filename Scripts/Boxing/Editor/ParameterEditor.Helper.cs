#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System;

namespace Boxing.Editor
{
    /// <summary>
    /// ParameterEditor 辅助类
    /// 提供通用的参数应用方法，消除代码重复
    /// </summary>
    internal static class ParameterEditorHelper
    {
        /// <summary>
        /// 通用参数应用方法
        /// </summary>
        /// <typeparam name="T">目标对象类型</typeparam>
        /// <param name="target">目标对象</param>
        /// <param name="fieldName">字段名称</param>
        /// <param name="value">要设置的值</param>
        /// <param name="systemName">系统名称（用于错误日志）</param>
        /// <returns>是否成功应用</returns>
        public static bool ApplyParameter<T>(T target, string fieldName, object value, string systemName) where T : UnityEngine.Object
        {
            if (target == null)
            {
                Debug.LogWarning($"[ParameterEditor] 目标对象为空，无法应用参数: {systemName}.{fieldName}");
                return false;
            }

            try
            {
                Undo.RecordObject(target, $"Modify {fieldName}");
                
                // 尝试使用反射缓存设置值
                if (ReflectionCache.SetFieldValue(target, fieldName, value))
                {
                    EditorUtility.SetDirty(target);
                    return true;
                }
                else
                {
                    Debug.LogWarning($"[ParameterEditor] 设置字段失败: {systemName}.{fieldName}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 应用{systemName}参数失败: {fieldName}, 错误: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 应用参数（使用 Public 绑定标志，用于 public 字段）
        /// </summary>
        public static bool ApplyPublicParameter<T>(T target, string fieldName, object value, string systemName) where T : UnityEngine.Object
        {
            if (target == null)
            {
                Debug.LogWarning($"[ParameterEditor] 目标对象为空，无法应用参数: {systemName}.{fieldName}");
                return false;
            }

            try
            {
                Undo.RecordObject(target, $"Modify {fieldName}");
                
                var field = ReflectionCache.GetField(target.GetType(), fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(target, value);
                    EditorUtility.SetDirty(target);
                    return true;
                }
                else
                {
                    Debug.LogWarning($"[ParameterEditor] 设置字段失败: {systemName}.{fieldName}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ParameterEditor] 应用{systemName}参数失败: {fieldName}, 错误: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 验证参数范围
        /// </summary>
        /// <typeparam name="T">参数类型</typeparam>
        /// <param name="value">参数值</param>
        /// <param name="errorMessage">错误消息（输出）</param>
        /// <param name="min">最小值（可选）</param>
        /// <param name="max">最大值（可选）</param>
        /// <returns>是否有效</returns>
        public static bool ValidateRange<T>(T value, out string errorMessage, T? min = null, T? max = null) where T : struct, IComparable<T>
        {
            errorMessage = string.Empty;

            if (min.HasValue && value.CompareTo(min.Value) < 0)
            {
                errorMessage = $"值 {value} 小于最小值 {min.Value}";
                return false;
            }

            if (max.HasValue && value.CompareTo(max.Value) > 0)
            {
                errorMessage = $"值 {value} 大于最大值 {max.Value}";
                return false;
            }

            return true;
        }

        /// <summary>
        /// 验证浮点数范围
        /// </summary>
        public static bool ValidateFloatRange(float value, out string errorMessage, float? min = null, float? max = null)
        {
            return ValidateRange(value, out errorMessage, min, max);
        }

        /// <summary>
        /// 验证整数范围
        /// </summary>
        public static bool ValidateIntRange(int value, out string errorMessage, int? min = null, int? max = null)
        {
            return ValidateRange(value, out errorMessage, min, max);
        }
    }
}
#endif

