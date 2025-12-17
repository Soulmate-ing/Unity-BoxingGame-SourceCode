using System;
using System.Collections.Generic;

namespace Boxing.Events
{
    /// <summary>
    /// 事件总线核心实现
    /// 
    /// EventBus 这是事件总线的核心实现。
    /// 它使用一个静态字典来存储事件类型（Type）和所有订阅了该事件的回调方法（Delegate）。
    /// 
    /// 这是一个静态类，不需要继承 MonoBehaviour，全局可访问。
    /// 这是 A (DamageHandler) 承诺向 B (UI) 广播事件的"频道"。
    /// </summary>
    public static class EventBus
    {
        // =======================================================
        // 核心数据：存储所有订阅的回调
        // =======================================================
        
        /// <summary>
        /// 键(Key): 事件的类型 (例如 typeof(HitEvent))
        /// 值(Value): 订阅该事件的所有方法
        /// </summary>
        private static Dictionary<Type, Delegate> _subscribers = new Dictionary<Type, Delegate>();
        
        // =======================================================
        // I. 订阅方法 (Subscribe)
        // =======================================================
        
        /// <summary>
        /// 订阅一个事件。外部模块（如 FightHUD）调用此方法来注册
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="handler">事件处理回调</param>
        public static void Subscribe<T>(Action<T> handler)
        {
            Type eventType = typeof(T);
            if (_subscribers.ContainsKey(eventType))
            {
                // 将新的回调方法添加到现有的委托链中
                _subscribers[eventType] = Delegate.Combine(_subscribers[eventType], handler);
            }
            else
            {
                _subscribers[eventType] = handler;
            }
        }
        
        // =======================================================
        // II. 取消订阅方法 (Unsubscribe)
        // =======================================================
        
        /// <summary>
        /// 取消订阅。在订阅者销毁时（例如 OnDestroy()）调用，防止内存泄漏
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="handler">要移除的事件处理回调</param>
        public static void Unsubscribe<T>(Action<T> handler)
        {
            Type eventType = typeof(T);
            if (_subscribers.TryGetValue(eventType, out Delegate existingHandler))
            {
                _subscribers[eventType] = Delegate.Remove(existingHandler, handler);
            }
        }
        
        // =======================================================
        // III. 发布方法 (Publish)
        // =======================================================
        
        /// <summary>
        /// 发布一个事件。外部模块（如 DamageHandler）调用此方法来广播
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="eventData">事件数据</param>
        public static void Publish<T>(T eventData)
        {
            Type eventType = typeof(T);
            if (_subscribers.TryGetValue(eventType, out Delegate existingHandler))
            {
                // 将委托转换为正确的 Action 类型并调用
                // 这将触发所有订阅了此事件的方法
                (existingHandler as Action<T>)?.Invoke(eventData);
            }
        }
    }
}

