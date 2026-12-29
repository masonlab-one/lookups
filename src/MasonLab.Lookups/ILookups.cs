namespace MasonLab.Lookups;

/// <summary>
/// Reads the lookup catalogue: every <see cref="ILookupProvider"/> merged under one ETag, and the current scope's
/// <see cref="IScopedLookupProvider"/> sets. Each set is cached when a <c>HybridCache</c> is registered. Registered as
/// a scoped service by <see cref="LookupServiceCollectionExtensions.AddLookups"/>.
/// </summary>
public interface ILookups
{
    /// <summary>Every shared set, ordered by key.</summary>
    /// <exception cref="InvalidOperationException">Two providers serve the same key, ignoring case.</exception>
    Task<LookupCatalogue> GetCatalogueAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The shared sets named by <paramref name="keys"/>, in the order asked, under an ETag of just those sets, so an
    /// ETag held for one subset never confirms another. Only the sets asked are read. Refused when a key is malformed
    /// or unknown.
    /// </summary>
    Task<LookupResult> GetSetsAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken = default);

    /// <summary>
    /// The current scope's sets named by <paramref name="keys"/>, in the order asked, under an ETag of those sets.
    /// Refused outside any scope, or when a key is malformed or unknown.
    /// </summary>
    Task<LookupResult> GetScopedSetsAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken = default);

    /// <summary>The keys every shared and scoped provider serves, ordered and without duplicates.</summary>
    IReadOnlyList<string> AllKeys();

    /// <summary>
    /// Evicts the set <paramref name="key"/> after its rows changed: the shared set, and the scoped set of that key
    /// for every scope. The catalogue ETag follows.
    /// </summary>
    Task InvalidateAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Evicts a scoped set for <paramref name="scope"/>, or for every scope when it is null.</summary>
    Task InvalidateScopedAsync(string key, string? scope = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Evicts every scoped set of <paramref name="scope"/>, whatever its key, such as when the scope's owner is deleted.
    /// Shared sets and other scopes keep theirs.
    /// </summary>
    Task InvalidateScopeAsync(string scope, CancellationToken cancellationToken = default);

    /// <summary>Evicts every cached set, shared and scoped, for every scope, such as after a bulk import.</summary>
    Task InvalidateAllAsync(CancellationToken cancellationToken = default);
}
