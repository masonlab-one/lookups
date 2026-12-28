using Microsoft.Extensions.Options;

namespace MasonLab.Lookups;

/// <summary>
/// The sets registered with <see cref="LookupsBuilder.AddEnum{TEnum}"/>, built once at first use, valued by name when the set
/// asks for it, or else when <see cref="LookupOptions.EnumValuesByName"/> is on.
/// </summary>
internal sealed class EnumLookupProvider(IEnumerable<EnumLookupSet> sets, IOptions<LookupOptions> options) : ILookupProvider
{
    private readonly Lazy<Dictionary<string, IReadOnlyList<LookupEntry>>> _sets = new(() =>
    {
        var all = sets.ToList();
        var duplicate = all.GroupBy(set => set.Key, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Skip(1).Any());
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"The enum lookup set '{duplicate.Key}' is registered twice.");
        }

        var byName = options.Value.EnumValuesByName;
        return all.ToDictionary(
            set => set.Key,
            set => set.ValuesByName ?? byName ? EnumLookups.ValuedByName(set.Build()) : set.Build(),
            StringComparer.OrdinalIgnoreCase);
    });

    public IReadOnlyCollection<string> Keys => _sets.Value.Keys;

    public Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, CancellationToken cancellationToken = default) =>
        _sets.Value.TryGetValue(key, out var entries)
            ? Task.FromResult(entries)
            : throw new ArgumentOutOfRangeException(nameof(key), key, "This provider does not serve that lookup set.");
}
