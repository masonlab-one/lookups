using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MasonLab.Lookups;

/// <summary>
/// The <see cref="ILookups"/> service: merges providers, checks keys, and caches each set in the app's
/// <see cref="HybridCache"/> when there is one.
/// </summary>
internal sealed class Lookups(
    IEnumerable<ILookupProvider> providers,
    IEnumerable<IScopedLookupProvider> scopedProviders,
    IServiceProvider services,
    IOptions<LookupOptions> options) : ILookups
{
    private readonly HybridCache? _cache = services.GetService<HybridCache>();
    private readonly ILookupScope? _scope = services.GetService<ILookupScope>();
    private readonly LookupOptions _options = options.Value;

    public async Task<LookupCatalogue> GetCatalogueAsync(CancellationToken cancellationToken = default)
    {
        var claims = Claims(providers, provider => provider.Keys, "provider");
        var sets = new List<LookupSet>(claims.Count);
        foreach (var (key, provider) in claims.OrderBy(claim => claim.Key, StringComparer.Ordinal))
        {
            sets.Add(new LookupSet(key, await ReadAsync(provider, key, cancellationToken)));
        }

        return LookupCatalogue.Create(sets);
    }

    public async Task<LookupResult> GetSetsAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken = default)
    {
        if (LookupKeys.Check(keys, out var distinct) is { } refused)
        {
            return refused;
        }

        var claims = Claims(providers, provider => provider.Keys, "provider");
        var byKey = claims.ToDictionary(claim => claim.Key, claim => claim, StringComparer.OrdinalIgnoreCase);
        var unknown = distinct.Where(key => !byKey.ContainsKey(key)).ToList();
        if (unknown.Count > 0)
        {
            return LookupResult.Failure(LookupError.UnknownKey, unknown);
        }

        var sets = new List<LookupSet>(distinct.Count);
        foreach (var requested in distinct)
        {
            var (key, provider) = byKey[requested];
            sets.Add(new LookupSet(key, await ReadAsync(provider, key, cancellationToken)));
        }

        return LookupResult.Success(LookupCatalogue.Create(sets));
    }

    public async Task<LookupResult> GetScopedSetsAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken = default)
    {
        if (LookupKeys.Check(keys, out var distinct) is { } refused)
        {
            return refused;
        }

        var claims = Claims(scopedProviders, provider => provider.Keys, "scoped provider");
        var byKey = claims.ToDictionary(claim => claim.Key, claim => claim, StringComparer.OrdinalIgnoreCase);
        var unknown = distinct.Where(key => !byKey.ContainsKey(key)).ToList();
        if (unknown.Count > 0)
        {
            return LookupResult.Failure(LookupError.UnknownKey, unknown);
        }

        if (_scope?.Current is not { Length: > 0 } scope)
        {
            return LookupResult.Failure(LookupError.NoScope);
        }

        var sets = new List<LookupSet>(distinct.Count);
        foreach (var requested in distinct)
        {
            var (key, provider) = byKey[requested];
            sets.Add(new LookupSet(key, await ReadScopedAsync(provider, key, scope, cancellationToken)));
        }

        return LookupResult.Success(LookupCatalogue.Create(sets));
    }

    public IReadOnlyList<string> AllKeys() =>
        [.. providers.SelectMany(provider => provider.Keys)
            .Concat(scopedProviders.SelectMany(provider => provider.Keys))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.Ordinal)];

    public async Task InvalidateAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (_cache is not null)
        {
            await _cache.RemoveByTagAsync([SetTag(key), ScopedSetTag(key)], cancellationToken);
        }
    }

    public async Task InvalidateScopedAsync(string key, string? scope = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (_cache is null)
        {
            return;
        }

        if (scope is null)
        {
            await _cache.RemoveByTagAsync(ScopedSetTag(key), cancellationToken);
        }
        else
        {
            // By tag, like every other eviction, so it reaches the distributed cache before returning. The removal by
            // key also covers an entry cached before the entry carried that tag.
            await _cache.RemoveByTagAsync(ScopedEntryKey(key, scope), cancellationToken);
            await _cache.RemoveAsync(ScopedEntryKey(key, scope), cancellationToken);
        }
    }

    public async Task InvalidateScopeAsync(string scope, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        if (_cache is not null)
        {
            await _cache.RemoveByTagAsync(ScopeTag(scope), cancellationToken);
        }
    }

    public async Task InvalidateAllAsync(CancellationToken cancellationToken = default)
    {
        if (_cache is not null)
        {
            await _cache.RemoveByTagAsync(AllTag(), cancellationToken);
        }
    }

    /// <summary>Every (key, provider) pair; a key claimed twice, ignoring case, is a registration mistake.</summary>
    private static List<(string Key, T Provider)> Claims<T>(IEnumerable<T> all, Func<T, IReadOnlyCollection<string>> keysOf, string kind)
    {
        var claims = all.SelectMany(provider => keysOf(provider).Select(key => (Key: key, Provider: provider))).ToList();
        var duplicate = claims
            .GroupBy(claim => claim.Key, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Skip(1).Any());
        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"The lookup set key '{duplicate.Key}' is served by more than one {kind}. Set keys must be unique, ignoring case.");
        }

        return claims;
    }

    private async Task<IReadOnlyList<LookupEntry>> ReadAsync(ILookupProvider provider, string key, CancellationToken cancellationToken)
    {
        if (_cache is null)
        {
            return await provider.GetEntriesAsync(key, cancellationToken);
        }

        var entries = await _cache.GetOrCreateAsync(
            EntryKey(key),
            (provider, key),
            static async (state, token) => (LookupEntry[])[.. await state.provider.GetEntriesAsync(state.key, token)],
            EntryOptions(),
            [SetTag(key), AllTag()],
            cancellationToken);
        return entries;
    }

    private async Task<IReadOnlyList<LookupEntry>> ReadScopedAsync(
        IScopedLookupProvider provider, string key, string scope, CancellationToken cancellationToken)
    {
        if (_cache is null)
        {
            return await provider.GetEntriesAsync(key, scope, cancellationToken);
        }

        var entries = await _cache.GetOrCreateAsync(
            ScopedEntryKey(key, scope),
            (provider, key, scope),
            static async (state, token) => (LookupEntry[])[.. await state.provider.GetEntriesAsync(state.key, state.scope, token)],
            EntryOptions(),
            [ScopedEntryKey(key, scope), ScopedSetTag(key), ScopeTag(scope), AllTag()],
            cancellationToken);
        return entries;
    }

    private HybridCacheEntryOptions EntryOptions() =>
        new() { Expiration = _options.CacheDuration, LocalCacheExpiration = _options.CacheDuration };

    private string EntryKey(string key) => $"{_options.CachePrefix}:set:{key.ToLowerInvariant()}";

    private string SetTag(string key) => EntryKey(key);

    private string ScopedEntryKey(string key, string scope) => $"{_options.CachePrefix}:scope:{scope}:{key.ToLowerInvariant()}";

    private string ScopedSetTag(string key) => $"{_options.CachePrefix}:scoped:{key.ToLowerInvariant()}";

    private string ScopeTag(string scope) => $"{_options.CachePrefix}:scope:{scope}";

    private string AllTag() => $"{_options.CachePrefix}:all";
}
