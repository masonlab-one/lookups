namespace MasonLab.Lookups;

/// <summary>The rules for lookup set keys in a request.</summary>
public static class LookupKeys
{
    /// <summary>The most keys one request may name.</summary>
    public const int MaxKeys = 32;

    /// <summary>The longest key.</summary>
    public const int MaxKeyLength = 64;

    /// <summary>
    /// True for a key that starts with an ASCII letter and continues with letters, digits, <c>.</c>, <c>_</c> or
    /// <c>-</c>, up to <see cref="MaxKeyLength"/> characters.
    /// </summary>
    public static bool IsWellFormed(string? key) =>
        !string.IsNullOrEmpty(key)
        && key.Length <= MaxKeyLength
        && char.IsAsciiLetter(key[0])
        && key.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-');

    /// <summary>The keys of a comma-separated list such as <c>module,feature</c>, trimmed, empty items dropped.</summary>
    public static IReadOnlyList<string> Split(string? keys) =>
        string.IsNullOrWhiteSpace(keys)
            ? []
            : keys.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Checks <paramref name="keys"/> and returns them without duplicates (ignoring case, first spelling kept), or
    /// the reason they are refused.
    /// </summary>
    public static LookupResult? Check(IReadOnlyList<string> keys, out IReadOnlyList<string> distinct)
    {
        ArgumentNullException.ThrowIfNull(keys);
        distinct = [.. keys.Distinct(StringComparer.OrdinalIgnoreCase)];
        if (distinct.Count == 0)
        {
            return LookupResult.Failure(LookupError.NoKeys);
        }

        if (distinct.Count > MaxKeys)
        {
            return LookupResult.Failure(LookupError.TooManyKeys);
        }

        var malformed = distinct.Where(key => !IsWellFormed(key)).ToList();
        return malformed.Count > 0 ? LookupResult.Failure(LookupError.MalformedKey, malformed) : null;
    }
}
