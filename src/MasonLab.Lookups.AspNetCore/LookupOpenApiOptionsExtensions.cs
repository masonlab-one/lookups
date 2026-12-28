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

    /// <summary>
    /// Lists every registered lookup set key on <paramref name="property"/> of <typeparamref name="T"/>, a type of
    /// your own that carries a set key: <c>AddOpenApi(o => o.AddLookupKeys&lt;SavedFilter&gt;("setKey"))</c>. Name the
    /// property as it appears in JSON. Call it once per type.
    /// </summary>
    public static OpenApiOptions AddLookupKeys<T>(this OpenApiOptions options, string property)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.AddSchemaTransformer(new LookupKeySchemaTransformer(typeof(T), property));
    }
}
