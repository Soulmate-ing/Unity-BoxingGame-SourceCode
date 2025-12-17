using System;

namespace Boxing.Events
{
    /// <summary>
    /// 事件总线接口
    /// 
    /// 这是 A (DamageHandler) 承诺向 B (UI) 广播事件的"频道"。
    /// 定义了事件订阅、取消订阅和发布的标准契约。
    /// </summary>
    public interface IEventBus
    {
        // =======================================================
        // I. 订阅方法 (Subscribe)
        // =======================================================
        
        /// <summary>
        /// 订阅一个事件。外部模块（如 FightHUD）调用此方法来注册
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="handler">事件处理回调</param>
        void Subscribe<T>(Action<T> handler);
        
        // =======================================================
        // II. 取消订阅方法 (Unsubscribe)
        // =======================================================
        
        /// <summary>
        /// 取消订阅。在订阅者销毁时（例如 OnDestroy()）调用，防止内存泄漏
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="handler">要移除的事件处理回调</param>
        void Unsubscribe<T>(Action<T> handler);
        
        // =======================================================
        // III. 发布方法 (Publish)
        // =======================================================
        
        /// <summary>
        /// 发布一个事件。外部模块（如 DamageHandler）调用此方法来广播
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="eventData">事件数据</param>
        void Publish<T>(T eventData);
    }
}

