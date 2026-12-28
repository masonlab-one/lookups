using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.EntityFrameworkCore.Tests;

/// <summary>An app with a SQLite database kept open for the test, HybridCache and lookups over its tables.</summary>
public sealed class Shop : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private int _countryReads;

    public Shop(
        Action<LookupsBuilder, Shop>? tables = null,
        bool invalidation = true,
        bool cache = true,
        ContextKind kind = ContextKind.Scoped,
        bool allowAmbientTransactions = false)
    {
        _connection.Open();
        var services = new ServiceCollection();
        void Options(IServiceProvider provider, DbContextOptionsBuilder options)
        {
            options.UseSqlite(_connection);
            if (allowAmbientTransactions)
            {
                // SQLite does not enlist in a TransactionScope; the tests only check when the set is evicted.
                options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.AmbientTransactionWarning));
            }

            if (invalidation)
            {
                options.AddLookupInvalidation(provider);
            }
        }

        _ = kind switch
        {
            ContextKind.Scoped => services.AddDbContext<ShopContext>(Options),
            ContextKind.Pooled => services.AddDbContextPool<ShopContext>(Options),
            _ => services.AddDbContextFactory<ShopContext>(Options),
        };
        if (cache)
        {
            services.AddHybridCache();
        }

        var lookups = services.AddLookups().AddEnum<Size>("sizes");
        (tables ?? Countries)(lookups, this);
        Services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        using var scope = Services.CreateScope();
        using var context = Context(scope);
        context.Database.EnsureCreated();
        context.Countries.AddRange(
            new Country { Id = 1, Code = "PK", Name = "Pakistan", SortOrder = 2 },
            new Country { Id = 2, Code = "AE", Name = "United Arab Emirates", SortOrder = 1 },
            new Country { Id = 3, Code = "XX", Name = "Retired", IsActive = false });
        context.SaveChanges();
        CountryReads = 0;
    }

    public enum Size
    {
        Small,
        Large,
    }

    public enum ContextKind
    {
        Scoped,
        Pooled,
        Factory,
    }

    public ServiceProvider Services { get; }

    /// <summary>How many times the countries set was read from the database.</summary>
    public int CountryReads
    {
        get => _countryReads;
        set => _countryReads = value;
    }

    public static ShopContext Context(IServiceScope scope) =>
        scope.ServiceProvider.GetService<IDbContextFactory<ShopContext>>()?.CreateDbContext()
        ?? scope.ServiceProvider.GetRequiredService<ShopContext>();

    /// <summary>The default tables: active countries by code, read through a counter.</summary>
    public static void Countries(LookupsBuilder lookups, Shop shop) =>
        lookups.AddTable<ShopContext, Country>(
            "countries",
            value: country => country.Id,
            name: country => country.Code,
            label: country => country.Name,
            query: rows =>
            {
                Interlocked.Increment(ref shop._countryReads);
                return rows.Where(country => country.IsActive);
            });

    public async Task<LookupCatalogue> CatalogueAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ILookups>().GetCatalogueAsync(TestContext.Current.CancellationToken);
    }

    public async Task SaveAsync(Action<ShopContext> change)
    {
        await using var scope = Services.CreateAsyncScope();
        var context = Context(scope);
        change(context);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        if (scope.ServiceProvider.GetService<IDbContextFactory<ShopContext>>() is not null)
        {
            await context.DisposeAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
