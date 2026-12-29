namespace MasonLab.Lookups;

/// <summary>How lookup sets are cached. Caching needs a <c>HybridCache</c> registered; without one, every read asks the provider.</summary>
public sealed class LookupOptions
{
    /// <summary>How long a set stays cached. Default 1 hour; writers evict sooner with <see cref="ILookups.InvalidateAsync"/>.</summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(1);

    /// <summary>The prefix of every cache key and tag, so lookup entries never collide with an app's own. Default <c>lookups</c>.</summary>
    public string CachePrefix { get; set; } = "lookups";

    /// <summary>
    /// Values every enum set's entries by member name instead of number, for an API that reads enums by name: the
    /// entry for <c>Priority.High</c> then has value <c>High</c>, the same as its name. Off by default. Order, labels
    /// and attributes stay as they are; the ETag changes with the values. A set registered with its own
    /// <c>valuesByName</c> argument keeps that choice.
    /// </summary>
    public bool EnumValuesByName { get; set; }

    /// <summary>
    /// Keeps retired enum members (<see cref="ObsoleteAttribute"/>, or matching <c>isRetired</c>) in their sets, marked
    /// with the attribute <c>"retired": "true"</c>: rows that still hold a retired value show its label, and the client
    /// packages leave the member out of their options. Off by default, so retired members are left out. Turn it on
    /// only once the clients are on a version that reads the mark. A set registered with its own <c>keepRetired</c>
    /// argument keeps that choice.
    /// </summary>
    public bool KeepRetiredEnumMembers { get; set; }
}
