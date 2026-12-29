using Microsoft.AspNetCore.Http;

namespace MasonLab.Lookups.AspNetCore;

/// <summary>How <c>MapLookups</c> and <c>MapScopedLookups</c> name, tag and answer their endpoints.</summary>
public sealed class LookupEndpointOptions
{
    /// <summary>
    /// Put in front of each endpoint name, such as <c>Admin</c> for <c>AdminGetLookups</c>, so the endpoints can be
    /// mapped twice without a name clash. Null or empty keeps the plain names.
    /// </summary>
    public string? NamePrefix { get; set; }

    /// <summary>
    /// The OpenAPI tags of the endpoints. Null keeps the default, <c>Lookups</c> or <c>ScopedLookups</c>; empty leaves
    /// them untagged.
    /// </summary>
    public IReadOnlyList<string>? Tags { get; set; }

    /// <summary>
    /// The response to a refused request: an unknown key, malformed keys, or no scope. Null keeps the default problem
    /// details (404, 400 or 403, with a <c>code</c> extension), which already go through <c>IProblemDetailsService</c>
    /// when the app registers one.
    /// </summary>
    public Func<HttpContext, LookupResult, IResult>? Refused { get; set; }
}
