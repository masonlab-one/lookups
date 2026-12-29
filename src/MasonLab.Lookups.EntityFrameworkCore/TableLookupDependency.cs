namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>A further entity type whose changes evict the table set <paramref name="Key"/>, from <c>EvictTableOn</c>.</summary>
internal sealed record TableLookupDependency(string Key, Type EntityType);
