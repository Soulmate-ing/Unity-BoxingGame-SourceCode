/*
 * Author: chenziqiong
 * Module: Voice Input System
 * Description: OpenAI 接口封装与重试机制。
 * 提供统一的 LLM API 访问接口，处理重试和错误，与命令解析层解耦。
 */
using UnityEngine;
using System;
using System.Threading.Tasks;
using OpenAI;
using BoxingAI.Input.Data; // AINetConfigSO

namespace BoxingAI.Input.LLM
{
    /// <summary>
    /// LLM 服务（底层 LLM API 调用服务）
    /// 
    /// 职责：
    /// - 管理 OpenAI API 实例和配置
    /// - 初始化服务器路径
    /// - 提供统一的 LLM API 访问接口
    /// - 处理重试和错误
    /// 
    /// 设计要点：
    /// - 单例模式（MonoBehaviour 单例）
    /// - 专注于底层 LLM API 调用，不关心业务逻辑
    /// - 与命令解析层解耦
    /// </summary>
    public class LLMService : MonoBehaviour
    {
        #region 单例模式
        
        private static LLMService _instance;
        
        /// <summary>
        /// 单例实例
        /// </summary>
        public static LLMService Instance
        {
            get
            {
                if (_instance == null)
                {
                    // 确保 GameObject 是根对象（避免 DontDestroyOnLoad 警告）
                    GameObject go = new GameObject("LLMService");
                    _instance = go.AddComponent<LLMService>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }
        
        #endregion
        
        #region 字段和属性
        
        [Header("配置")]
        [Tooltip("AI 网络配置（服务器地址、模型等）")]
        [SerializeField] private AINetConfigSO config;
        
        [Header("调试")]
        [Tooltip("是否启用调试日志")]
        [SerializeField] private bool enableDebugLog = true;
        
        /// <summary>
        /// OpenAI API 实例
        /// </summary>
        public OpenAIApi OpenAIApi { get; private set; }
        
        /// <summary>
        /// 是否已初始化
        /// </summary>
        public bool IsInitialized { get; private set; }
        
        /// <summary>
        /// 是否已登录
        /// </summary>
        public bool IsLoggedIn { get; private set; }
        
        /// <summary>
        /// 当前用户积分（登录时获取）
        /// </summary>
        private int _currentPoints = 0;
        
        #endregion
        
        #region Unity 生命周期
        
        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            // 如果 Inspector 中配置了 config，自动初始化并登录
            if (config != null && !IsInitialized)
            {
                if (enableDebugLog)
                {
                    Debug.Log("[LLMService] 🔄 检测到 config 配置，开始自动初始化...");
                }
                
                Initialize(config);
                
                // 自动登录（使用协程）
                if (IsInitialized && !IsLoggedIn)
                {
                    StartCoroutine(AutoLoginCoroutine());
                }
            }
            else if (config == null)
            {
                // 【构建修复】尝试从 Resources 加载配置（构建后备用方案）
                AINetConfigSO loadedConfig = Resources.Load<AINetConfigSO>("Configs/6_AINetConfig/AINetConfig");
                
                if (loadedConfig != null)
                {
                    config = loadedConfig;
                    
                    if (enableDebugLog)
                    {
                        Debug.Log("[LLMService] ✅ 从 Resources 加载 AINetConfigSO 成功");
                    }
                    
                    Initialize(config);
                    
                    if (IsInitialized && !IsLoggedIn)
                    {
                        StartCoroutine(AutoLoginCoroutine());
                    }
                }
                else if (enableDebugLog)
                {
                    Debug.LogWarning("[LLMService] ⚠️ config 未配置且无法从 Resources 加载。请手动调用 Initialize(config) 或添加配置。");
                }
            }
        }
        
        #endregion
        
        #region 初始化和登录
        
        /// <summary>
        /// 自动登录协程
        /// </summary>
        private System.Collections.IEnumerator AutoLoginCoroutine()
        {
            if (enableDebugLog)
            {
                Debug.Log("[LLMService] 🔄 开始自动登录...");
            }
            
            var loginTask = AutoLoginAsync();
            
            // 等待登录完成
            yield return new WaitUntil(() => loginTask.IsCompleted);
            
            if (loginTask.IsCompletedSuccessfully && loginTask.Result)
            {
                if (enableDebugLog)
                {
                    Debug.Log("[LLMService] ✅ 自动登录成功");
                }
            }
            else
            {
                Debug.LogError("[LLMService] ❌ 自动登录失败");
            }
        }
        
        /// <summary>
        /// 初始化 LLM 服务
        /// </summary>
        public void Initialize(AINetConfigSO netConfig)
        {
            if (IsInitialized)
            {
                if (enableDebugLog)
                {
                    Debug.LogWarning("[LLMService] 已经初始化，跳过重复初始化");
                }
                return;
            }
            
            if (netConfig == null)
            {
                Debug.LogError("[LLMService] AINetConfigSO 不能为空");
                return;
            }
            
            config = netConfig;
            
            try
            {
                // 设置 OpenAI API 的静态服务器路径（必须在创建实例之前设置）
                OpenAIApi.BASE_PATH = config.BASE_PATH;
                OpenAIApi.AI_PATH = config.AI_PATH;
                OpenAIApi.USERE_PATH = config.USERE_PATH;
                
                // 初始化 OpenAI API（可以传入API Key，如果配置中有的话）
                OpenAIApi = new OpenAIApi();
                
                IsInitialized = true;
                
                if (enableDebugLog || config.enableLogging)
                {
                    Debug.Log($"[LLMService] ✅ 初始化完成 - 服务器: {config.BASE_PATH}, 模型: {config.chatModel}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LLMService] ❌ 初始化失败: {ex.Message}");
                IsInitialized = false;
            }
        }
        
        #endregion
        
        #region 登录相关方法
        
        /// <summary>
        /// 用户登录（获取 userkey，参考旧代码实现）
        /// </summary>
        /// <param name="openid">用户 OpenID（如果为空，使用设备唯一标识）</param>
        /// <param name="channel">渠道（默认 "Visitor"）</param>
        /// <returns>登录是否成功</returns>
        public async Task<bool> LoginAsync(string openid = null, string channel = "Visitor")
        {
            if (!IsInitialized)
            {
                Debug.LogError("[LLMService] 未初始化！请先调用 Initialize() 方法。");
                return false;
            }
            
            if (IsLoggedIn)
            {
                if (enableDebugLog || config.enableLogging)
                {
                    Debug.LogWarning("[LLMService] 已经登录，跳过重复登录");
                }
                return true;
            }
            
            if (string.IsNullOrEmpty(openid))
            {
                openid = UnityEngine.SystemInfo.deviceUniqueIdentifier;
            }
            
            try
            {
                // 使用 OpenAI 插件的 PerLogin 方法（参考旧代码）
                PerLoginRequest request = new PerLoginRequest();
                request.Openid = openid;
                request.Channel = channel;
                request.Token = "";
                
                if (enableDebugLog || config.enableLogging)
                {
                    Debug.Log($"[LLMService] 开始登录... OpenID: {openid}, Channel: {channel}");
                }
                
                var response = await OpenAIApi.PerLogin(request);
                
                if (response.Error == null && response.Data != null)
                {
                    // 设置 userkey（关键步骤！）
                    OpenAIApi.SetConfiguration(response.Data.Userkey, "");
                    IsLoggedIn = true;
                    
                    // 保存积分信息
                    _currentPoints = response.Data.Point;
                    
                    if (enableDebugLog || config.enableLogging)
                    {
                        #if UNITY_EDITOR
                        Debug.Log($"[LLMService] ✅ 登录成功！Userkey: {response.Data.Userkey}, 积分: {response.Data.Point}");
                        #else
                        Debug.Log($"[LLMService] ✅ 登录成功！积分: {response.Data.Point}");
                        #endif
                    }
                    
                    return true;
                }
                else
                {
                    string errorMsg = response.Error != null ? response.Error.Message : "未知错误";
                    Debug.LogError($"[LLMService] ❌ 登录失败：{errorMsg}");
                    return false;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[LLMService] ❌ 登录异常：{e.Message}\n{e.StackTrace}");
                return false;
            }
        }
        
        /// <summary>
        /// 自动登录（使用默认参数）
        /// </summary>
        public async Task<bool> AutoLoginAsync()
        {
            return await LoginAsync();
        }
        
        /// <summary>
        /// 强制登出（用于重新登录避免限流）
        /// </summary>
        public void ForceLogout()
        {
            if (enableDebugLog || config?.enableLogging == true)
            {
                Debug.Log($"[LLMService] 🚪 强制登出：登出前 IsLoggedIn={IsLoggedIn}");
            }
            
            IsLoggedIn = false;
            
            if (enableDebugLog || config?.enableLogging == true)
            {
                Debug.Log($"[LLMService] ✅ 强制登出成功：登出后 IsLoggedIn={IsLoggedIn}");
            }
        }
        
        /// <summary>
        /// 强制重新登录（跳过已登录检查，用于积分不足时换新账户）
        /// </summary>
        /// <param name="openid">新的 OpenID（如果为空，生成随机 OpenID）</param>
        /// <param name="channel">渠道（默认 "VoiceCommand"）</param>
        /// <returns>登录是否成功</returns>
        public async Task<bool> ForceLoginAsync(string openid = null, string channel = "VoiceCommand")
        {
            if (enableDebugLog || config?.enableLogging == true)
            {
                Debug.Log($"[LLMService] 🔄 ForceLoginAsync 开始，当前状态: IsLoggedIn={IsLoggedIn}");
            }
            
            // 先强制登出
            ForceLogout();
            
            // 如果未提供 openid，生成随机 OpenID（换新账户）
            if (string.IsNullOrEmpty(openid))
            {
                openid = System.Guid.NewGuid().ToString();
                if (enableDebugLog || config?.enableLogging == true)
                {
                    Debug.Log($"[LLMService] 🔄 生成新 OpenID: {openid.Substring(0, 8)}...");
                }
            }
            
            // 再重新登录
            bool result = await LoginAsync(openid, channel);
            
            if (enableDebugLog || config?.enableLogging == true)
            {
                Debug.Log($"[LLMService] 🔄 LoginAsync 完成，结果: {result}, 当前状态: IsLoggedIn={IsLoggedIn}");
            }
            
            return result;
        }
        
        /// <summary>
        /// 获取当前用户积分
        /// </summary>
        public int GetUserPoints()
        {
            return _currentPoints;
        }
        
        #endregion
        
        #region LLM API 调用
        
        /// <summary>
        /// 异步发送消息到 LLM（带智能重试机制，参考旧代码）
        /// </summary>
        /// <param name="userMessage">用户消息</param>
        /// <param name="systemPrompt">系统提示词（可选）</param>
        /// <param name="maxRetries">最大重试次数</param>
        /// <returns>LLM 响应文本</returns>
        public async Task<string> SendMessageAsync(string userMessage, string systemPrompt = null, int maxRetries = 3)
        {
            if (!IsInitialized || OpenAIApi == null)
            {
                Debug.LogError("[LLMService] 未初始化，无法发送消息");
                return null;
            }
            
            // 检查登录状态（关键！参考旧代码）
            if (!IsLoggedIn)
            {
                if (enableDebugLog || config.enableLogging)
                {
                    Debug.LogWarning("[LLMService] 未登录，尝试自动登录...");
                }
                
                bool loginSuccess = await LoginAsync();
                if (!loginSuccess)
                {
                    Debug.LogError("[LLMService] ❌ 自动登录失败，无法发送消息。请先调用 LoginAsync() 进行登录。");
                    return null;
                }
            }
            
            if (string.IsNullOrEmpty(userMessage))
            {
                Debug.LogWarning("[LLMService] 用户消息为空");
                return null;
            }
            
            // ⭐ 智能重试机制（参考旧代码）
            for (int retry = 0; retry < maxRetries; retry++)
            {
                try
                {
                    // 构建消息列表
                    var messages = new System.Collections.Generic.List<ChatMessage>();
                    
                    // 添加系统提示词（如果提供）
                    if (!string.IsNullOrEmpty(systemPrompt))
                    {
                        messages.Add(new ChatMessage { Role = "system", Content = systemPrompt });
                    }
                    
                    // 添加用户消息
                    messages.Add(new ChatMessage { Role = "user", Content = userMessage });
                    
                    // 创建请求
                    var request = new CreateChatCompletionRequest
                    {
                        Model = config.chatModel,
                        Messages = messages,
                        Temperature = config.temperature,
                        MaxTokens = config.maxTokens
                    };
                    
                    if (enableDebugLog || config.enableLogging)
                    {
                        Debug.Log($"[LLMService] 发送消息到 AI (尝试 {retry + 1}/{maxRetries}) - 模型: {config.chatModel}, 用户消息: {userMessage}");
                    }
                    
                    // 发送请求
                    var response = await OpenAIApi.CreateChatCompletion(request);
                    
                    // 检查响应
                    if (response.Choices != null && response.Choices.Count > 0)
                    {
                        string result = response.Choices[0].Message.Content?.Trim();
                        
                        if (enableDebugLog || config.enableLogging)
                        {
                            Debug.Log($"[LLMService] ✅ 收到 AI 响应: {result}");
                        }
                        
                        return result;
                    }
                    else if (!string.IsNullOrEmpty(response.Result))
                    {
                        // 某些情况下响应在 Result 字段中（AI_Expert 修改版本支持）
                        if (enableDebugLog || config.enableLogging)
                        {
                            Debug.Log($"[LLMService] ✅ 收到 AI 响应 (Result): {response.Result}");
                        }
                        return response.Result.Trim();
                    }
                    else
                    {
                        // 检查错误
                        string errorMsg = response.Error != null ? response.Error.Message : "未知错误";
                        
                        // ⭐ 检测余额不足错误（参考旧代码）
                        bool isInsufficientBalance = errorMsg.Contains("余额不足") || 
                                                      errorMsg.Contains("insufficient") || 
                                                      errorMsg.Contains("Insufficient") ||
                                                      errorMsg.Contains("积分不足") ||
                                                      errorMsg.Contains("余额不够");
                        
                        if (isInsufficientBalance && retry < maxRetries - 1)
                        {
                            if (enableDebugLog || config.enableLogging)
                            {
                                Debug.LogWarning($"[LLMService] 💡 检测到余额不足，尝试换新账户重试（剩余重试次数：{maxRetries - retry - 1}）");
                            }
                            
                            // ⭐ 智能重试：重新登录换新账户
                            bool reloginSuccess = await ForceLoginAsync();
                            
                            if (reloginSuccess)
                            {
                                int newPoints = GetUserPoints();
                                if (enableDebugLog || config.enableLogging)
                                {
                                    Debug.Log($"[LLMService] 🔄 已切换账户，当前积分: {newPoints}");
                                }
                                
                                // 等待一小段时间后重试
                                await Task.Delay(500);
                                continue; // 重试
                            }
                            else
                            {
                                Debug.LogWarning("[LLMService] ⚠️ 换号失败，将使用当前账户重试");
                                await Task.Delay(1000 * (retry + 1));
                                continue; // 重试
                            }
                        }
                        else
                        {
                            Debug.LogError($"[LLMService] ❌ API 错误: {errorMsg}");
                            if (retry < maxRetries - 1)
                            {
                                await Task.Delay(1000 * (retry + 1));
                                continue; // 重试
                            }
                            return null;
                        }
                    }
                }
                catch (Exception e)
                {
                    string errorMsg = e.Message;
                    
                    // ⭐ 检测余额不足错误（参考旧代码）
                    bool isInsufficientBalance = errorMsg.Contains("余额不足") || 
                                                  errorMsg.Contains("insufficient") || 
                                                  errorMsg.Contains("Insufficient") ||
                                                  errorMsg.Contains("积分不足") ||
                                                  errorMsg.Contains("余额不够");
                    
                    if (enableDebugLog || config.enableLogging)
                    {
                        Debug.LogWarning($"[LLMService] 请求失败（重试 {retry + 1}/{maxRetries}）: {errorMsg}");
                    }
                    
                    // ⭐ 智能重试：只有遇到余额不足且还有重试次数时，才重新登录换号
                    if (isInsufficientBalance && retry < maxRetries - 1)
                    {
                        if (enableDebugLog || config.enableLogging)
                        {
                            Debug.LogWarning($"[LLMService] 💡 检测到余额不足，尝试换新账户重试（剩余重试次数：{maxRetries - retry - 1}）");
                        }
                        
                        // ⭐ 智能重试：重新登录换新账户
                        bool reloginSuccess = await ForceLoginAsync();
                        
                        if (reloginSuccess)
                        {
                            int newPoints = GetUserPoints();
                            if (enableDebugLog || config.enableLogging)
                            {
                                Debug.Log($"[LLMService] 🔄 已切换账户，当前积分: {newPoints}");
                            }
                            
                            // 等待一小段时间后重试
                            await Task.Delay(500);
                            continue; // 重试
                        }
                        else
                        {
                            Debug.LogWarning("[LLMService] ⚠️ 换号失败，将使用当前账户重试");
                            await Task.Delay(1000 * (retry + 1));
                            continue; // 重试
                        }
                    }
                    else if (retry < maxRetries - 1)
                    {
                        // 其他错误，等待后重试
                        await Task.Delay(1000 * (retry + 1));
                        continue; // 重试
                    }
                    else
                    {
                        // 所有重试都失败
                        string errorDetails = $"[LLMService] ❌ 所有重试失败（共{maxRetries}次）\n";
                        errorDetails += $"错误类型: {e.GetType().Name}\n";
                        errorDetails += $"错误消息: {errorMsg}\n";
                        
                        Debug.LogError(errorDetails);
                        Debug.LogError($"[LLMService] 完整堆栈跟踪:\n{e.StackTrace}");
                        return null;
                    }
                }
            }
            
            return null;
        }
        
        #endregion
        
        #region 状态检查
        
        /// <summary>
        /// 检查是否可用
        /// </summary>
        public bool IsAvailable()
        {
            bool available = IsInitialized && OpenAIApi != null && config != null && IsLoggedIn;
            
            if (enableDebugLog && !available)
            {
                Debug.LogWarning($"[LLMService] ⚠️ AI 服务不可用 - IsInitialized: {IsInitialized}, OpenAIApi: {OpenAIApi != null}, config: {config != null}, IsLoggedIn: {IsLoggedIn}");
            }
            
            return available;
        }
        
        #endregion
    }
}

