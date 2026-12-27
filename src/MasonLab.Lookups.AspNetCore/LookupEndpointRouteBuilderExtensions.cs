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
    public static RouteGroupBuilder MapLookups(this IEndpointRouteBuilder endpoints, string pattern = "lookups")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var group = endpoints.MapGroup(pattern);

        group.MapGet(string.Empty, async (HttpContext http, ILookups lookups, CancellationToken cancellationToken) =>
                LookupResponses.From(http, await lookups.GetCatalogueAsync(cancellationToken)))
            .WithName("GetLookups")
            .WithSummary("The whole lookup catalogue: every set, with values, stable names and labels.")
            .Produces<LookupCatalogue>()
            .Produces(StatusCodes.Status304NotModified);

        group.MapGet("{keys}", async (string keys, HttpContext http, ILookups lookups, CancellationToken cancellationToken) =>
                LookupResponses.From(http, await lookups.GetSetsAsync(LookupKeys.Split(keys), cancellationToken)))
            .WithName("GetLookupSets")
            .WithSummary("One or more lookup sets by key, comma-separated, in the order requested.")
            .Produces<LookupCatalogue>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group.WithTags("Lookups");
    }

    /// <summary>
    /// Maps <c>GET {pattern}/{keys}</c>: the current scope's sets (see <c>IScopedLookupProvider</c>), with an ETag
    /// over the sets returned. Outside any scope it answers 403. Require the right policy on the returned group.
    /// </summary>
    public static RouteGroupBuilder MapScopedLookups(this IEndpointRouteBuilder endpoints, string pattern = "scoped-lookups")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var group = endpoints.MapGroup(pattern);

        group.MapGet("{keys}", async (string keys, HttpContext http, ILookups lookups, CancellationToken cancellationToken) =>
                LookupResponses.From(http, await lookups.GetScopedSetsAsync(LookupKeys.Split(keys), cancellationToken)))
            .WithName("GetScopedLookupSets")
            .WithSummary("One or more of the current scope's lookup sets by key, comma-separated, in the order requested.")
            .Produces<LookupCatalogue>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group.WithTags("ScopedLookups");
    }
}
