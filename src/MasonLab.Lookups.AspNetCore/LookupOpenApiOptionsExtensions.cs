using Microsoft.AspNetCore.OpenApi;

namespace MasonLab.Lookups.AspNetCore;

/// <summary>Registers <see cref="LookupKeySchemaTransformer"/> on an OpenAPI document.</summary>
public static class LookupOpenApiOptionsExtensions
{
    /// <summary>Lists every registered lookup set key in the document: <c>AddOpenApi(o => o.AddLookupKeys())</c>.</summary>
    public static OpenApiOptions AddLookupKeys(this OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.AddSchemaTransformer<LookupKeySchemaTransformer>();
    }
}
