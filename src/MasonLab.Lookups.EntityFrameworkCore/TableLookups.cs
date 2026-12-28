namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>The <see cref="ITableLookups"/> service.</summary>
internal sealed class TableLookups(TableLookupRegistry registry, ILookups lookups) : ITableLookups
{
    public IReadOnlyList<string> KeysFor<TEntity>()
        where TEntity : class =>
        [.. registry.KeysFor(typeof(object), typeof(TEntity), anyContext: true).Order(StringComparer.Ordinal)];

    public async Task InvalidateAsync<TEntity>(CancellationToken cancellationToken = default)
        where TEntity : class
    {
        foreach (var key in KeysFor<TEntity>())
        {
            await lookups.InvalidateAsync(key, cancellationToken);
        }
    }
}
