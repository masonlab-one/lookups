using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>Registers lookup sets read from Entity Framework Core tables.</summary>
public static class TableLookupsBuilderExtensions
{
    /// <summary>
    /// Adds the set <paramref name="key"/>, read from <typeparamref name="TEntity"/> rows of
    /// <typeparamref name="TContext"/>: one entry per row, with its value, name and label taken by the given selectors.
    /// Rows are read without tracking. When <paramref name="query"/> does not order them, entries are ordered by name, so
    /// the catalogue ETag only moves when the rows do.
    /// </summary>
    /// <param name="builder">The builder <c>AddLookups()</c> returned.</param>
    /// <param name="key">The set key, unique ignoring case across every provider.</param>
    /// <param name="value">The value stored or sent, usually the key column. Written with the invariant culture.</param>
    /// <param name="name">A stable name for code to branch on, such as a code column.</param>
    /// <param name="label">The text to show.</param>
    /// <param name="query">Filters and orders the rows, such as <c>rows => rows.Where(r => r.IsActive)</c>; or null.</param>
    public static LookupsBuilder AddTable<TContext, TEntity>(
        this LookupsBuilder builder,
        string key,
        Expression<Func<TEntity, object?>> value,
        Expression<Func<TEntity, string?>> name,
        Expression<Func<TEntity, string?>> label,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? query = null)
        where TContext : DbContext
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(label);
        return builder.AddTableEntries<TContext, TEntity>(key, TableRows.Select(value, name, label), query);
    }

    /// <summary>
    /// Adds the set <paramref name="key"/>, read from <typeparamref name="TEntity"/> rows of
    /// <typeparamref name="TContext"/> with a projection of your own, for entries that carry attributes. Rows are read
    /// without tracking. When <paramref name="query"/> does not order them, entries are ordered by name.
    /// </summary>
    /// <param name="builder">The builder <c>AddLookups()</c> returned.</param>
    /// <param name="key">The set key, unique ignoring case across every provider.</param>
    /// <param name="select">Builds one entry from a row, such as <c>r => new LookupEntry(r.Id.ToString(), r.Code, r.Name, null)</c>.</param>
    /// <param name="query">Filters and orders the rows; or null.</param>
    public static LookupsBuilder AddTableEntries<TContext, TEntity>(
        this LookupsBuilder builder,
        string key,
        Expression<Func<TEntity, LookupEntry>> select,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? query = null)
        where TContext : DbContext
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(select);
        if (!LookupKeys.IsWellFormed(key))
        {
            throw new ArgumentException($"'{key}' is not a well-formed lookup set key.", nameof(key));
        }

        builder.Services.AddSingleton(new TableLookupSet(
            key,
            typeof(TContext),
            typeof(TEntity),
            (services, cancellationToken) => TableRows.ReadAsync<TContext, TEntity>(services, select, query, cancellationToken)));
        builder.Services.TryAddSingleton<TableLookupRegistry>();
        builder.Services.TryAddSingleton<LookupInvalidationInterceptor>();
        builder.Services.TryAddScoped<ITableLookups, TableLookups>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<ILookupProvider, TableLookupProvider>());
        return builder;
    }

    /// <summary>
    /// Also evicts the table set <paramref name="key"/> when <typeparamref name="TEntity"/> rows change in the set's
    /// context, for a set whose query or projection reads another table, such as a translation or join table. Call it
    /// once per further entity type; the set must be registered with <c>AddTable</c> or <c>AddTableEntries</c>.
    /// </summary>
    /// <param name="builder">The builder <c>AddLookups()</c> returned.</param>
    /// <param name="key">The key of a table set.</param>
    public static LookupsBuilder EvictTableOn<TEntity>(this LookupsBuilder builder, string key)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        builder.Services.AddSingleton(new TableLookupDependency(key, typeof(TEntity)));
        return builder;
    }
}
