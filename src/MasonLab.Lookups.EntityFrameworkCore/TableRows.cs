using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>Builds the projection a table set reads with, and reads it.</summary>
internal static class TableRows
{
    private static readonly HashSet<string> OrderingMethods = new(StringComparer.Ordinal)
    {
        nameof(Queryable.OrderBy),
        nameof(Queryable.OrderByDescending),
        nameof(Queryable.Order),
        nameof(Queryable.OrderDescending),
    };

    private static readonly System.Reflection.MethodInfo EntryMethod =
        ((MethodCallExpression)((Expression<Func<object?, string?, string?, LookupEntry>>)((value, name, label) => Entry(value, name, label))).Body).Method;

    /// <summary>
    /// Joins the three selectors into one entry projection. The value is converted to text after the read, with the
    /// invariant culture, so the database is never asked to format numbers or dates.
    /// </summary>
    public static Expression<Func<TEntity, LookupEntry>> Select<TEntity>(
        Expression<Func<TEntity, object?>> value,
        Expression<Func<TEntity, string?>> name,
        Expression<Func<TEntity, string?>> label)
    {
        var row = Expression.Parameter(typeof(TEntity), "row");
        var body = Expression.Call(
            EntryMethod,
            Rebind(value, row),
            Rebind(name, row),
            Rebind(label, row));
        return Expression.Lambda<Func<TEntity, LookupEntry>>(body, row);
    }

    public static async Task<IReadOnlyList<LookupEntry>> ReadAsync<TContext, TEntity>(
        IServiceProvider services,
        Expression<Func<TEntity, LookupEntry>> select,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? query,
        CancellationToken cancellationToken)
        where TContext : DbContext
        where TEntity : class
    {
        // A factory gives the read a context of its own, so it never shares the request's context; without one, the
        // request's context reads (without tracking).
        if (services.GetService<IDbContextFactory<TContext>>() is { } factory)
        {
            await using var context = await factory.CreateDbContextAsync(cancellationToken);
            return await ReadAsync(context, select, query, cancellationToken);
        }

        return await ReadAsync(services.GetRequiredService<TContext>(), select, query, cancellationToken);
    }

    private static async Task<IReadOnlyList<LookupEntry>> ReadAsync<TEntity>(
        DbContext context,
        Expression<Func<TEntity, LookupEntry>> select,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? query,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var rows = context.Set<TEntity>().AsNoTracking();
        if (query is not null)
        {
            rows = query(rows);
        }

        var entries = await rows.Select(select).ToListAsync(cancellationToken);
        return IsOrdered(rows.Expression)
            ? entries
            : [.. entries.OrderBy(entry => entry.Name, StringComparer.Ordinal).ThenBy(entry => entry.Value, StringComparer.Ordinal)];
    }

    private static bool IsOrdered(Expression expression)
    {
        var finder = new OrderingFinder();
        finder.Visit(expression);
        return finder.Found;
    }

    private static LookupEntry Entry(object? value, string? name, string? label) =>
        new(
            value switch
            {
                null => string.Empty,
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty,
            },
            name ?? string.Empty,
            label ?? string.Empty);

    private static Expression Rebind<TEntity, TResult>(Expression<Func<TEntity, TResult>> selector, ParameterExpression row) =>
        new ParameterSwap(selector.Parameters[0], row).Visit(selector.Body);

    private sealed class ParameterSwap(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }

    private sealed class OrderingFinder : ExpressionVisitor
    {
        public bool Found { get; private set; }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.DeclaringType == typeof(Queryable) && OrderingMethods.Contains(node.Method.Name))
            {
                Found = true;
            }

            return base.VisitMethodCall(node);
        }
    }
}
