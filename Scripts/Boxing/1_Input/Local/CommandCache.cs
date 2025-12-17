using System;
using System.Collections.Generic;
using System.Linq;
using BoxingAI.Input.Data;

namespace BoxingAI.Input.Local
{
    /// <summary>
    /// 命令缓存
    /// 
    /// 职责：
    /// - 缓存 AI 与匹配结果，减少重复调用
    /// - LRU / TTL 缓存策略
    /// 
    /// 输入/输出：
    /// - 输入/输出：Get/Set by cacheKey (rawText + contextHash)
    /// 
    /// 限制：
    /// - 内存有限，使用 LRU 或 TTL
    /// </summary>
    public class CommandCache
    {
        private Dictionary<string, CacheEntry> _map = new Dictionary<string, CacheEntry>();
        private LinkedList<string> _lruList = new LinkedList<string>();
        private int _maxEntries;
        private TimeSpan _ttl;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="maxEntries">最大条目数（默认100）</param>
        /// <param name="ttlSeconds">过期时间（秒，默认300，0表示不过期）</param>
        public CommandCache(int maxEntries = 100, int ttlSeconds = 300)
        {
            _maxEntries = maxEntries > 0 ? maxEntries : 100;
            _ttl = ttlSeconds > 0 ? TimeSpan.FromSeconds(ttlSeconds) : TimeSpan.MaxValue;
        }
        
        /// <summary>
        /// 生成缓存键
        /// </summary>
        public string MakeKey(string text, string contextHash = "")
        {
            string key = $"{text}|{contextHash}";
            return key.GetHashCode().ToString();
        }
        
        /// <summary>
        /// 尝试获取缓存
        /// </summary>
        public bool TryGet(string key, out CommandData data)
        {
            data = null;
            
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }
            
            if (_map.TryGetValue(key, out var entry))
            {
                if (!entry.IsExpired)
                {
                    // 更新 LRU
                    _lruList.Remove(key);
                    _lruList.AddFirst(key);
                    
                    data = entry.Data;
                    return true;
                }
                else
                {
                    // 过期，移除
                    _map.Remove(key);
                    _lruList.Remove(key);
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// 设置缓存
        /// </summary>
        public void Set(string key, CommandData data)
        {
            if (string.IsNullOrEmpty(key) || data == null)
            {
                return;
            }
            
            // 如果超过最大条目数，移除最旧的
            if (_map.Count >= _maxEntries && _lruList.Count > 0)
            {
                string oldestKey = _lruList.Last.Value;
                _map.Remove(oldestKey);
                _lruList.RemoveLast();
            }
            
            // 添加新条目
            _map[key] = new CacheEntry(data, DateTime.UtcNow + _ttl);
            
            // 更新 LRU
            if (_lruList.Contains(key))
            {
                _lruList.Remove(key);
            }
            _lruList.AddFirst(key);
        }
        
        /// <summary>
        /// 清空缓存
        /// </summary>
        public void Clear()
        {
            _map.Clear();
            _lruList.Clear();
        }
        
        /// <summary>
        /// 获取缓存统计信息
        /// </summary>
        public CacheStats GetStats()
        {
            return new CacheStats
            {
                TotalEntries = _map.Count,
                MaxEntries = _maxEntries,
                ExpiredEntries = CountExpiredEntries()
            };
        }
        
        private int CountExpiredEntries()
        {
            int count = 0;
            foreach (var entry in _map.Values)
            {
                if (entry.IsExpired)
                {
                    count++;
                }
            }
            return count;
        }
        
        /// <summary>
        /// 缓存条目
        /// </summary>
        private class CacheEntry
        {
            public CommandData Data { get; }
            public DateTime ExpireTime { get; }
            public bool IsExpired => DateTime.UtcNow > ExpireTime;
            
            public CacheEntry(CommandData data, DateTime expireTime)
            {
                Data = data;
                ExpireTime = expireTime;
            }
        }
        
        /// <summary>
        /// 缓存统计信息
        /// </summary>
        public class CacheStats
        {
            public int TotalEntries;
            public int MaxEntries;
            public int ExpiredEntries;
        }
    }
}

