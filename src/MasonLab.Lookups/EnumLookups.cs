using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace MasonLab.Lookups;

/// <summary>Lookup entries from compiled enums, and the default labels for them.</summary>
public static class EnumLookups
{
    /// <summary>The attribute that marks a retired entry kept for labels: <c>"retired": "true"</c>.</summary>
    public const string RetiredAttribute = "retired";

    /// <summary>
    /// One entry per member of <typeparamref name="TEnum"/>: the value is the member's number, the name its C# name and
    /// the label its <see cref="Humanize"/>d name. Ordered by number (then name), so reordering the source never
    /// changes the ETag. Members marked <see cref="ObsoleteAttribute"/>, or matching <paramref name="isRetired"/>, are
    /// retired: left out, or with <paramref name="keepRetired"/> kept with the attribute <see cref="RetiredAttribute"/>,
    /// so old rows still find their label while clients leave the member out of their options. A retired member whose
    /// number a current member also has is always left out. <paramref name="attributes"/> gives a member's facets; an
    /// empty map is stored as none.
    /// </summary>
    public static IReadOnlyList<LookupEntry> From<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] TEnum>(
        Func<TEnum, bool>? isRetired = null,
        Func<TEnum, IReadOnlyDictionary<string, string>?>? attributes = null,
        bool keepRetired = false)
        where TEnum : struct, Enum
    {
        var members = typeof(TEnum)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field =>
            {
                var member = (TEnum)field.GetValue(null)!;
                var retired = field.GetCustomAttribute<ObsoleteAttribute>() is not null || (isRetired?.Invoke(member) ?? false);
                return (field.Name, Member: member, Number: Convert.ToInt64(member, CultureInfo.InvariantCulture), Retired: retired);
            })
            .ToList();
        var currentNumbers = members.Where(member => !member.Retired).Select(member => member.Number).ToHashSet();

        return [.. members
            .Where(member => !member.Retired || (keepRetired && !currentNumbers.Contains(member.Number)))
            .OrderBy(member => member.Number)
            .ThenBy(member => member.Name, StringComparer.Ordinal)
            .Select(member => new LookupEntry(
                member.Number.ToString(CultureInfo.InvariantCulture),
                member.Name,
                Humanize(member.Name),
                AttributesOf(attributes?.Invoke(member.Member), member.Retired)))];
    }

    /// <summary>Whether the entry is a retired one kept for labels (see <see cref="RetiredAttribute"/>).</summary>
    public static bool IsRetired(LookupEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Attributes?.TryGetValue(RetiredAttribute, out var retired) == true && retired == "true";
    }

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

    private static IReadOnlyDictionary<string, string>? AttributesOf(IReadOnlyDictionary<string, string>? facets, bool retired)
    {
        if (!retired)
        {
            return facets is { Count: > 0 } ? facets : null;
        }

        var withRetired = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, value) in facets ?? ReadOnlyDictionary<string, string>.Empty)
        {
            withRetired[name] = value;
        }

        withRetired[RetiredAttribute] = "true";
        return withRetired;
    }
}
