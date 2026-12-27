namespace MasonLab.Lookups;

/// <summary>The sets asked for, or why they were refused and which keys were at fault.</summary>
/// <param name="Catalogue">The sets, in the order asked for; null when refused.</param>
/// <param name="Error">Why the request was refused, or <see cref="LookupError.None"/>.</param>
/// <param name="Keys">The keys at fault: unknown or malformed ones. Empty when not refused.</param>
public sealed record LookupResult(LookupCatalogue? Catalogue, LookupError Error, IReadOnlyList<string> Keys)
{
    /// <summary>True when <see cref="Catalogue"/> holds the sets.</summary>
    public bool IsSuccess => Error == LookupError.None;

    /// <summary>A successful result.</summary>
    public static LookupResult Success(LookupCatalogue catalogue) => new(catalogue, LookupError.None, []);

    /// <summary>A refusal for <paramref name="keys"/>.</summary>
    public static LookupResult Failure(LookupError error, params IReadOnlyList<string> keys) => new(null, error, keys);

    /// <summary>One English sentence for a problem detail or a log, naming the keys at fault.</summary>
    public string Describe() => Error switch
    {
        LookupError.None => "The lookup sets were found.",
        LookupError.NoKeys => "Name at least one lookup set.",
        LookupError.TooManyKeys => $"At most {LookupKeys.MaxKeys} lookup sets can be requested at once.",
        LookupError.MalformedKey =>
            $"A lookup set key starts with a letter and contains only letters, digits, '.', '_' or '-', up to {LookupKeys.MaxKeyLength} characters: {string.Join(", ", Keys)}.",
        LookupError.UnknownKey => $"No lookup set is registered for: {string.Join(", ", Keys)}.",
        LookupError.NoScope => "These lookup sets belong to a scope, and the caller is outside any.",
        _ => Error.ToString(),
    };
}
