using System.Data.Common;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using AmbientTransaction = System.Transactions.Transaction;
using AmbientTransactionStatus = System.Transactions.TransactionStatus;

namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>
/// Evicts the table sets whose rows a save added, changed or deleted, once those rows are committed, so the next
/// catalogue read sees the new rows under a new ETag. A save outside any transaction is committed when it returns; a
/// save inside a transaction opened with <c>BeginTransaction</c> is evicted when that transaction commits, and one
/// inside a <c>TransactionScope</c> when the scope completes. Added to a context with
/// <see cref="LookupDbContextOptionsBuilderExtensions.AddLookupInvalidation"/>. A singleton: it opens a scope of its own
/// only when a save changed a table set's rows, so it works with pooled contexts and context factories too.
/// </summary>
internal sealed class LookupInvalidationInterceptor(TableLookupRegistry registry, IServiceScopeFactory scopes)
    : SaveChangesInterceptor, IDbTransactionInterceptor
{
    /// <summary>Keys a save in progress will evict.</summary>
    private readonly ConditionalWeakTable<DbContext, HashSet<string>> _saving = [];

    /// <summary>Keys saved inside the context's open transaction, evicted when it commits.</summary>
    private readonly ConditionalWeakTable<DbContext, HashSet<string>> _awaitingCommit = [];

    /// <summary>
    /// Contexts whose open transaction came from <c>UseTransaction</c>: the app may commit it on the
    /// <see cref="DbTransaction"/> itself, where no interceptor sees the commit.
    /// </summary>
    private readonly ConditionalWeakTable<DbContext, object> _external = [];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (Saved(eventData.Context) is { } keys)
        {
            Evict(keys);
        }

        return result;
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (Saved(eventData.Context) is { } keys)
        {
            await EvictAsync(keys, cancellationToken);
        }

        return result;
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => Forget(_saving, eventData.Context);

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(_saving, eventData.Context);
        return Task.CompletedTask;
    }

    public override void SaveChangesCanceled(DbContextEventData eventData) => Forget(_saving, eventData.Context);

    public override Task SaveChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(_saving, eventData.Context);
        return Task.CompletedTask;
    }

    public DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
    {
        Opened(eventData.Context, external: false);
        return result;
    }

    public ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        Opened(eventData.Context, external: false);
        return ValueTask.FromResult(result);
    }

    public DbTransaction TransactionUsed(DbConnection connection, TransactionEventData eventData, DbTransaction result)
    {
        Opened(eventData.Context, external: true);
        return result;
    }

    public ValueTask<DbTransaction> TransactionUsedAsync(
        DbConnection connection, TransactionEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        Opened(eventData.Context, external: true);
        return ValueTask.FromResult(result);
    }

    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
    {
        if (Take(_awaitingCommit, eventData.Context) is { } keys)
        {
            Evict(keys);
        }
    }

    public async Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (Take(_awaitingCommit, eventData.Context) is { } keys)
        {
            await EvictAsync(keys, cancellationToken);
        }
    }

    public void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) =>
        Forget(_awaitingCommit, eventData.Context);

    public Task TransactionRolledBackAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(_awaitingCommit, eventData.Context);
        return Task.CompletedTask;
    }

    public void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) =>
        Forget(_awaitingCommit, eventData.Context);

    public Task TransactionFailedAsync(
        DbTransaction transaction, TransactionErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(_awaitingCommit, eventData.Context);
        return Task.CompletedTask;
    }

    /// <summary>A new transaction on the context: keys left from one that was never committed are dropped.</summary>
    private void Opened(DbContext? context, bool external)
    {
        if (context is null)
        {
            return;
        }

        _awaitingCommit.Remove(context);
        if (external)
        {
            _external.AddOrUpdate(context, context);
        }
        else
        {
            _external.Remove(context);
        }
    }

    private void Collect(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var contextType = context.GetType();
        var keys = context.ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(entry => entry.Metadata.ClrType)
            .Distinct()
            .SelectMany(entityType => registry.KeysFor(contextType, entityType))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (keys.Count > 0)
        {
            _saving.AddOrUpdate(context, keys);
        }
        else
        {
            _saving.Remove(context);
        }
    }

    /// <summary>
    /// The keys to evict now, or null when there are none or they must wait for a commit: an open relational
    /// transaction holds them until <see cref="TransactionCommitted"/>, an ambient one until it completes. A transaction
    /// from <c>UseTransaction</c> is evicted now and again at a commit this interceptor sees, since the app may commit
    /// it where no interceptor runs.
    /// </summary>
    private HashSet<string>? Saved(DbContext? context)
    {
        if (Take(_saving, context) is not { } keys)
        {
            return null;
        }

        if (context!.Database.CurrentTransaction is not null && context.Database.IsRelational())
        {
            var waiting = _awaitingCommit.GetValue(context, _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            waiting.UnionWith(keys);
            return _external.TryGetValue(context, out _) ? keys : null;
        }

        if (context.Database.CurrentTransaction is null && AmbientTransaction.Current is { } ambient)
        {
            ambient.TransactionCompleted += (_, completed) =>
            {
                if (completed.Transaction?.TransactionInformation.Status == AmbientTransactionStatus.Committed)
                {
                    Evict(keys);
                }
            };
            return null;
        }

        return keys;
    }

    /// <summary>
    /// Evicts on the calling thread for sync saves and commits. Started with no synchronization context, so a
    /// distributed cache that completes asynchronously cannot deadlock a UI or classic ASP.NET thread.
    /// </summary>
    private void Evict(HashSet<string> keys)
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            var eviction = EvictAsync(keys, CancellationToken.None);
            if (!eviction.IsCompletedSuccessfully)
            {
                eviction.AsTask().GetAwaiter().GetResult();
            }
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    private async ValueTask EvictAsync(HashSet<string> keys, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var lookups = scope.ServiceProvider.GetRequiredService<ILookups>();
        foreach (var key in keys)
        {
            await lookups.InvalidateAsync(key, cancellationToken);
        }
    }

    private static HashSet<string>? Take(ConditionalWeakTable<DbContext, HashSet<string>> table, DbContext? context)
    {
        if (context is null || !table.TryGetValue(context, out var keys))
        {
            return null;
        }

        table.Remove(context);
        return keys;
    }

    private static void Forget(ConditionalWeakTable<DbContext, HashSet<string>> table, DbContext? context)
    {
        if (context is not null)
        {
            table.Remove(context);
        }
    }
}
