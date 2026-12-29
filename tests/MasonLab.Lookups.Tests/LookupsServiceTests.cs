using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.Tests;

public sealed class LookupsServiceTests
{
    private static ServiceProvider Build(Action<LookupsBuilder> configure, bool cache = true)
    {
        var services = new ServiceCollection();
        if (cache)
        {
            services.AddHybridCache();
        }

        configure(services.AddLookups());
        return services.BuildServiceProvider();
    }

    private static ILookups Lookups(ServiceProvider provider) =>
        provider.CreateScope().ServiceProvider.GetRequiredService<ILookups>();

    [Fact]
    public async Task The_catalogue_merges_providers_ordered_by_key()
    {
        using var provider = Build(lookups => lookups
            .AddEnum<FileKind>("fileKind", new Dictionary<string, string> { ["Csv"] = "CSV" })
            .AddEnum<Colour>("colour"));
        var catalogue = await Lookups(provider).GetCatalogueAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["colour", "fileKind"], catalogue.Sets.Select(set => set.Key));
        Assert.Equal("CSV", catalogue.Find("fileKind")!.Entries[0].Label);
    }

    [Fact]
    public async Task A_key_served_twice_fails_loudly()
    {
        using var provider = Build(lookups => lookups.AddEnum<Colour>("colour").AddEnum<FileKind>("Colour"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Lookups(provider).GetCatalogueAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Two_providers_with_one_key_fail_loudly()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILookupProvider>(new CountingProvider("status"));
        services.AddSingleton<ILookupProvider>(new CountingProvider("STATUS"));
        services.AddLookups();
        await using var provider = services.BuildServiceProvider();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Lookups(provider).GetCatalogueAsync(TestContext.Current.CancellationToken));
        Assert.Contains("status", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Sets_come_back_in_the_order_asked_under_an_etag_of_those_sets()
    {
        using var provider = Build(lookups => lookups.AddEnum<Colour>("colour").AddEnum<FileKind>("fileKind"));
        var lookups = Lookups(provider);
        var whole = await lookups.GetCatalogueAsync(TestContext.Current.CancellationToken);

        var result = await lookups.GetSetsAsync(["FILEKIND", "colour", "fileKind"], TestContext.Current.CancellationToken);
        var colour = await lookups.GetSetsAsync(["colour"], TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(["fileKind", "colour"], result.Catalogue!.Sets.Select(set => set.Key));
        Assert.Equal(LookupCatalogue.ComputeETag(result.Catalogue.Sets), result.Catalogue.ETag);
        Assert.NotEqual(whole.ETag, result.Catalogue.ETag);
        Assert.NotEqual(colour.Catalogue!.ETag, result.Catalogue.ETag);
    }

    [Fact]
    public async Task Only_the_sets_asked_are_read()
    {
        var status = new CountingProvider("status");
        var stage = new CountingProvider("stage");
        var services = new ServiceCollection();
        services.AddSingleton<ILookupProvider>(status);
        services.AddSingleton<ILookupProvider>(stage);
        services.AddLookups();
        await using var provider = services.BuildServiceProvider();

        await Lookups(provider).GetSetsAsync(["status"], TestContext.Current.CancellationToken);

        Assert.Equal(1, status.Reads);
        Assert.Equal(0, stage.Reads);
    }

    [Fact]
    public async Task Unknown_keys_are_named()
    {
        using var provider = Build(lookups => lookups.AddEnum<Colour>("colour"));

        var result = await Lookups(provider).GetSetsAsync(["colour", "size", "weight"], TestContext.Current.CancellationToken);

        Assert.Equal(LookupError.UnknownKey, result.Error);
        Assert.Equal(["size", "weight"], result.Keys);
    }

    [Fact]
    public async Task A_cached_set_is_read_once_until_invalidated()
    {
        var counting = new CountingProvider("status");
        var services = new ServiceCollection();
        services.AddHybridCache();
        services.AddSingleton<ILookupProvider>(counting);
        services.AddLookups();
        await using var provider = services.BuildServiceProvider();
        var cancellation = TestContext.Current.CancellationToken;

        var first = await Lookups(provider).GetCatalogueAsync(cancellation);
        await Lookups(provider).GetCatalogueAsync(cancellation);
        Assert.Equal(1, counting.Reads);

        counting.Label = "Two";
        await Lookups(provider).InvalidateAsync("STATUS", cancellation);
        var second = await Lookups(provider).GetCatalogueAsync(cancellation);

        Assert.Equal(2, counting.Reads);
        Assert.Equal("Two", second.Sets[0].Entries[0].Label);
        Assert.NotEqual(first.ETag, second.ETag);
    }

    [Fact]
    public async Task Without_a_cache_every_read_asks_the_provider()
    {
        var counting = new CountingProvider("status");
        var services = new ServiceCollection();
        services.AddSingleton<ILookupProvider>(counting);
        services.AddLookups();
        await using var provider = services.BuildServiceProvider();

        await Lookups(provider).GetCatalogueAsync(TestContext.Current.CancellationToken);
        await Lookups(provider).GetCatalogueAsync(TestContext.Current.CancellationToken);
        await Lookups(provider).InvalidateAsync("status", TestContext.Current.CancellationToken);

        Assert.Equal(2, counting.Reads);
    }

    [Fact]
    public async Task Scoped_sets_need_a_scope()
    {
        using var provider = Build(lookups => lookups.AddScopedProvider<TeamProvider>());

        var result = await Lookups(provider).GetScopedSetsAsync(["team"], TestContext.Current.CancellationToken);

        Assert.Equal(LookupError.NoScope, result.Error);
    }

    [Fact]
    public async Task Scoped_sets_are_read_and_cached_per_scope()
    {
        var teams = new TeamProvider();
        var services = new ServiceCollection();
        services.AddHybridCache();
        services.AddSingleton<IScopedLookupProvider>(teams);
        string? current = "org-1";
        services.AddLookups().AddScope(_ => current);
        await using var provider = services.BuildServiceProvider();
        var cancellation = TestContext.Current.CancellationToken;

        var one = await Lookups(provider).GetScopedSetsAsync(["ledger", "team"], cancellation);
        await Lookups(provider).GetScopedSetsAsync(["team"], cancellation);
        current = "org-2";
        var two = await Lookups(provider).GetScopedSetsAsync(["team"], cancellation);

        Assert.Equal(["ledger", "team"], one.Catalogue!.Sets.Select(set => set.Key));
        Assert.Equal("team-org-1", one.Catalogue.Find("team")!.Entries[0].Name);
        Assert.Equal("team-org-2", two.Catalogue!.Sets[0].Entries[0].Name);
        Assert.Equal(3, teams.Reads);

        await Lookups(provider).InvalidateScopedAsync("team", "org-2", cancellation);
        await Lookups(provider).GetScopedSetsAsync(["team"], cancellation);
        Assert.Equal(4, teams.Reads);

        await Lookups(provider).InvalidateScopedAsync("team", cancellationToken: cancellation);
        current = "org-1";
        await Lookups(provider).GetScopedSetsAsync(["team"], cancellation);
        Assert.Equal(5, teams.Reads);
    }

    [Fact]
    public async Task The_scope_function_is_read_on_every_use_within_one_service_scope()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IScopedLookupProvider, TeamProvider>();
        string? current = "org-1";
        services.AddLookups().AddScope(_ => current);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var lookups = scope.ServiceProvider.GetRequiredService<ILookups>();
        var cancellation = TestContext.Current.CancellationToken;

        var one = await lookups.GetScopedSetsAsync(["team"], cancellation);
        current = "org-2";
        var two = await lookups.GetScopedSetsAsync(["team"], cancellation);

        Assert.Equal("team-org-1", one.Catalogue!.Sets[0].Entries[0].Name);
        Assert.Equal("team-org-2", two.Catalogue!.Sets[0].Entries[0].Name);
    }

    [Fact]
    public async Task Scoped_keys_are_checked_before_the_scope()
    {
        using var provider = Build(lookups => lookups.AddScopedProvider<TeamProvider>().AddScope<TestScope>());

        var result = await Lookups(provider).GetScopedSetsAsync(["nope"], TestContext.Current.CancellationToken);

        Assert.Equal(LookupError.UnknownKey, result.Error);
    }

    [Fact]
    public void All_keys_lists_shared_and_scoped_keys_once()
    {
        using var provider = Build(lookups => lookups.AddEnum<Colour>("colour").AddScopedProvider<TeamProvider>());

        Assert.Equal(["colour", "ledger", "team"], Lookups(provider).AllKeys());
    }

    [Fact]
    public void A_malformed_enum_key_is_refused_at_registration() =>
        Assert.Throws<ArgumentException>(() => new ServiceCollection().AddLookups().AddEnum<Colour>("1colour"));

    [Fact]
    public async Task Invalidate_all_evicts_shared_and_scoped_sets_of_every_scope()
    {
        var status = new CountingProvider("status");
        var teams = new TeamProvider();
        var services = new ServiceCollection();
        services.AddHybridCache();
        services.AddSingleton<ILookupProvider>(status);
        services.AddSingleton<IScopedLookupProvider>(teams);
        string? current = "org-1";
        services.AddLookups().AddScope(_ => current);
        await using var provider = services.BuildServiceProvider();
        var cancellation = TestContext.Current.CancellationToken;

        async Task ReadEverythingAsync()
        {
            current = "org-1";
            await Lookups(provider).GetCatalogueAsync(cancellation);
            await Lookups(provider).GetScopedSetsAsync(["team"], cancellation);
            current = "org-2";
            await Lookups(provider).GetScopedSetsAsync(["team"], cancellation);
        }

        await ReadEverythingAsync();
        await ReadEverythingAsync();
        Assert.Equal((1, 2), (status.Reads, teams.Reads));

        await Lookups(provider).InvalidateAllAsync(cancellation);
        await ReadEverythingAsync();
        Assert.Equal((2, 4), (status.Reads, teams.Reads));
    }

    [Fact]
    public async Task Enum_sets_can_be_valued_by_name_and_other_sets_are_left_alone()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILookupProvider>(new CountingProvider("status"));
        services.AddLookups(options => options.EnumValuesByName = true)
            .AddEnum<Colour>("colour")
            .AddEnum<FileKind>("fileKind", new Dictionary<string, string> { ["Csv"] = "CSV" });
        await using var provider = services.BuildServiceProvider();

        var catalogue = await Lookups(provider).GetCatalogueAsync(TestContext.Current.CancellationToken);

        var colour = catalogue.Find("colour")!.Entries;
        Assert.Equal(["Green", "Red", "Blue", "Navy"], colour.Select(entry => entry.Value));
        Assert.Equal(colour.Select(entry => entry.Name), colour.Select(entry => entry.Value));
        Assert.Equal("CSV", catalogue.Find("fileKind")!.Entries[0].Label);
        Assert.Equal("1", catalogue.Find("status")!.Entries[0].Value);
    }

    [Fact]
    public async Task Invalidating_a_key_evicts_its_scoped_sets_of_every_scope_and_nothing_else()
    {
        var status = new CountingProvider("status");
        var teams = new TeamProvider();
        var services = new ServiceCollection();
        services.AddHybridCache();
        services.AddSingleton<ILookupProvider>(status);
        services.AddSingleton<IScopedLookupProvider>(teams);
        string? current = "org-1";
        services.AddLookups().AddScope(_ => current);
        await using var provider = services.BuildServiceProvider();
        var cancellation = TestContext.Current.CancellationToken;

        async Task ReadEverythingAsync()
        {
            current = "org-1";
            await Lookups(provider).GetCatalogueAsync(cancellation);
            await Lookups(provider).GetScopedSetsAsync(["team"], cancellation);
            current = "org-2";
            await Lookups(provider).GetScopedSetsAsync(["team"], cancellation);
        }

        await ReadEverythingAsync();
        await Lookups(provider).InvalidateAsync("team", cancellation);
        await ReadEverythingAsync();
        Assert.Equal((1, 4), (status.Reads, teams.Reads));

        await Lookups(provider).InvalidateAsync("status", cancellation);
        await ReadEverythingAsync();
        Assert.Equal((2, 4), (status.Reads, teams.Reads));
    }

    [Theory]
    [InlineData(false, true, "Green", "0")]
    [InlineData(true, false, "1", "Csv")]
    public async Task An_enum_set_can_choose_its_own_values_over_the_option(
        bool optionByName, bool colourByName, string firstColour, string firstFileKind)
    {
        var services = new ServiceCollection();
        services.AddLookups(options => options.EnumValuesByName = optionByName)
            .AddEnum<Colour>("colour", valuesByName: colourByName)
            .AddEnum<FileKind>("fileKind");
        await using var provider = services.BuildServiceProvider();

        var catalogue = await Lookups(provider).GetCatalogueAsync(TestContext.Current.CancellationToken);

        Assert.Equal(firstColour, catalogue.Find("colour")!.Entries[0].Value);
        Assert.Equal(firstFileKind, catalogue.Find("fileKind")!.Entries[0].Value);
    }

    [Fact]
    public async Task Invalidating_a_scope_evicts_its_sets_of_every_key_and_nothing_else()
    {
        var status = new CountingProvider("status");
        var teams = new TeamProvider();
        var services = new ServiceCollection();
        services.AddHybridCache();
        services.AddSingleton<ILookupProvider>(status);
        services.AddSingleton<IScopedLookupProvider>(teams);
        string? current = "org-1";
        services.AddLookups().AddScope(_ => current);
        await using var provider = services.BuildServiceProvider();
        var cancellation = TestContext.Current.CancellationToken;

        async Task ReadEverythingAsync()
        {
            await Lookups(provider).GetCatalogueAsync(cancellation);
            foreach (var scope in new[] { "org-1", "org-2" })
            {
                current = scope;
                await Lookups(provider).GetScopedSetsAsync(["team", "ledger"], cancellation);
            }
        }

        await ReadEverythingAsync();
        await Lookups(provider).InvalidateScopeAsync("org-1", cancellation);
        await ReadEverythingAsync();

        Assert.Equal((1, 6), (status.Reads, teams.Reads));
    }

    [Theory]
    [InlineData(false, null, false)]
    [InlineData(true, null, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    public async Task An_enum_set_keeps_retired_members_by_its_own_choice_or_the_option(
        bool option, bool? colourChoice, bool purpleKept)
    {
        var services = new ServiceCollection();
        services.AddLookups(options => options.KeepRetiredEnumMembers = option)
            .AddEnum<Colour>("colour", keepRetired: colourChoice);
        await using var provider = services.BuildServiceProvider();

        var catalogue = await Lookups(provider).GetCatalogueAsync(TestContext.Current.CancellationToken);
        var purple = catalogue.Find("colour")!.Entries.SingleOrDefault(entry => entry.Name == "Purple");

        Assert.Equal(purpleKept, purple is not null);
        Assert.True(purple is null || EnumLookups.IsRetired(purple));
    }
}
