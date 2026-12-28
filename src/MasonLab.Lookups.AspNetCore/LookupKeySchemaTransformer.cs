using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace MasonLab.Lookups.AspNetCore;

/// <summary>
/// States the registered set keys as the <c>enum</c> of <see cref="LookupSet.Key"/>, so a generated client types keys
/// as a union and a mistyped key fails to compile instead of rendering an empty dropdown. It can state them on a
/// property of your own type too, such as a DTO that carries a set key. Register it with
/// <see cref="LookupOpenApiOptionsExtensions.AddLookupKeys(OpenApiOptions)"/>.
/// </summary>
public sealed class LookupKeySchemaTransformer : IOpenApiSchemaTransformer
{
    private readonly Type _type;
    private readonly string _property;

    /// <summary>States the keys on <see cref="LookupSet.Key"/>.</summary>
    public LookupKeySchemaTransformer()
        : this(typeof(LookupSet), "key")
    {
    }

    /// <summary>
    /// States the keys on <paramref name="property"/> of <paramref name="type"/>'s schema. Name the property as it
    /// appears in JSON, such as <c>setKey</c>.
    /// </summary>
    internal LookupKeySchemaTransformer(Type type, string property)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        _type = type;
        _property = property;
    }

    /// <inheritdoc />
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(context);
        if (context.JsonTypeInfo.Type != _type
            || schema.Properties?.TryGetValue(_property, out var property) is not true
            || property is not OpenApiSchema key)
        {
            return Task.CompletedTask;
        }

        // Providers may be scoped (a set read from a database), so resolve them in a scope of their own.
        using var scope = context.ApplicationServices.CreateScope();
        var lookups = scope.ServiceProvider.GetService<ILookups>();
        if (lookups is null)
        {
            return Task.CompletedTask;
        }

        key.Type = JsonSchemaType.String;
        key.Enum = [.. lookups.AllKeys().Select(name => (JsonNode)JsonValue.Create(name))];
        return Task.CompletedTask;
    }
}
