namespace MasonLab.Lookups;

/// <summary>
/// The scope from <see cref="LookupsBuilder.AddScope(Func{IServiceProvider, string?})"/>, read again on every use, so
/// one service scope that serves several tenants in turn, such as a background job, reads each tenant's sets.
/// </summary>
internal sealed class DelegateLookupScope(IServiceProvider services, Func<IServiceProvider, string?> current) : ILookupScope
{
    public string? Current => current(services);
}
