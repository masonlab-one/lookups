namespace MasonLab.Lookups.Tests;

public enum Colour
{
    Red = 3,
    Green = 1,

    [Obsolete("Retired.")]
    Purple = 2,

    Blue = 5,
    Navy = Blue,
}

public enum Severity
{
    Low = 1,

    [Obsolete("Renamed to Low.")]
    Minor = Low,

    [Obsolete("Retired.")]
    Critical = 9,

    High = 2,
}

public enum FileKind
{
    Csv,
    Xlsx,
    PdfReport,
}

/// <summary>A provider that counts its reads, so tests can see the cache at work.</summary>
public sealed class CountingProvider(params string[] keys) : ILookupProvider
{
    public int Reads { get; private set; }

    public string Label { get; set; } = "One";

    public IReadOnlyCollection<string> Keys => keys;

    public Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, CancellationToken cancellationToken = default)
    {
        Reads++;
        return Task.FromResult<IReadOnlyList<LookupEntry>>([new LookupEntry("1", key + "One", Label)]);
    }
}

/// <summary>Sets that differ per scope: each entry names the scope it was read for.</summary>
public sealed class TeamProvider : IScopedLookupProvider
{
    public int Reads { get; private set; }

    public IReadOnlyCollection<string> Keys => ["team", "ledger"];

    public Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, string scope, CancellationToken cancellationToken = default)
    {
        Reads++;
        return Task.FromResult<IReadOnlyList<LookupEntry>>([new LookupEntry("1", $"{key}-{scope}", $"{key} of {scope}")]);
    }
}

/// <summary>A scope the test sets.</summary>
public sealed class TestScope : ILookupScope
{
    public static string? Value { get; set; }

    public string? Current => Value;
}

/// <summary>An app's own type that carries a lookup set key.</summary>
public sealed record SavedFilter(string SetKey, string Value);
