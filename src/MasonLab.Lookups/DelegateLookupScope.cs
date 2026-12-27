namespace MasonLab.Lookups;

/// <summary>The scope from <see cref="LookupsBuilder.AddScope(Func{IServiceProvider, string?})"/>, read once per request.</summary>
internal sealed class DelegateLookupScope(string? current) : ILookupScope
{
    public string? Current { get; } = current;
}
