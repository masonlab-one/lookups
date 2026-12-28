namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>
/// Evicts table sets by the entity they read, for changes <c>SaveChanges</c> never sees: <c>ExecuteUpdate</c>,
/// <c>ExecuteDelete</c>, raw SQL, another app writing to the same table, or a save inside a transaction of a
/// non-relational provider that has just committed. Registered as a scoped service by
/// <c>AddTable</c>.
/// </summary>
public interface ITableLookups
{
    /// <summary>The keys of every table set that reads <typeparamref name="TEntity"/> or one of its base types.</summary>
    IReadOnlyList<string> KeysFor<TEntity>()
        where TEntity : class;

    /// <summary>Evicts every table set that reads <typeparamref name="TEntity"/>. The catalogue ETag follows.</summary>
    Task InvalidateAsync<TEntity>(CancellationToken cancellationToken = default)
        where TEntity : class;
}
