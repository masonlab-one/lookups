namespace MasonLab.Lookups;

/// <summary>
/// One enum set registered with <see cref="LookupsBuilder.AddEnum{TEnum}"/>: its key, how to build it with or without
/// its retired members, and its own choices of values by name and of keeping retired members.
/// </summary>
internal sealed record EnumLookupSet(string Key, Func<bool, IReadOnlyList<LookupEntry>> Build, bool? ValuesByName, bool? KeepRetired);
