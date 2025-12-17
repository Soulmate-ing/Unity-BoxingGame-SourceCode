// File: MainThreadDispatcher.cs

using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace BoxingAI.Input.Providers.Whisper
{
    /// <summary>
    /// 简单主线程派发器。把来自后台线程的回调派发到 Unity 主线程 Update 中执行。
    /// 放到项目任意 GameObject 上（建议放到一个常驻对象）。
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class MainThreadDispatcher : MonoBehaviour
    {
        private static MainThreadDispatcher _instance;
        private static readonly ConcurrentQueue<Action> _queue = new ConcurrentQueue<Action>();

        public static MainThreadDispatcher Instance
        {
            get
            {
                if (_instance == null)
                {
                    // 尝试在场景中寻找
                    _instance = FindObjectOfType<MainThreadDispatcher>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[MainThreadDispatcher]");
                        DontDestroyOnLoad(go);
                        _instance = go.AddComponent<MainThreadDispatcher>();
                    }
                }
                return _instance;
            }
        }

        /// <summary>从任何线程安全入队一个要在主线程执行的动作。</summary>
        public static void Enqueue(Action action)
        {
            if (action == null) return;
            _queue.Enqueue(action);
        }

        private void Update()
        {
            while (_queue.TryDequeue(out var action))
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[MainThreadDispatcher] 执行主线程 Action 失败: {ex}");
                }
            }
        }

        /// <summary>
        /// 在主线程启动一个协程（用于分帧执行必须在主线程调用但可能耗时的逻辑）。
        /// 注意：传入 IEnumerator 的方法体会在主线程执行。
        /// </summary>
        public static void StartOnMainThreadCoroutine(System.Collections.IEnumerator routine)
        {
            Instance.StartCoroutine(routine);
        }
    }
}

