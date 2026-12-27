namespace MasonLab.Lookups;

/// <summary>How lookup sets are cached. Caching needs a <c>HybridCache</c> registered; without one, every read asks the provider.</summary>
public sealed class LookupOptions
{
    /// <summary>How long a set stays cached. Default 1 hour; writers evict sooner with <see cref="ILookups.InvalidateAsync"/>.</summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(1);

    /// <summary>The prefix of every cache key and tag, so lookup entries never collide with an app's own. Default <c>lookups</c>.</summary>
    public string CachePrefix { get; set; } = "lookups";
}
