using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace MasonLab.Lookups;

/// <summary>Lookup entries from compiled enums, and the default labels for them.</summary>
public static class EnumLookups
{
    /// <summary>
    /// One entry per member of <typeparamref name="TEnum"/>: the value is the member's number, the name its C# name and
    /// the label its <see cref="Humanize"/>d name. Ordered by number (then name), so reordering the source never
    /// changes the ETag. Members marked <see cref="ObsoleteAttribute"/>, or matching <paramref name="isRetired"/>, are
    /// left out but keep their numbers reserved. <paramref name="attributes"/> gives a member's facets; an empty map is
    /// stored as none.
    /// </summary>
    public static IReadOnlyList<LookupEntry> From<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] TEnum>(
        Func<TEnum, bool>? isRetired = null,
        Func<TEnum, IReadOnlyDictionary<string, string>?>? attributes = null)
        where TEnum : struct, Enum =>
        [.. typeof(TEnum)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.GetCustomAttribute<ObsoleteAttribute>() is null)
            .Select(field => (field.Name, Member: (TEnum)field.GetValue(null)!))
            .Where(member => isRetired is null || !isRetired(member.Member))
            .Select(member => (member.Name, member.Member, Number: Convert.ToInt64(member.Member, CultureInfo.InvariantCulture)))
            .OrderBy(member => member.Number)
            .ThenBy(member => member.Name, StringComparer.Ordinal)
            .Select(member => new LookupEntry(
                member.Number.ToString(CultureInfo.InvariantCulture),
                member.Name,
                Humanize(member.Name),
                attributes?.Invoke(member.Member) is { Count: > 0 } facets ? facets : null))];

    /// <summary>
    /// The same entries with the labels <paramref name="labels"/> gives by entry name, for a member whose humanized
    /// name reads badly (<c>Csv</c> to "CSV"). The value and name stay, so clients keep branching on the name.
    /// </summary>
    public static IReadOnlyList<LookupEntry> Relabel(
        IReadOnlyList<LookupEntry> entries, IReadOnlyDictionary<string, string> labels)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(labels);
        return [.. entries.Select(entry => labels.TryGetValue(entry.Name, out var label) ? entry with { Label = label } : entry)];
    }

    /// <summary>
    /// The same entries valued by name, for an API that reads enums by name (see
    /// <see cref="LookupOptions.EnumValuesByName"/>). Order, labels and attributes stay.
    /// </summary>
    public static IReadOnlyList<LookupEntry> ValuedByName(IReadOnlyList<LookupEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return [.. entries.Select(entry => entry with { Value = entry.Name })];
    }

    /// <summary>
    /// A label from a PascalCase name, keeping acronym runs whole: <c>DateTime</c> to "Date Time", <c>URLPath</c> to
    /// "URL Path", <c>Http2</c> to "Http2".
    /// </summary>
    public static string Humanize(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        var builder = new StringBuilder(name.Length + 8);
        for (var index = 0; index < name.Length; index++)
        {
            var character = name[index];
            var startsWord = index > 0
                && char.IsUpper(character)
                && (!char.IsUpper(name[index - 1]) || (index + 1 < name.Length && char.IsLower(name[index + 1])));
            if (startsWord)
            {
                builder.Append(' ');
            }

            builder.Append(character);
        }

        return builder.ToString();
    }
}
