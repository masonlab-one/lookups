using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasonLab.Lookups.AspNetCore;

/// <summary>
/// The JSON shape the endpoints write: camelCase, as every client of the catalogue reads it, whatever the app's own
/// options. Source-generated, so the endpoints stay trim- and AOT-safe.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(LookupCatalogue))]
internal sealed partial class LookupJsonContext : JsonSerializerContext;
