using Microsoft.Extensions.DependencyInjection;
using ZiggyCreatures.Caching.Fusion;

namespace MasonLab.Lookups.Tests;

/// <summary>FusionCache registered as the app's HybridCache works the same, tags included.</summary>
public sealed class FusionCacheTests
{
    [Fact]
    public async Task Sets_are_cached_and_evicted_through_fusion_cache()
    {
        var counting = new CountingProvider("status");
        var services = new ServiceCollection();
        services.AddFusionCache().AsHybridCache();
        services.AddSingleton<ILookupProvider>(counting);
        services.AddLookups();
        await using var provider = services.BuildServiceProvider();
        var cancellation = TestContext.Current.CancellationToken;
        ILookups Lookups() => provider.CreateScope().ServiceProvider.GetRequiredService<ILookups>();

        await Lookups().GetCatalogueAsync(cancellation);
        await Lookups().GetCatalogueAsync(cancellation);
        Assert.Equal(1, counting.Reads);

        await Lookups().InvalidateAsync("status", cancellation);
        await Lookups().GetCatalogueAsync(cancellation);
        Assert.Equal(2, counting.Reads);
    }

    [Fact]
    public async Task With_fail_safe_on_a_failing_provider_leaves_the_last_good_set_in_use()
    {
        var flaky = new FlakyProvider();
        var services = new ServiceCollection();
        services.AddFusionCache()
            .WithDefaultEntryOptions(options =>
            {
                options.IsFailSafeEnabled = true;
                options.FailSafeMaxDuration = TimeSpan.FromHours(1);
                options.FailSafeThrottleDuration = TimeSpan.FromMilliseconds(10);
            })
            .AsHybridCache();
        services.AddSingleton<ILookupProvider>(flaky);
        services.AddLookups(options => options.CacheDuration = TimeSpan.FromMilliseconds(50));
        await using var provider = services.BuildServiceProvider();
        var cancellation = TestContext.Current.CancellationToken;
        ILookups Lookups() => provider.CreateScope().ServiceProvider.GetRequiredService<ILookups>();

        var good = await Lookups().GetCatalogueAsync(cancellation);
        flaky.Fail = true;
        await Task.Delay(TimeSpan.FromMilliseconds(150), cancellation);
        var stale = await Lookups().GetCatalogueAsync(cancellation);

        Assert.Equal(2, flaky.Reads);
        Assert.Equal(good.ETag, stale.ETag);
    }

    [Fact]
    public async Task Without_fail_safe_a_failing_provider_fails_the_read()
    {
        var flaky = new FlakyProvider();
        var services = new ServiceCollection();
        services.AddHybridCache();
        services.AddSingleton<ILookupProvider>(flaky);
        services.AddLookups(options => options.CacheDuration = TimeSpan.FromMilliseconds(50));
        await using var provider = services.BuildServiceProvider();
        var cancellation = TestContext.Current.CancellationToken;
        ILookups Lookups() => provider.CreateScope().ServiceProvider.GetRequiredService<ILookups>();

        await Lookups().GetCatalogueAsync(cancellation);
        flaky.Fail = true;
        await Task.Delay(TimeSpan.FromMilliseconds(150), cancellation);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Lookups().GetCatalogueAsync(cancellation));
    }

    /// <summary>A provider that answers until told to fail.</summary>
    private sealed class FlakyProvider : ILookupProvider
    {
        public bool Fail { get; set; }

        public int Reads { get; private set; }

        public IReadOnlyCollection<string> Keys => ["status"];

        public Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, CancellationToken cancellationToken = default)
        {
            Reads++;
            return Fail
                ? throw new InvalidOperationException("The database is down.")
                : Task.FromResult<IReadOnlyList<LookupEntry>>([new LookupEntry("1", "Open", "Open")]);
        }
    }
}
