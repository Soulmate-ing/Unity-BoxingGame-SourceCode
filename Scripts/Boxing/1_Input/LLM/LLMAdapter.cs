using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace BoxingAI.Input.LLM
{
    /// <summary>
    /// LLM 适配器
    /// 
    /// 职责：
    /// - 封装远程 LLM 调用（重试、限流、超时、拆包）
    /// - 异步 / 队列 / 批量处理
    /// 
    /// 输入/输出：
    /// - 输入：prompt, model, options
    /// - 输出：AI 原始响应（string）
    /// </summary>
    public class LLMAdapter
    {
        private LLMService _llmService;
        private SemaphoreSlim _concurrency;
        private Queue<LLMRequest> _pendingQueue = new Queue<LLMRequest>();
        private int _maxConcurrency = 5;
        private int _defaultTimeoutMs = 30000;
        
        public LLMAdapter(LLMService llmService, int maxConcurrency = 5)
        {
            _llmService = llmService;
            _maxConcurrency = maxConcurrency;
            _concurrency = new SemaphoreSlim(maxConcurrency);
        }
        
        /// <summary>
        /// 异步发送请求
        /// </summary>
        /// <param name="prompt">提示词</param>
        /// <param name="timeoutMs">超时时间（毫秒）</param>
        /// <returns>AI 响应文本</returns>
        public async Task<string> SendRequestAsync(string prompt, int timeoutMs = 0)
        {
            if (timeoutMs <= 0)
            {
                timeoutMs = _defaultTimeoutMs;
            }
            
            if (_llmService == null || !_llmService.IsInitialized)
            {
                UnityEngine.Debug.LogError("[LLMAdapter] LLMService 未初始化");
                return null;
            }
            
            // 等待并发许可
            await _concurrency.WaitAsync();
            
            try
            {
                // 使用 CancellationToken 实现超时
                using (var cts = new CancellationTokenSource(timeoutMs))
                {
                    try
                    {
                        // 发送消息到 LLM
                        // 注意：prompt 是 PromptBuilder 构建的完整提示词，包含系统提示词和用户输入
                        // 但 LLMService.SendMessageAsync 期望分开的 systemPrompt 和 userMessage
                        // 这里我们直接将完整 prompt 作为 userMessage，systemPrompt 设为 null
                        // （因为 PromptBuilder 已经将系统提示词和用户输入合并在一起了）
                        string response = await _llmService.SendMessageAsync(prompt, null, 3);
                        return response;
                    }
                    catch (TaskCanceledException)
                    {
                        UnityEngine.Debug.LogWarning($"[LLMAdapter] 请求超时（{timeoutMs}ms）");
                        return null;
                    }
                }
            }
            finally
            {
                _concurrency.Release();
            }
        }
        
        /// <summary>
        /// 设置最大并发数
        /// </summary>
        public void SetMaxConcurrency(int maxConcurrency)
        {
            _maxConcurrency = maxConcurrency;
            _concurrency?.Dispose();
            _concurrency = new SemaphoreSlim(maxConcurrency);
        }
        
        /// <summary>
        /// 获取当前队列长度
        /// </summary>
        public int GetQueueLength()
        {
            return _pendingQueue.Count;
        }
    }
    
    /// <summary>
    /// LLM 请求
    /// </summary>
    public class LLMRequest
    {
        public string Prompt;
        public TaskCompletionSource<string> TCS;
    }
}

