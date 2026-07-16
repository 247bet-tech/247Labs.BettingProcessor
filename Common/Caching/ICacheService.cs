namespace ServiceTemplate.Common.Caching;

/// <summary>
/// Thin JSON-serializing wrapper over Redis. Inject this into handlers/stores
/// instead of <c>IConnectionMultiplexer</c> directly — it keeps serialization and
/// key handling consistent across features.
/// </summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
