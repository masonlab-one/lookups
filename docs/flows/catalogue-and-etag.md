# The catalogue and its ETag

_Step 2 of 11 in the [reading order](../README.md#reading-order)._

Every shared set your app serves is one **catalogue** with one **ETag**. A request for some of the sets gets an ETag
of just those sets. A client asks "has anything changed since this ETag?" and gets either the new sets or a
`304 Not Modified` with no body.

## How a request is answered

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant E as MapLookups endpoint
    participant L as ILookups
    participant H as HybridCache
    participant P as Providers

    C->>E: GET /lookups/priority,country (If-None-Match: "ab12...")
    E->>E: Split and check the keys
    L->>H: Each set asked
    H-->>L: Cached entries
    H->>P: Only on a miss: GetEntriesAsync(key)
    L->>L: Keep the order asked, compute the ETag of these sets
    alt If-None-Match names the ETag
        E-->>C: 304 Not Modified
    else
        E-->>C: 200 with the asked sets and ETag header
    end
```

## How sets merge

1. Every `ILookupProvider` registered (enum sets are providers too) lists the keys it serves in `Keys`.
2. `GetCatalogueAsync` reads each key's entries and orders the sets by key, so the order providers were registered in
   never changes the ETag.
3. Two providers serving the same key, ignoring case, is a setup mistake: the read throws
   `InvalidOperationException` naming the key, rather than letting one set silently win.

## How the ETag is computed

`LookupCatalogue.ComputeETag` hashes every key, value, name, label and attribute with SHA-256 and keeps the first
128 bits as quoted hex, such as `"9f86d081884c7d659a2feaa0c55ad015"`. So:

- A reworded label, a new entry or a changed attribute changes the ETag. Clients pick the change up at their next load.
- Fields are separated by control characters, so `("ab", "c")` and `("a", "bc")` never hash the same.
- Attributes are hashed in name order, so building the dictionary in another order changes nothing.

## Each subset has its own ETag

`GET /lookups/priority` and `GET /lookups/country` each answer with an ETag of the sets they return, computed the same
way as the whole catalogue's. So an ETag only ever confirms the response it came with: a client that reuses one ETag
across URLs gets `200` with the sets, never a `304` for sets it does not hold. A change to `country` leaves the
`priority` ETag as it was, and only the sets asked are read.

Scoped sets work the same way, per scope (see [Scoped sets](scoped-sets.md)).

## Refused requests

| Request | Answer | `code` in the problem details |
| --- | --- | --- |
| `GET /lookups/` with only commas or spaces | 400 | `NoKeys` |
| More than 32 keys | 400 | `TooManyKeys` |
| A key that is not letters, digits, `.`, `_` or `-`, starts with a non-letter, or is over 64 characters | 400 | `MalformedKey` |
| A well-formed key no provider serves | 404 | `UnknownKey` |

Repeated keys are not an error: `priority,Priority` returns the set once.

## Names, tags and refusals of your own

The endpoints are named `GetLookups`, `GetLookupSets` and `GetScopedLookupSets`, and tagged `Lookups` and
`ScopedLookups`. Pass options to change that, such as to map the catalogue twice, or to answer a refusal in your API's
own error shape:

```csharp
app.MapLookups("api/lookups");
app.MapLookups("api/admin/lookups", options =>
{
    options.NamePrefix = "Admin";                 // AdminGetLookups, AdminGetLookupSets
    options.Tags = ["Admin"];                     // [] leaves the endpoints untagged
    options.Refused = (http, result) => Results.Json(
        new ApiError(result.Error.ToString(), result.Describe()),
        statusCode: result.Error == LookupError.UnknownKey ? 404 : 400);
});
```

Without `Refused`, the problem details above are written through `IProblemDetailsService` when the app registers one
(`AddProblemDetails()`), so its `CustomizeProblemDetails` already applies to them.

## Previous and next

- Previous: [Getting started](../getting-started.md)
- Next: [Enum sets](enum-sets.md)
