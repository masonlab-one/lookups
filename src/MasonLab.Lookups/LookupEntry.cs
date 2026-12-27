using System.Text.Json.Serialization;

namespace MasonLab.Lookups;

/// <summary>
/// One choice in a lookup set. Clients branch on <see cref="Name"/>, never on <see cref="Label"/>, which may be
/// reworded. <see cref="Attributes"/> carries per-entry facets (a colour, a group, a flag), so a picker needs no second
/// call; it is null when the entry has none.
/// </summary>
/// <param name="Value">The value stored or sent: an enum's number, a row's id, a code.</param>
/// <param name="Name">A stable name for code to branch on: an enum member's name, a row's code.</param>
/// <param name="Label">The text to show.</param>
/// <param name="Attributes">Per-entry facets, or null.</param>
public sealed record LookupEntry(
    string Value,
    string Name,
    string Label,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string>? Attributes = null);
