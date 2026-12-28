namespace MasonLab.Lookups;

/// <summary>One enum set registered with <see cref="LookupsBuilder.AddEnum{TEnum}"/>: its key, how to build it, and its own choice of values by name.</summary>
internal sealed record EnumLookupSet(string Key, Func<IReadOnlyList<LookupEntry>> Build, bool? ValuesByName);
