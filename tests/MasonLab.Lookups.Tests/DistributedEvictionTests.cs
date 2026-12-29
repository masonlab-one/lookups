using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;

namespace MasonLab.Lookups.Tests;

/// <summary>
/// Every eviction has reached a slow distributed cache by the time it returns, even with FusionCache's background
/// distributed operations on: a second server that starts reading right after sees no evicted set.
/// </summary>
public sealed class DistributedEvictionTests
{
    public static TheoryData<string> Evictions => ["set of one scope", "set of every scope", "scope", "key", "all"];

    [Theory]
    [MemberData(nameof(Evictions))]
    public async Task An_eviction_has_reached_the_distributed_cache_when_it_returns(string eviction)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var shared = new SlowDistributedCache(TimeSpan.FromMilliseconds(400));
        var teams = new TeamProvider();
        await using var first = Server(shared, teams);
        await Lookups(first).GetScopedSetsAsync(["team"], cancellation);
        await shared.SettledAsync();

        var lookups = Lookups(first);
        await (eviction switch
        {
            "set of one scope" => lookups.InvalidateScopedAsync("team", "org-1", cancellation),
            "set of every scope" => lookups.InvalidateScopedAsync("team", cancellationToken: cancellation),
            "scope" => lookups.InvalidateScopeAsync("org-1", cancellation),
            "key" => lookups.InvalidateAsync("team", cancellation),
            _ => lookups.InvalidateAllAsync(cancellation),
        });
        await using var second = Server(shared, teams);
        await Lookups(second).GetScopedSetsAsync(["team"], cancellation);

        Assert.Equal(2, teams.Reads);
    }

    private static ServiceProvider Server(IDistributedCache shared, TeamProvider teams)
    {
        var services = new ServiceCollection();
        services.AddFusionCache()
            .WithDefaultEntryOptions(options =>
            {
                options.AllowBackgroundDistributedCacheOperations = true;
                options.AllowBackgroundBackplaneOperations = true;
            })
            .WithDistributedCache(shared)
            .WithSerializer(new FusionCacheSystemTextJsonSerializer())
            .AsHybridCache();
        services.AddSingleton<IScopedLookupProvider>(teams);
        services.AddLookups().AddScope(_ => "org-1");
        return services.BuildServiceProvider();
    }

    private static ILookups Lookups(ServiceProvider provider) =>
        provider.CreateScope().ServiceProvider.GetRequiredService<ILookups>();

    /// <summary>A distributed cache that takes a while to write, like Redis over a slow network.</summary>
    private sealed class SlowDistributedCache(TimeSpan delay) : IDistributedCache
    {
        private readonly MemoryDistributedCache _inner = new(Options.Create(new MemoryDistributedCacheOptions()));
        private int _writing;

        public async Task SettledAsync()
        {
            while (Volatile.Read(ref _writing) > 0)
            {
                await Task.Delay(20);
            }
        }

        public byte[]? Get(string key) => _inner.Get(key);

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => _inner.GetAsync(key, token);

        public void Refresh(string key) => _inner.Refresh(key);

        public Task RefreshAsync(string key, CancellationToken token = default) => _inner.RefreshAsync(key, token);

        public void Remove(string key) => WriteAsync(() => _inner.RemoveAsync(key)).GetAwaiter().GetResult();

        public Task RemoveAsync(string key, CancellationToken token = default) => WriteAsync(() => _inner.RemoveAsync(key, token));

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
            WriteAsync(() => _inner.SetAsync(key, value, options)).GetAwaiter().GetResult();

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) =>
            WriteAsync(() => _inner.SetAsync(key, value, options, token));

        private async Task WriteAsync(Func<Task> write)
        {
            Interlocked.Increment(ref _writing);
            try
            {
                await Task.Delay(delay);
                await write();
            }
            finally
            {
                Interlocked.Decrement(ref _writing);
            }
        }
    }
}
