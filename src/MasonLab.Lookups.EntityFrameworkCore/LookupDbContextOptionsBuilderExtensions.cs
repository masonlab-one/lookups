using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>Adds lookup invalidation to a context's options.</summary>
public static class LookupDbContextOptionsBuilderExtensions
{
    /// <summary>
    /// Evicts each table set registered with <c>AddTable</c> when
    /// a <c>SaveChanges</c> on this context adds, changes or deletes its rows. Call it in <c>AddDbContext</c>,
    /// <c>AddDbContextPool</c> or <c>AddDbContextFactory</c>: <c>(services, options) =&gt;
    /// options.UseNpgsql(...).AddLookupInvalidation(services)</c>.
    /// </summary>
    /// <param name="options">The context's options builder.</param>
    /// <param name="services">The service provider the options callback receives.</param>
    /// <exception cref="InvalidOperationException">No table set is registered.</exception>
    public static DbContextOptionsBuilder AddLookupInvalidation(this DbContextOptionsBuilder options, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(services);
        var interceptor = services.GetService<LookupInvalidationInterceptor>()
            ?? throw new InvalidOperationException(
                "AddLookupInvalidation needs at least one table set: call AddLookups().AddTable<TContext, TEntity>(...) first.");
        return options.AddInterceptors(interceptor);
    }
}
