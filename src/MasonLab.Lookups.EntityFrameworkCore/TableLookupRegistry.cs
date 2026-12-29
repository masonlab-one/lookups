namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>Every table set, by key and by the entity type it reads. Built once, at first use.</summary>
internal sealed class TableLookupRegistry
{
    private readonly Dictionary<string, TableLookupSet> _byKey;
    private readonly ILookup<string, Type> _alsoEvictedBy;

    public TableLookupRegistry(IEnumerable<TableLookupSet> sets, IEnumerable<TableLookupDependency> dependencies)
    {
        var all = sets.ToList();
        var duplicate = all.GroupBy(set => set.Key, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Skip(1).Any());
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"The table lookup set '{duplicate.Key}' is registered twice.");
        }

        _byKey = all.ToDictionary(set => set.Key, StringComparer.OrdinalIgnoreCase);
        Keys = [.. all.Select(set => set.Key)];
        var extra = dependencies.ToList();
        var unknown = extra.FirstOrDefault(dependency => !_byKey.ContainsKey(dependency.Key));
        if (unknown is not null)
        {
            throw new InvalidOperationException(
                $"EvictTableOn names the table lookup set '{unknown.Key}', which no AddTable or AddTableEntries registers.");
        }

        _alsoEvictedBy = extra.ToLookup(dependency => dependency.Key, dependency => dependency.EntityType, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyCollection<string> Keys { get; }

    public TableLookupSet? Find(string key) => _byKey.GetValueOrDefault(key);

    /// <summary>
    /// The keys of the sets that <paramref name="contextType"/> serves and that read <paramref name="entityType"/> or one
    /// of its base types, so a change to a derived row evicts the set over its base, or that name it with
    /// <c>EvictTableOn</c>. With <paramref name="anyContext"/>, the sets of every context.
    /// </summary>
    public IEnumerable<string> KeysFor(Type contextType, Type entityType, bool anyContext = false) =>
        _byKey.Values
            .Where(set => (anyContext || set.ContextType.IsAssignableFrom(contextType))
                && (set.EntityType.IsAssignableFrom(entityType)
                    || _alsoEvictedBy[set.Key].Any(type => type.IsAssignableFrom(entityType))))
            .Select(set => set.Key);
}
