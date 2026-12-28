using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>
/// Evicts the table sets whose rows a save added, changed or deleted, once the save succeeded, so the next catalogue
/// read sees the new rows under a new ETag. Added to a context with
/// <see cref="LookupDbContextOptionsBuilderExtensions.AddLookupInvalidation"/>. A singleton: it opens a scope of its own
/// for each eviction, so it works with pooled contexts and context factories too.
/// </summary>
internal sealed class LookupInvalidationInterceptor(TableLookupRegistry registry, IServiceScopeFactory scopes) : SaveChangesInterceptor
{
    private readonly ConditionalWeakTable<DbContext, HashSet<string>> _pending = [];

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
        // Sync saves evict synchronously: HybridCache's tag removal completes at once for the in-memory tier.
        EvictAsync(eventData.Context, CancellationToken.None).AsTask().GetAwaiter().GetResult();
        return result;
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await EvictAsync(eventData.Context, cancellationToken);
        return result;
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => Forget(eventData.Context);

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(eventData.Context);
        return Task.CompletedTask;
    }

    public override void SaveChangesCanceled(DbContextEventData eventData) => Forget(eventData.Context);

    public override Task SaveChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(eventData.Context);
        return Task.CompletedTask;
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
            _pending.AddOrUpdate(context, keys);
        }
        else
        {
            _pending.Remove(context);
        }
    }

    private async ValueTask EvictAsync(DbContext? context, CancellationToken cancellationToken)
    {
        if (context is null || !_pending.TryGetValue(context, out var keys))
        {
            return;
        }

        _pending.Remove(context);
        await using var scope = scopes.CreateAsyncScope();
        var lookups = scope.ServiceProvider.GetRequiredService<ILookups>();
        foreach (var key in keys)
        {
            await lookups.InvalidateAsync(key, cancellationToken);
        }
    }

    private void Forget(DbContext? context)
    {
        if (context is not null)
        {
            _pending.Remove(context);
        }
    }
}
