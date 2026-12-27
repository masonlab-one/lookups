using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;

namespace MasonLab.Lookups;

/// <summary>
/// Lookup sets under one strong ETag computed over all of them, so a client never mixes sets from two versions and
/// can revalidate everything it holds with one <c>If-None-Match</c>.
/// </summary>
/// <param name="ETag">A quoted strong entity tag, such as <c>"9f86d081884c7d659a2feaa0c55ad015"</c>.</param>
/// <param name="Sets">The sets, in the order they were asked for, or by key for the whole catalogue.</param>
public sealed record LookupCatalogue(string ETag, IReadOnlyList<LookupSet> Sets)
{
    /// <summary>A catalogue of <paramref name="sets"/>, in the given order, with its ETag computed.</summary>
    public static LookupCatalogue Create(IEnumerable<LookupSet> sets)
    {
        ArgumentNullException.ThrowIfNull(sets);
        IReadOnlyList<LookupSet> list = [.. sets];
        return new LookupCatalogue(ComputeETag(list), list);
    }

    /// <summary>The set with <paramref name="key"/>, ignoring case; null when there is none.</summary>
    public LookupSet? Find(string key) =>
        Sets.FirstOrDefault(set => string.Equals(set.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A strong ETag over every key, value, name, label and attribute, so a reworded label changes it too. Fields are
    /// separated by control characters so adjacent values cannot run together. The first 128 bits of SHA-256, as hex.
    /// </summary>
    public static string ComputeETag(IEnumerable<LookupSet> sets)
    {
        ArgumentNullException.ThrowIfNull(sets);
        const char separator = (char)0x1F;
        const char attributeMarker = (char)0x1E;
        var builder = new StringBuilder();
        foreach (var set in sets)
        {
            builder.Append(set.Key).Append(separator);
            foreach (var entry in set.Entries)
            {
                builder.Append(entry.Value).Append(separator)
                    .Append(entry.Name).Append(separator)
                    .Append(entry.Label).Append(separator);

                // Only entries with attributes add bytes, so a set without any keeps the tag it always had.
                var attributes = entry.Attributes ?? ReadOnlyDictionary<string, string>.Empty;
                foreach (var (name, value) in attributes.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    builder.Append(attributeMarker).Append(name).Append(separator).Append(value).Append(separator);
                }
            }
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return $"\"{Convert.ToHexStringLower(hash)[..32]}\"";
    }
}
