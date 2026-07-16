using System.Text.Json;
using StackExchange.Redis;

namespace ServiceTemplate.Common.Caching;

public sealed class RedisCacheService(IConnectionMultiplexer redis) : ICacheService
{
    private IDatabase Db => redis.GetDatabase();

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        RedisValue value = await Db.StringGetAsync(key);
        if (!value.HasValue)
            return default;

        return JsonSerializer.Deserialize<T>((string)value!);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
    {
        string serialized = JsonSerializer.Serialize(value);
        return Db.StringSetAsync(key, serialized, expiry);
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        Db.KeyDeleteAsync(key);
}
