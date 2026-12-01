using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Ayence.Messaging;

public sealed class Cache(IConnectionMultiplexer redis, ILogger<Cache> log)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private DateTimeOffset _lastWarning;

    public async Task<T?> GetAsync<T>(string key)
    {
        try
        {
            var v = await redis.GetDatabase().StringGetAsync(key);
            return v.IsNullOrEmpty ? default : JsonSerializer.Deserialize<T>((string)v!, Json);
        }
        catch (Exception ex) { Warn(ex); return default; }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl)
    {
        try { await redis.GetDatabase().StringSetAsync(key, JsonSerializer.Serialize(value, Json), ttl); }
        catch (Exception ex) { Warn(ex); }
    }

    public async Task<T> GetOrSetAsync<T>(string key, TimeSpan ttl, Func<Task<T>> factory)
    {
        var cached = await GetAsync<T>(key);
        if (cached is not null) return cached;
        var value = await factory();
        if (value is not null) await SetAsync(key, value, ttl);
        return value;
    }

    public async Task BumpAsync(string key)
    {
        try { await redis.GetDatabase().StringIncrementAsync(key); }
        catch (Exception ex) { Warn(ex); }
    }

    public async Task<long[]?> VersionsAsync(IReadOnlyList<string> keys)
    {
        if (keys.Count == 0) return [];
        try
        {
            var values = await redis.GetDatabase().StringGetAsync(keys.Select(k => (RedisKey)k).ToArray());
            return values.Select(v => v.IsNullOrEmpty ? 0L : (long)v).ToArray();
        }
        catch (Exception ex) { Warn(ex); return null; }
    }

    private void Warn(Exception ex)
    {
        var now = DateTimeOffset.UtcNow;
        if (now - _lastWarning < TimeSpan.FromMinutes(1)) return;
        _lastWarning = now;
        log.LogWarning(ex, "cache unavailable; serving without it");
    }
}
