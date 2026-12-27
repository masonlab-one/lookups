namespace MasonLab.Lookups;

/// <summary>Why a request for lookup sets was refused.</summary>
public enum LookupError
{
    /// <summary>Not refused.</summary>
    None = 0,

    /// <summary>No key was given.</summary>
    NoKeys = 1,

    /// <summary>More than <see cref="LookupKeys.MaxKeys"/> keys were asked for at once.</summary>
    TooManyKeys = 2,

    /// <summary>A key is not well formed (see <see cref="LookupKeys.IsWellFormed"/>).</summary>
    MalformedKey = 3,

    /// <summary>No provider serves a key.</summary>
    UnknownKey = 4,

    /// <summary>Scoped sets were asked for outside any scope.</summary>
    NoScope = 5,
}
