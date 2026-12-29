using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace MasonLab.Lookups.AspNetCore;

/// <summary>Maps the lookup endpoints. Add authorization, tags or rate limits to the group each method returns.</summary>
public static class LookupEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps <c>GET {pattern}</c>, the whole shared catalogue, and <c>GET {pattern}/{keys}</c>, one or more sets by
    /// comma-separated key in the order asked. Both answer with a strong ETag and 304 when the client already holds
    /// that version. An unknown key is a 404 problem; a malformed request, 400.
    /// </summary>
    [SuppressMessage("ApiDesign", "RS0027", Justification = "Shipped in 0.1.0; the overload with options takes no optional parameter, so no call is ambiguous.")]
    public static RouteGroupBuilder MapLookups(this IEndpointRouteBuilder endpoints, string pattern = "lookups") =>
        endpoints.MapLookups(pattern, static _ => { });

    /// <summary>
    /// Maps the shared catalogue endpoints like <see cref="MapLookups(IEndpointRouteBuilder, string)"/>, with their
    /// names, tags and refusals set by <paramref name="configure"/>.
    /// </summary>
    public static RouteGroupBuilder MapLookups(
        this IEndpointRouteBuilder endpoints, string pattern, Action<LookupEndpointOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(configure);
        var options = new LookupEndpointOptions();
        configure(options);
        var group = endpoints.MapGroup(pattern);

        group.MapGet(string.Empty, async (HttpContext http, ILookups lookups, CancellationToken cancellationToken) =>
                LookupResponses.From(http, await lookups.GetCatalogueAsync(cancellationToken)))
            .WithName(options.NamePrefix + "GetLookups")
            .WithSummary("The whole lookup catalogue: every set, with values, stable names and labels.")
            .Produces<LookupCatalogue>()
            .Produces(StatusCodes.Status304NotModified);

        group.MapGet("{keys}", async (string keys, HttpContext http, ILookups lookups, CancellationToken cancellationToken) =>
                LookupResponses.From(http, await lookups.GetSetsAsync(LookupKeys.Split(keys), cancellationToken), options))
            .WithName(options.NamePrefix + "GetLookupSets")
            .WithSummary("One or more lookup sets by key, comma-separated, in the order requested.")
            .Produces<LookupCatalogue>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return Tagged(group, options, "Lookups");
    }

    /// <summary>
    /// Maps <c>GET {pattern}/{keys}</c>: the current scope's sets (see <c>IScopedLookupProvider</c>), with an ETag
    /// over the sets returned. Outside any scope it answers 403. Require the right policy on the returned group.
    /// </summary>
    [SuppressMessage("ApiDesign", "RS0027", Justification = "Shipped in 0.1.0; the overload with options takes no optional parameter, so no call is ambiguous.")]
    public static RouteGroupBuilder MapScopedLookups(this IEndpointRouteBuilder endpoints, string pattern = "scoped-lookups") =>
        endpoints.MapScopedLookups(pattern, static _ => { });

    /// <summary>
    /// Maps the scoped endpoint like <see cref="MapScopedLookups(IEndpointRouteBuilder, string)"/>, with its name, tags
    /// and refusals set by <paramref name="configure"/>.
    /// </summary>
    public static RouteGroupBuilder MapScopedLookups(
        this IEndpointRouteBuilder endpoints, string pattern, Action<LookupEndpointOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(configure);
        var options = new LookupEndpointOptions();
        configure(options);
        var group = endpoints.MapGroup(pattern);

        group.MapGet("{keys}", async (string keys, HttpContext http, ILookups lookups, CancellationToken cancellationToken) =>
                LookupResponses.From(http, await lookups.GetScopedSetsAsync(LookupKeys.Split(keys), cancellationToken), options))
            .WithName(options.NamePrefix + "GetScopedLookupSets")
            .WithSummary("One or more of the current scope's lookup sets by key, comma-separated, in the order requested.")
            .Produces<LookupCatalogue>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return Tagged(group, options, "ScopedLookups");
    }

    private static RouteGroupBuilder Tagged(RouteGroupBuilder group, LookupEndpointOptions options, string tag)
    {
        var tags = options.Tags ?? [tag];
        return tags.Count == 0 ? group : group.WithTags([.. tags]);
    }
}
