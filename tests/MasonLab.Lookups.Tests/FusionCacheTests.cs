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
}
