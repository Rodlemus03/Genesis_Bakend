using Microsoft.Extensions.Caching.Memory;

namespace CazuelaChapina.Api.Services;

public class CacheService(IMemoryCache cache)
{
    private readonly IMemoryCache _cache = cache;

    public T? GetOrSet<T>(string key, Func<T> factory, TimeSpan ttl)
    {
        if (_cache.TryGetValue<T>(key, out var value)) return value!;
        value = factory();
        _cache.Set(key, value, ttl);
        return value;
    }

    public void Remove(string key) => _cache.Remove(key);
}
