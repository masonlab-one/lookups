using Microsoft.EntityFrameworkCore;

namespace MasonLab.Lookups.EntityFrameworkCore.Tests;

public sealed class Country
{
    public int Id { get; set; }

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }
}

public class Unit
{
    public Guid Id { get; set; }

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";
}

public sealed class TimeUnit : Unit
{
    public int Seconds { get; set; }
}

public sealed class Note
{
    public int Id { get; set; }

    public string Text { get; set; } = "";
}

public class ShopContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Country> Countries => Set<Country>();

    public DbSet<Unit> Units => Set<Unit>();

    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<TimeUnit>();
}
