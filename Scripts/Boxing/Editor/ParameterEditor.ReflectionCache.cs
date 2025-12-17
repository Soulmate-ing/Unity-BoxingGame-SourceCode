#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Boxing.Editor
{
    /// <summary>
    /// 反射缓存工具类
    /// 用于缓存常用类型的 FieldInfo，减少运行时反射调用开销
    /// </summary>
    public static class ReflectionCache
    {
        #region Private Fields

        private static readonly Dictionary<Type, Dictionary<string, FieldInfo>> s_FieldCache = 
            new Dictionary<Type, Dictionary<string, FieldInfo>>();

        private static readonly Dictionary<Type, Dictionary<string, PropertyInfo>> s_PropertyCache = 
            new Dictionary<Type, Dictionary<string, PropertyInfo>>();

        private static bool s_IsInitialized = false;

        #endregion

        #region Public Methods

        /// <summary>
        /// 初始化缓存，预加载所有常用类型的字段信息
        /// </summary>
        public static void Initialize()
        {
            if (s_IsInitialized) return;

            try
            {
                // 预加载常用类型
                PreloadType<Boxing.Character.PlayerCharacterController>();
                PreloadType<Boxing.Character.AICharacterController>();
                PreloadType<Boxing.Physics.HybridAnimationPhysicsController>();
                PreloadType<Boxing.Physics.RagdollCollisionReceiver>();
                PreloadType<Boxing.Feedback.HitReactionFeedbackSystem>();
                PreloadType<Boxing.Feedback.TimeDilationSystem>();
                PreloadType<Boxing.Feedback.DamageFlashSystem>();
                PreloadType<Boxing.Visualization.GizmosVisualizationManager>();

                s_IsInitialized = true;
                Debug.Log("[ReflectionCache] 反射缓存初始化完成");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReflectionCache] 初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取字段信息（带缓存）
        /// </summary>
        public static FieldInfo GetField(Type type, string fieldName, BindingFlags bindingFlags = BindingFlags.NonPublic | BindingFlags.Instance)
        {
            if (type == null || string.IsNullOrEmpty(fieldName))
            {
                Debug.LogWarning($"[ReflectionCache] 无效参数: type={type}, fieldName={fieldName}");
                return null;
            }

            try
            {
                // 确保已初始化
                if (!s_IsInitialized)
                {
                    Initialize();
                }

                // 检查缓存
                if (!s_FieldCache.ContainsKey(type))
                {
                    PreloadType(type);
                }

                if (s_FieldCache.TryGetValue(type, out var typeFields))
                {
                    if (typeFields.TryGetValue(fieldName, out var fieldInfo))
                    {
                        return fieldInfo;
                    }
                }

                // 缓存未命中，使用反射获取
                var field = type.GetField(fieldName, bindingFlags);
                if (field != null)
                {
                    CacheField(type, fieldName, field);
                }
                else
                {
                    Debug.LogWarning($"[ReflectionCache] 未找到字段: {type.Name}.{fieldName}");
                }

                return field;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReflectionCache] 获取字段失败: {type.Name}.{fieldName}, 错误: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 获取属性信息（带缓存）
        /// </summary>
        public static PropertyInfo GetProperty(Type type, string propertyName, BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.Instance)
        {
            if (type == null || string.IsNullOrEmpty(propertyName))
            {
                Debug.LogWarning($"[ReflectionCache] 无效参数: type={type}, propertyName={propertyName}");
                return null;
            }

            try
            {
                // 确保已初始化
                if (!s_IsInitialized)
                {
                    Initialize();
                }

                // 检查缓存
                if (!s_PropertyCache.ContainsKey(type))
                {
                    PreloadTypeProperties(type);
                }

                if (s_PropertyCache.TryGetValue(type, out var typeProperties))
                {
                    if (typeProperties.TryGetValue(propertyName, out var propertyInfo))
                    {
                        return propertyInfo;
                    }
                }

                // 缓存未命中，使用反射获取
                var property = type.GetProperty(propertyName, bindingFlags);
                if (property != null)
                {
                    CacheProperty(type, propertyName, property);
                }
                else
                {
                    Debug.LogWarning($"[ReflectionCache] 未找到属性: {type.Name}.{propertyName}");
                }

                return property;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReflectionCache] 获取属性失败: {type.Name}.{propertyName}, 错误: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 获取字段值（安全封装）
        /// </summary>
        public static T GetFieldValue<T>(object instance, string fieldName)
        {
            if (instance == null)
            {
                Debug.LogWarning("[ReflectionCache] 实例为空");
                return default(T);
            }

            try
            {
                var field = GetField(instance.GetType(), fieldName);
                if (field != null)
                {
                    var value = field.GetValue(instance);
                    if (value is T)
                    {
                        return (T)value;
                    }
                    else if (value != null)
                    {
                        return (T)Convert.ChangeType(value, typeof(T));
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReflectionCache] 获取字段值失败: {instance.GetType().Name}.{fieldName}, 错误: {ex.Message}");
            }

            return default(T);
        }

        /// <summary>
        /// 设置字段值（安全封装）
        /// </summary>
        public static bool SetFieldValue(object instance, string fieldName, object value)
        {
            if (instance == null)
            {
                Debug.LogWarning("[ReflectionCache] 实例为空");
                return false;
            }

            try
            {
                var field = GetField(instance.GetType(), fieldName);
                if (field != null)
                {
                    field.SetValue(instance, value);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReflectionCache] 设置字段值失败: {instance.GetType().Name}.{fieldName}, 错误: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// 清除缓存
        /// </summary>
        public static void ClearCache()
        {
            s_FieldCache.Clear();
            s_PropertyCache.Clear();
            s_IsInitialized = false;
            Debug.Log("[ReflectionCache] 缓存已清除");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 预加载指定类型的所有字段
        /// </summary>
        private static void PreloadType<T>()
        {
            PreloadType(typeof(T));
        }

        /// <summary>
        /// 预加载指定类型的所有字段
        /// </summary>
        private static void PreloadType(Type type)
        {
            if (type == null) return;

            try
            {
                var fields = type.GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                var typeFields = new Dictionary<string, FieldInfo>();

                foreach (var field in fields)
                {
                    typeFields[field.Name] = field;
                }

                s_FieldCache[type] = typeFields;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReflectionCache] 预加载类型失败: {type.Name}, 错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 预加载指定类型的所有属性
        /// </summary>
        private static void PreloadTypeProperties(Type type)
        {
            if (type == null) return;

            try
            {
                var properties = type.GetProperties(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                var typeProperties = new Dictionary<string, PropertyInfo>();

                foreach (var property in properties)
                {
                    typeProperties[property.Name] = property;
                }

                s_PropertyCache[type] = typeProperties;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReflectionCache] 预加载属性失败: {type.Name}, 错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 缓存字段信息
        /// </summary>
        private static void CacheField(Type type, string fieldName, FieldInfo fieldInfo)
        {
            if (!s_FieldCache.ContainsKey(type))
            {
                s_FieldCache[type] = new Dictionary<string, FieldInfo>();
            }

            s_FieldCache[type][fieldName] = fieldInfo;
        }

        /// <summary>
        /// 缓存属性信息
        /// </summary>
        private static void CacheProperty(Type type, string propertyName, PropertyInfo propertyInfo)
        {
            if (!s_PropertyCache.ContainsKey(type))
            {
                s_PropertyCache[type] = new Dictionary<string, PropertyInfo>();
            }

            s_PropertyCache[type][propertyName] = propertyInfo;
        }

        #endregion
    }
}
#endif


