using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MasonLab.Lookups;

/// <summary>Registers the lookup catalogue.</summary>
public static class LookupServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ILookups"/> (scoped). Sets are cached when the app registers a <c>HybridCache</c>
    /// (<c>AddHybridCache()</c>, or FusionCache as one). Add sets with the returned builder.
    /// </summary>
    public static LookupsBuilder AddLookups(this IServiceCollection services, Action<LookupOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var options = services.AddOptions<LookupOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.TryAddScoped<ILookups, Lookups>();
        return new LookupsBuilder(services);
    }
}
