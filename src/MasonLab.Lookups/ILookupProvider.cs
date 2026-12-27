namespace MasonLab.Lookups;

/// <summary>
/// A source of lookup sets shared by every caller: enums, a table of countries, configured apps. Each set is cached as
/// one value for everyone, so the entries must not depend on who asks. For sets that belong to one tenant, implement
/// <see cref="IScopedLookupProvider"/> instead.
/// </summary>
public interface ILookupProvider
{
    /// <summary>The set keys this provider serves. Unique, ignoring case, across every registered provider.</summary>
    IReadOnlyCollection<string> Keys { get; }

    /// <summary>The entries of one of this provider's <see cref="Keys"/>.</summary>
    Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, CancellationToken cancellationToken = default);
}
