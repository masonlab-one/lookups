using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;

namespace MasonLab.Lookups.Tests;

/// <summary>
/// One server has read a scoped set and is still writing it to the shared cache when another server evicts it. The
/// late write must not bring the old set back: a third server that reads afterwards gets the new one. Runs against an
/// in-memory distributed cache, and against Redis when <c>LOOKUPS_TEST_REDIS</c> names one (such as
/// <c>localhost:6379</c>); CI always sets it.
/// </summary>
public sealed class EvictionRaceTests
{
    private const string RedisVariable = "LOOKUPS_TEST_REDIS";

    public static TheoryData<string> Caches => ["memory", "redis"];

    [Theory]
    [MemberData(nameof(Caches))]
    public async Task A_write_still_in_flight_does_not_bring_an_evicted_scoped_set_back(string cache)
    {
        var redis = Environment.GetEnvironmentVariable(RedisVariable);
        if (cache == "redis" && string.IsNullOrEmpty(redis))
        {
            Assert.False(Environment.GetEnvironmentVariable("CI") == "true", $"CI must set {RedisVariable}.");
            Assert.Skip($"Set {RedisVariable} to run against Redis.");
        }
        var cancellation = TestContext.Current.CancellationToken;
        var prefix = $"race-{Guid.NewGuid():N}";
        IDistributedCache inner = cache == "redis"
            ? new RedisCache(Options.Create(new RedisCacheOptions { Configuration = redis, InstanceName = prefix + ":" }))
            : new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var shared = new HeldWriteCache(inner, "scope:org-1:team");
        var teams = new VersionedTeams();
        await using var loading = Server(shared, teams, prefix);
        await using var evicting = Server(shared, teams, prefix);
        await using var later = Server(shared, teams, prefix);

        var read = Lookups(loading).GetScopedSetsAsync(["team"], cancellation);
        await shared.WriteHeld.WaitAsync(cancellation);
        teams.Version = 2;
        await Lookups(evicting).InvalidateScopedAsync("team", "org-1", cancellation);
        shared.Release();
        await read;
        await shared.SettledAsync();
        var after = await Lookups(later).GetScopedSetsAsync(["team"], cancellation);

        Assert.Equal("team v2", after.Catalogue!.Sets[0].Entries[0].Label);
    }

    private static ServiceProvider Server(IDistributedCache shared, VersionedTeams teams, string prefix)
    {
        var services = new ServiceCollection();
        services.AddFusionCache()
            .WithDefaultEntryOptions(options => options.AllowBackgroundDistributedCacheOperations = false)
            .WithDistributedCache(shared)
            .WithSerializer(new FusionCacheSystemTextJsonSerializer())
            .AsHybridCache();
        services.AddSingleton<IScopedLookupProvider>(teams);
        services.AddLookups(options => options.CachePrefix = prefix).AddScope(_ => "org-1");
        return services.BuildServiceProvider();
    }

    private static ILookups Lookups(ServiceProvider provider) =>
        provider.CreateScope().ServiceProvider.GetRequiredService<ILookups>();

    /// <summary>The team set, labelled with a version the test moves on.</summary>
    private sealed class VersionedTeams : IScopedLookupProvider
    {
        public int Version { get; set; } = 1;

        public IReadOnlyCollection<string> Keys => ["team"];

        public Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, string scope, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LookupEntry>>([new LookupEntry("1", key, $"{key} v{Version}")]);
    }

    /// <summary>A shared cache that holds back the first write of one entry until the test lets it through.</summary>
    private sealed class HeldWriteCache(IDistributedCache inner, string heldKey) : IDistributedCache
    {
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _held;
        private int _writing;

        public SemaphoreSlim WriteHeld { get; } = new(0);

        public void Release() => _release.TrySetResult();

        public async Task SettledAsync()
        {
            while (Volatile.Read(ref _writing) > 0)
            {
                await Task.Delay(20);
            }
        }

        public byte[]? Get(string key) => inner.Get(key);

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => inner.GetAsync(key, token);

        public void Refresh(string key) => inner.Refresh(key);

        public Task RefreshAsync(string key, CancellationToken token = default) => inner.RefreshAsync(key, token);

        public void Remove(string key) => inner.Remove(key);

        public Task RemoveAsync(string key, CancellationToken token = default) => inner.RemoveAsync(key, token);

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
            SetAsync(key, value, options).GetAwaiter().GetResult();

        public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            Interlocked.Increment(ref _writing);
            try
            {
                if (key.Contains(heldKey, StringComparison.Ordinal) && Interlocked.Exchange(ref _held, 1) == 0)
                {
                    WriteHeld.Release();
                    await _release.Task;
                }

                await inner.SetAsync(key, value, options, CancellationToken.None);
            }
            finally
            {
                Interlocked.Decrement(ref _writing);
            }
        }
    }
}
