namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>Serves every table set registered with <c>AddTable</c>.</summary>
internal sealed class TableLookupProvider(TableLookupRegistry registry, IServiceProvider services) : ILookupProvider
{
    public IReadOnlyCollection<string> Keys => registry.Keys;

    public Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, CancellationToken cancellationToken = default) =>
        registry.Find(key) is { } set
            ? set.Read(services, cancellationToken)
            : throw new ArgumentOutOfRangeException(nameof(key), key, "This provider does not serve that lookup set.");
}
