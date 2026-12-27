namespace MasonLab.Lookups;

/// <summary>
/// Names the current scope for <see cref="IScopedLookupProvider"/> sets: usually the signed-in user's organization or
/// tenant id. Register one with <see cref="LookupsBuilder.AddScope{TScope}"/>.
/// </summary>
public interface ILookupScope
{
    /// <summary>The current scope, or null when the caller is outside any (scoped sets are then refused).</summary>
    string? Current { get; }
}
