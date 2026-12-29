using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.EntityFrameworkCore.Tests;

public sealed class TableLookupTests
{
    [Fact]
    public async Task A_table_set_joins_the_catalogue_beside_enum_sets()
    {
        await using var shop = new Shop();

        var catalogue = await shop.CatalogueAsync();

        Assert.Equal(["countries", "sizes"], catalogue.Sets.Select(set => set.Key));
        Assert.Equal(
            [new LookupEntry("2", "AE", "United Arab Emirates"), new LookupEntry("1", "PK", "Pakistan")],
            catalogue.Find("countries")!.Entries);
    }

    [Fact]
    public async Task An_ordered_query_keeps_its_order()
    {
        await using var shop = new Shop((lookups, _) => lookups.AddTable<ShopContext, Country>(
            "countries", country => country.Id, country => country.Code, country => country.Name,
            rows => rows.Where(country => country.IsActive).OrderByDescending(country => country.SortOrder)));

        var catalogue = await shop.CatalogueAsync();

        Assert.Equal(["PK", "AE"], catalogue.Find("countries")!.Entries.Select(entry => entry.Name));
    }

    [Fact]
    public async Task Values_are_written_with_the_invariant_culture()
    {
        var id = Guid.Parse("6f1c1b0e-6f1d-4a1e-9b0e-2f4b6a1c0d11");
        await using var shop = new Shop((lookups, _) => lookups.AddTable<ShopContext, Unit>(
            "units", unit => unit.Id, unit => unit.Code, unit => unit.Name));
        await shop.SaveAsync(context => context.Units.Add(new Unit { Id = id, Code = "kg", Name = "Kilogram" }));

        var culture = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("ur-PK");
        try
        {
            var entry = Assert.Single((await shop.CatalogueAsync()).Find("units")!.Entries);
            Assert.Equal(id.ToString(), entry.Value);
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = culture;
        }
    }

    [Fact]
    public async Task A_projection_of_your_own_carries_attributes()
    {
        await using var shop = new Shop((lookups, _) => lookups.AddTableEntries<ShopContext, Country>(
            "countries",
            country => new LookupEntry(
                country.Code,
                country.Code,
                country.Name,
                new Dictionary<string, string> { { "active", country.IsActive ? "yes" : "no" } })));

        var entries = (await shop.CatalogueAsync()).Find("countries")!.Entries;

        Assert.Equal(["AE", "PK", "XX"], entries.Select(entry => entry.Name));
        Assert.Equal("no", entries[2].Attributes!["active"]);
    }

    [Fact]
    public async Task Reads_are_cached_until_the_rows_change()
    {
        await using var shop = new Shop();

        var first = await shop.CatalogueAsync();
        var second = await shop.CatalogueAsync();

        Assert.Equal(first.ETag, second.ETag);
        Assert.Equal(1, shop.CountryReads);
    }

    [Theory]
    [InlineData(Shop.ContextKind.Scoped)]
    [InlineData(Shop.ContextKind.Pooled)]
    [InlineData(Shop.ContextKind.Factory)]
    public async Task Adding_a_row_evicts_the_set_and_moves_the_etag(Shop.ContextKind kind)
    {
        await using var shop = new Shop(kind: kind);
        var before = await shop.CatalogueAsync();

        await shop.SaveAsync(context => context.Countries.Add(new Country { Id = 4, Code = "SA", Name = "Saudi Arabia" }));
        var after = await shop.CatalogueAsync();

        Assert.NotEqual(before.ETag, after.ETag);
        Assert.Contains(after.Find("countries")!.Entries, entry => entry.Name == "SA");
        Assert.Equal(2, shop.CountryReads);
    }

    [Fact]
    public async Task A_synchronous_save_evicts_too()
    {
        await using var shop = new Shop();
        await shop.CatalogueAsync();

        using (var scope = shop.Services.CreateScope())
        {
            var context = Shop.Context(scope);
            context.Countries.Add(new Country { Id = 4, Code = "SA", Name = "Saudi Arabia" });
            context.SaveChanges();
        }

        Assert.Contains((await shop.CatalogueAsync()).Find("countries")!.Entries, entry => entry.Name == "SA");
    }

    [Fact]
    public async Task Changing_and_deleting_rows_evict_the_set()
    {
        await using var shop = new Shop();
        await shop.CatalogueAsync();

        await shop.SaveAsync(context => context.Countries.Single(country => country.Code == "PK").Name = "Pakistan (PK)");
        Assert.Contains((await shop.CatalogueAsync()).Find("countries")!.Entries, entry => entry.Label == "Pakistan (PK)");

        await shop.SaveAsync(context => context.Countries.Remove(context.Countries.Single(country => country.Code == "AE")));
        Assert.DoesNotContain((await shop.CatalogueAsync()).Find("countries")!.Entries, entry => entry.Name == "AE");
        Assert.Equal(3, shop.CountryReads);
    }

    [Fact]
    public async Task Saving_other_tables_keeps_the_cached_set()
    {
        await using var shop = new Shop();
        await shop.CatalogueAsync();

        await shop.SaveAsync(context => context.Notes.Add(new Note { Text = "unrelated" }));
        await shop.CatalogueAsync();

        Assert.Equal(1, shop.CountryReads);
    }

    [Fact]
    public async Task A_failed_save_evicts_nothing()
    {
        await using var shop = new Shop();
        await shop.CatalogueAsync();

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            shop.SaveAsync(context => context.Countries.Add(new Country { Id = 1, Code = "PK", Name = "Twice" })));
        await shop.CatalogueAsync();

        Assert.Equal(1, shop.CountryReads);
    }

    [Fact]
    public async Task A_derived_row_evicts_the_set_over_its_base_type()
    {
        await using var shop = new Shop((lookups, _) => lookups.AddTable<ShopContext, Unit>(
            "units", unit => unit.Code, unit => unit.Code, unit => unit.Name));
        await shop.CatalogueAsync();

        await shop.SaveAsync(context => context.Add(new TimeUnit { Id = Guid.NewGuid(), Code = "s", Name = "Second", Seconds = 1 }));

        Assert.Contains((await shop.CatalogueAsync()).Find("units")!.Entries, entry => entry.Name == "s");
    }

    [Fact]
    public async Task Without_the_interceptor_the_set_stays_cached_until_invalidated()
    {
        await using var shop = new Shop(invalidation: false);
        var before = await shop.CatalogueAsync();
        await shop.SaveAsync(context => context.Countries.Add(new Country { Id = 4, Code = "SA", Name = "Saudi Arabia" }));
        Assert.Equal(before.ETag, (await shop.CatalogueAsync()).ETag);

        await using (var scope = shop.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ITableLookups>().InvalidateAsync<Country>(TestContext.Current.CancellationToken);
        }

        Assert.NotEqual(before.ETag, (await shop.CatalogueAsync()).ETag);
    }

    [Fact]
    public async Task ExecuteUpdate_is_invisible_to_the_interceptor_and_needs_an_explicit_eviction()
    {
        await using var shop = new Shop();
        var before = await shop.CatalogueAsync();
        await using (var scope = shop.Services.CreateAsyncScope())
        {
            var context = Shop.Context(scope);
            await context.Countries.Where(country => country.Code == "PK")
                .ExecuteUpdateAsync(set => set.SetProperty(country => country.Name, "Islamic Republic of Pakistan"), TestContext.Current.CancellationToken);
            Assert.Equal(before.ETag, (await shop.CatalogueAsync()).ETag);

            await scope.ServiceProvider.GetRequiredService<ITableLookups>().InvalidateAsync<Country>(TestContext.Current.CancellationToken);
        }

        Assert.Contains((await shop.CatalogueAsync()).Find("countries")!.Entries, entry => entry.Label == "Islamic Republic of Pakistan");
    }

    [Fact]
    public async Task A_further_entity_named_with_EvictTableOn_evicts_the_set()
    {
        await using var shop = new Shop((lookups, shop) =>
        {
            Shop.Countries(lookups, shop);
            lookups.EvictTableOn<Note>("Countries");
        });
        await shop.CatalogueAsync();

        await shop.SaveAsync(context => context.Notes.Add(new Note { Text = "a translation changed" }));
        await shop.CatalogueAsync();
        await using var scope = shop.Services.CreateAsyncScope();

        Assert.Equal(2, shop.CountryReads);
        Assert.Equal(["countries"], scope.ServiceProvider.GetRequiredService<ITableLookups>().KeysFor<Note>());
    }

    [Fact]
    public async Task EvictTableOn_for_a_key_with_no_table_set_is_refused_at_first_use()
    {
        await using var shop = new Shop(
            (lookups, shop) =>
            {
                Shop.Countries(lookups, shop);
                lookups.EvictTableOn<Note>("cities");
            },
            invalidation: false);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(shop.CatalogueAsync);

        Assert.Contains("'cities'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task KeysFor_names_the_sets_over_an_entity_and_its_base_types()
    {
        await using var shop = new Shop((lookups, shop) =>
        {
            Shop.Countries(lookups, shop);
            lookups.AddTable<ShopContext, Unit>("units", unit => unit.Code, unit => unit.Code, unit => unit.Name);
            lookups.AddTable<ShopContext, TimeUnit>("time-units", unit => unit.Code, unit => unit.Code, unit => unit.Name);
        });
        await using var scope = shop.Services.CreateAsyncScope();
        var tables = scope.ServiceProvider.GetRequiredService<ITableLookups>();

        Assert.Equal(["time-units", "units"], tables.KeysFor<TimeUnit>());
        Assert.Equal(["units"], tables.KeysFor<Unit>());
        Assert.Empty(tables.KeysFor<Note>());
    }

    [Fact]
    public async Task Without_a_cache_every_read_goes_to_the_database()
    {
        await using var shop = new Shop(cache: false);

        await shop.CatalogueAsync();
        await shop.CatalogueAsync();
        await shop.SaveAsync(context => context.Countries.Add(new Country { Id = 4, Code = "SA", Name = "Saudi Arabia" }));

        Assert.Equal(2, shop.CountryReads);
    }

    [Fact]
    public void A_malformed_key_is_refused()
    {
        var lookups = new ServiceCollection().AddLookups();

        var error = Assert.Throws<ArgumentException>(() =>
            lookups.AddTable<ShopContext, Country>("1countries", country => country.Id, country => country.Code, country => country.Name));

        Assert.Equal("key", error.ParamName);
    }

    [Fact]
    public async Task A_key_registered_twice_is_refused_at_first_use()
    {
        static void Twice(LookupsBuilder lookups, Shop shop)
        {
            Shop.Countries(lookups, shop);
            lookups.AddTable<ShopContext, Unit>("Countries", unit => unit.Code, unit => unit.Code, unit => unit.Name);
        }

        // With invalidation, the first context the app creates already fails; without it, the first catalogue read.
        var onContext = Assert.Throws<InvalidOperationException>(() => new Shop(Twice));
        await using var shop = new Shop(Twice, invalidation: false);
        var onRead = await Assert.ThrowsAsync<InvalidOperationException>(shop.CatalogueAsync);

        Assert.Contains("'countries' is registered twice", onContext.Message, StringComparison.Ordinal);
        Assert.Contains("'countries' is registered twice", onRead.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddLookupInvalidation_without_a_table_set_says_what_is_missing()
    {
        using var services = new ServiceCollection().BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(() =>
            new DbContextOptionsBuilder().AddLookupInvalidation(services));

        Assert.Contains("AddTable", error.Message, StringComparison.Ordinal);
    }
}
