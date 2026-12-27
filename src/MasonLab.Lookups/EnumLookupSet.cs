namespace MasonLab.Lookups;

/// <summary>One enum set registered with <see cref="LookupsBuilder.AddEnum{TEnum}"/>: its key and how to build it.</summary>
internal sealed record EnumLookupSet(string Key, Func<IReadOnlyList<LookupEntry>> Build);
