using System.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.Lookups.EntityFrameworkCore.Tests;

public sealed class TransactionTests
{
    private static readonly Country Saudi = new() { Id = 4, Code = "SA", Name = "Saudi Arabia" };

    [Fact]
    public async Task A_save_in_an_open_transaction_is_evicted_at_commit_not_before()
    {
        await using var shop = new Shop();
        var before = await shop.CatalogueAsync();
        await using var scope = shop.Services.CreateAsyncScope();
        var context = Shop.Context(scope);
        await using var transaction = await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);

        context.Countries.Add(Saudi);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var uncommitted = await shop.CatalogueAsync();
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        var committed = await shop.CatalogueAsync();

        Assert.Equal(before.ETag, uncommitted.ETag);
        Assert.NotEqual(before.ETag, committed.ETag);
        Assert.Contains(committed.Find("countries")!.Entries, entry => entry.Name == "SA");
        Assert.Equal(2, shop.CountryReads);
    }

    [Fact]
    public async Task A_synchronous_commit_evicts_too()
    {
        await using var shop = new Shop();
        await shop.CatalogueAsync();

        using (var scope = shop.Services.CreateScope())
        {
            var context = Shop.Context(scope);
            using var transaction = context.Database.BeginTransaction();
            context.Countries.Add(Saudi);
            context.SaveChanges();
            Assert.Equal(1, shop.CountryReads);
            transaction.Commit();
        }

        Assert.Contains((await shop.CatalogueAsync()).Find("countries")!.Entries, entry => entry.Name == "SA");
    }

    [Fact]
    public async Task Several_saves_in_one_transaction_are_evicted_together_at_commit()
    {
        await using var shop = new Shop((lookups, shop) =>
        {
            Shop.Countries(lookups, shop);
            lookups.AddTable<ShopContext, Unit>("units", unit => unit.Code, unit => unit.Code, unit => unit.Name);
        });
        var before = await shop.CatalogueAsync();
        await using (var scope = shop.Services.CreateAsyncScope())
        {
            var context = Shop.Context(scope);
            await using var transaction = await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            context.Countries.Add(Saudi);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            context.Units.Add(new Unit { Id = Guid.NewGuid(), Code = "kg", Name = "Kilogram" });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            Assert.Equal(before.ETag, (await shop.CatalogueAsync()).ETag);
            await transaction.CommitAsync(TestContext.Current.CancellationToken);
        }

        var after = await shop.CatalogueAsync();

        Assert.Contains(after.Find("countries")!.Entries, entry => entry.Name == "SA");
        Assert.Contains(after.Find("units")!.Entries, entry => entry.Name == "kg");
    }

    [Fact]
    public async Task A_rolled_back_transaction_evicts_nothing()
    {
        await using var shop = new Shop();
        var before = await shop.CatalogueAsync();
        await using (var scope = shop.Services.CreateAsyncScope())
        {
            var context = Shop.Context(scope);
            await using var transaction = await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            context.Countries.Add(Saudi);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            await transaction.RollbackAsync(TestContext.Current.CancellationToken);
        }

        var after = await shop.CatalogueAsync();

        Assert.Equal(before.ETag, after.ETag);
        Assert.Equal(1, shop.CountryReads);
    }

    [Fact]
    public async Task A_transaction_disposed_without_commit_leaves_nothing_for_the_next_one()
    {
        await using var shop = new Shop(kind: Shop.ContextKind.Pooled);
        var before = await shop.CatalogueAsync();
        await using (var scope = shop.Services.CreateAsyncScope())
        {
            var context = Shop.Context(scope);
            await using (await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken))
            {
                context.Countries.Add(Saudi);
                await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            context.ChangeTracker.Clear();
            await using var next = await context.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            context.Notes.Add(new Note { Text = "unrelated" });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            await next.CommitAsync(TestContext.Current.CancellationToken);
        }

        Assert.Equal(before.ETag, (await shop.CatalogueAsync()).ETag);
        Assert.Equal(1, shop.CountryReads);
    }

    [Fact]
    public async Task A_save_in_a_TransactionScope_is_evicted_when_the_scope_completes()
    {
        await using var shop = new Shop(allowAmbientTransactions: true);
        var before = await shop.CatalogueAsync();
        await using var scope = shop.Services.CreateAsyncScope();
        var context = Shop.Context(scope);

        using (var ambient = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            context.Countries.Add(Saudi);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            Assert.Equal(before.ETag, (await shop.CatalogueAsync()).ETag);
            ambient.Complete();
        }

        Assert.NotEqual(before.ETag, (await shop.CatalogueAsync()).ETag);
    }

    [Fact]
    public async Task A_TransactionScope_that_does_not_complete_evicts_nothing()
    {
        await using var shop = new Shop(allowAmbientTransactions: true);
        var before = await shop.CatalogueAsync();
        await using var scope = shop.Services.CreateAsyncScope();
        var context = Shop.Context(scope);

        using (new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            context.Countries.Add(Saudi);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        Assert.Equal(before.ETag, (await shop.CatalogueAsync()).ETag);
        Assert.Equal(1, shop.CountryReads);
    }

    [Fact]
    public async Task A_transaction_from_UseTransaction_is_evicted_at_the_save_and_again_at_commit()
    {
        await using var shop = new Shop();
        var before = await shop.CatalogueAsync();
        await using var scope = shop.Services.CreateAsyncScope();
        var context = Shop.Context(scope);
        var connection = context.Database.GetDbConnection();
        await using var own = await connection.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await context.Database.UseTransactionAsync(own, TestContext.Current.CancellationToken);

        context.Countries.Add(Saudi);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        await own.CommitAsync(TestContext.Current.CancellationToken);
        await context.Database.UseTransactionAsync(null, TestContext.Current.CancellationToken);

        Assert.NotEqual(before.ETag, (await shop.CatalogueAsync()).ETag);
    }

    [Fact]
    public async Task A_save_with_no_transaction_of_yours_is_evicted_when_it_returns()
    {
        await using var shop = new Shop();
        var before = await shop.CatalogueAsync();

        await shop.SaveAsync(context => context.Countries.Add(Saudi));

        Assert.NotEqual(before.ETag, (await shop.CatalogueAsync()).ETag);
    }
}
