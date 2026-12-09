using Microsoft.Extensions.Caching.Memory;

namespace CustomAdoNetService.Services
{
    public class MemoryCacheService : ICacheService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly TimeSpan _defaultExpiration;

        public MemoryCacheService(IMemoryCache memoryCache, IConfiguration configuration)
        {
            _memoryCache = memoryCache;
            int seconds = configuration.GetValue<int>("CacheSettings:ExpirationSeconds", 60);
            _defaultExpiration = TimeSpan.FromSeconds(seconds);
        }

        public T? Get<T>(string key)
        {
            _memoryCache.TryGetValue(key, out T? value);
            return value;
        }

        public void Set<T>(string key, T value)
        {
            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _defaultExpiration,
                Priority = CacheItemPriority.Normal
            };
            _memoryCache.Set(key, value, options);
        }

        public void Remove(string key)
        {
            _memoryCache.Remove(key);
        }
    }
}
