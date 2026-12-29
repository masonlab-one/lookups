using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace MasonLab.Lookups.AspNetCore;

/// <summary>Turns a catalogue or a refusal into an HTTP response, with ETag revalidation.</summary>
internal static class LookupResponses
{
    /// <summary>The cache header: the response is per user (authenticated), and is revalidated on every use.</summary>
    public const string CacheControl = "private, max-age=0, must-revalidate";

    public static IResult From(HttpContext http, LookupResult result, LookupEndpointOptions options) =>
        result.IsSuccess ? From(http, result.Catalogue!) : options.Refused?.Invoke(http, result) ?? Problem(result);

    /// <summary>
    /// 200 with the catalogue and its ETag, or 304 when <c>If-None-Match</c> already names it. The comparison is weak
    /// (RFC 9110), because a compressing proxy hands the browser <c>W/"..."</c>.
    /// </summary>
    public static IResult From(HttpContext http, LookupCatalogue catalogue)
    {
        http.Response.Headers[HeaderNames.ETag] = catalogue.ETag;
        http.Response.Headers[HeaderNames.CacheControl] = CacheControl;
        var current = EntityTagHeaderValue.Parse(catalogue.ETag);
        var notModified = http.Request.GetTypedHeaders().IfNoneMatch
            .Any(tag => tag.Equals(EntityTagHeaderValue.Any) || tag.Compare(current, useStrongComparison: false));
        return notModified
            ? Results.StatusCode(StatusCodes.Status304NotModified)
            : Results.Json(catalogue, LookupJsonContext.Default.LookupCatalogue);
    }

    /// <summary>400 for a malformed request, 404 for an unknown key, 403 outside any scope, as problem details.</summary>
    public static IResult Problem(LookupResult result)
    {
        var (status, title) = result.Error switch
        {
            LookupError.UnknownKey => (StatusCodes.Status404NotFound, "Lookup set not found"),
            LookupError.NoScope => (StatusCodes.Status403Forbidden, "No scope"),
            _ => (StatusCodes.Status400BadRequest, "Invalid lookup set keys"),
        };
        return Results.Problem(
            statusCode: status,
            title: title,
            detail: result.Describe(),
            extensions: new Dictionary<string, object?> { ["code"] = result.Error.ToString() });
    }
}
