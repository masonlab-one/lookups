namespace MasonLab.Lookups;

/// <summary>
/// A source of lookup sets that differ per scope, such as an organization's own ledgers or teams. Entries are read for
/// the scope <see cref="ILookupScope"/> names and cached per scope. Served on their own route, never in the shared
/// catalogue.
/// </summary>
public interface IScopedLookupProvider
{
    /// <summary>The set keys this provider serves. Unique, ignoring case, across every scoped provider.</summary>
    IReadOnlyCollection<string> Keys { get; }

    /// <summary>The entries of one of this provider's <see cref="Keys"/> for <paramref name="scope"/>.</summary>
    Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, string scope, CancellationToken cancellationToken = default);
}
