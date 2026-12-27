using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace MasonLab.Lookups.AspNetCore;

/// <summary>
/// States the registered set keys as the <c>enum</c> of <see cref="LookupSet.Key"/>, so a generated client types keys
/// as a union and a mistyped key fails to compile instead of rendering an empty dropdown. Register it with
/// <see cref="LookupOpenApiOptionsExtensions.AddLookupKeys"/>.
/// </summary>
public sealed class LookupKeySchemaTransformer : IOpenApiSchemaTransformer
{
    private const string KeyProperty = "key";

    /// <inheritdoc />
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(context);
        if (context.JsonTypeInfo.Type != typeof(LookupSet)
            || schema.Properties?.TryGetValue(KeyProperty, out var property) is not true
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
