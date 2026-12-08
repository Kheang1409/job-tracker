using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JobTracker.SharedKernel.Extensions;

public static class CachingServiceCollectionExtensions
{
    public static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var useRedis = configuration.GetValue<bool>("Caching:UseRedis", false);

        if (useRedis)
        {
            var redisConnection = configuration.GetConnectionString("Redis")
                ?? throw new InvalidOperationException("Redis connection string is required when UseRedis is true");

            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = configuration.GetValue<string>("Caching:InstanceName", "JobTracker:");
            });
        }
        else
        {
            services.AddMemoryCache(options =>
            {
                options.SizeLimit = configuration.GetValue<long>("Caching:MemoryCacheSizeLimit", 100_000_000); // 100MB
            });
        }

        services.AddSingleton<ICacheService, CacheService>();

        return services;
    }
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
}

internal sealed class CacheService : ICacheService
{
    private readonly IDistributedCache? _distributedCache;
    private readonly IMemoryCache? _memoryCache;
    private readonly bool _useDistributedCache;

    public CacheService(IDistributedCache? distributedCache = null, IMemoryCache? memoryCache = null)
    {
        _distributedCache = distributedCache;
        _memoryCache = memoryCache;
        _useDistributedCache = distributedCache != null;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        if (_useDistributedCache && _distributedCache != null)
        {
            var bytes = await _distributedCache.GetAsync(key, cancellationToken);
            if (bytes == null) return default;

            var json = System.Text.Encoding.UTF8.GetString(bytes);
            return System.Text.Json.JsonSerializer.Deserialize<T>(json);
        }
        else if (_memoryCache != null)
        {
            if (_memoryCache.TryGetValue(key, out var value))
                return (T?)value;
            return default;
        }

        return default;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
    {
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiry ?? TimeSpan.FromMinutes(30)
        };

        if (_useDistributedCache && _distributedCache != null)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(value);
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);
            await _distributedCache.SetAsync(key, bytes, options, cancellationToken);
        }
        else if (_memoryCache != null)
        {
            var memoryOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiry ?? TimeSpan.FromMinutes(30),
                Size = EstimateSize(value)
            };
            _memoryCache.Set(key, value, memoryOptions);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        if (_useDistributedCache && _distributedCache != null)
        {
            await _distributedCache.RemoveAsync(key, cancellationToken);
        }
        else if (_memoryCache != null)
        {
            _memoryCache.Remove(key);
        }
    }

    public Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        // For distributed cache, we can't easily remove by prefix without scanning
        // For memory cache, we could implement this with a tracking dictionary
        // This is a simplified implementation
        return Task.CompletedTask;
    }

    private static long EstimateSize<T>(T value)
    {
        if (value == null) return 0;
        var json = System.Text.Json.JsonSerializer.Serialize(value);
        return json.Length;
    }
}