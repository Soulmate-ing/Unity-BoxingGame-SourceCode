using UnityEngine;

namespace BoxingAI.Input.Data
{
    /// <summary>
    /// AI 网络配置 ScriptableObject
    /// 用于配置服务器地址、API 路径、模型参数等
    /// </summary>
    [CreateAssetMenu(fileName = "AINetConfig", menuName = "BoxingAI/Input/AI Net Config")]
    public class AINetConfigSO : ScriptableObject
    {
        [Header("服务器配置")]
        [Tooltip("服务器基础地址（需要自行配置，如：http://your-server.com:port）")]
        public string BASE_PATH = "";
        
        [Tooltip("用户服务路径（用于登录等，需要自行配置）")]
        public string USERE_PATH = "";
        
        [Tooltip("AI 服务路径（用于 AI API 调用，需要自行配置）")]
        public string AI_PATH = "";
        
        [Header("模型配置")]
        [Tooltip("聊天模型名称（如：qwen-turbo, gpt-3.5-turbo）")]
        public string chatModel = "qwen-turbo";
        
        [Tooltip("温度参数（0.0-2.0，控制输出随机性）")]
        [Range(0f, 2f)]
        public float temperature = 0.3f;
        
        [Tooltip("最大 token 数（限制响应长度）")]
        public int maxTokens = 200;
        
        [Tooltip("请求超时时间（秒）")]
        public int timeoutSeconds = 30;
        
        [Header("调试")]
        [Tooltip("是否启用详细日志")]
        public bool enableLogging = true;
    }
}

