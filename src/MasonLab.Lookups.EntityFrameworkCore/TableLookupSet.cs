namespace MasonLab.Lookups.EntityFrameworkCore;

/// <summary>
/// One set registered with <c>AddTable</c>: its key, the context
/// and entity it reads, and how to read it with the services of the current scope.
/// </summary>
internal sealed record TableLookupSet(
    string Key,
    Type ContextType,
    Type EntityType,
    Func<IServiceProvider, CancellationToken, Task<IReadOnlyList<LookupEntry>>> Read);
