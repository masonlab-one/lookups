namespace MasonLab.Lookups;

/// <summary>A named lookup set: the choices of one dropdown, filter or badge, in display order.</summary>
/// <param name="Key">The set's key, unique ignoring case.</param>
/// <param name="Entries">The entries, in the order the provider returned them.</param>
public sealed record LookupSet(string Key, IReadOnlyList<LookupEntry> Entries);
