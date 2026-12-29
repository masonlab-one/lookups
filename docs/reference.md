# API reference

_Step 10 of 11 in the [reading order](README.md#reading-order)._

## MasonLab.Lookups

Namespace `MasonLab.Lookups`.

### LookupServiceCollectionExtensions

| Member | What it does |
| --- | --- |
| `AddLookups(this IServiceCollection services, Action<LookupOptions>? configure = null)` | Registers `ILookups` (scoped) and the options. Returns a `LookupsBuilder`. Safe to call more than once. |

### LookupsBuilder

| Member | What it does |
| --- | --- |
| `AddEnum<TEnum>(string key, IReadOnlyDictionary<string, string>? labels = null, Func<TEnum, bool>? isRetired = null, Func<TEnum, IReadOnlyDictionary<string, string>?>? attributes = null, bool? valuesByName = null, bool? keepRetired = null)` | Serves an enum as the set `key` (see [Enum sets](flows/enum-sets.md)). `valuesByName` values this set by name (`true`) or number (`false`) whatever `EnumValuesByName` says. `keepRetired` keeps or leaves out this set's retired members, whatever `KeepRetiredEnumMembers` says. |
| `AddProvider<TProvider>(ServiceLifetime lifetime = Singleton)` | Adds an `ILookupProvider`. Use `Scoped` for one that uses a scoped `DbContext`. |
| `AddScopedProvider<TProvider>(ServiceLifetime lifetime = Scoped)` | Adds an `IScopedLookupProvider`. |
| `AddScope<TScope>()` | Registers an `ILookupScope`. Replaces any scope registered before. |
| `AddScope(Func<IServiceProvider, string?> current)` | Names the scope with a function of the request's services, run again on every read, so one service scope can serve several tenants in turn. |
| `Services` | The service collection. |

### LookupOptions

| Property | Default | What it does |
| --- | --- | --- |
| `CacheDuration` | 1 hour | How long a set stays cached. Needs a `HybridCache`. |
| `CachePrefix` | `lookups` | The prefix of every cache key and tag. |
| `EnumValuesByName` | `false` | Values enum sets' entries by member name instead of number, except a set registered with its own `valuesByName`. Other sets are unchanged. |
| `KeepRetiredEnumMembers` | `false` | Keeps retired enum members (`[Obsolete]` or `isRetired`) with the attribute `"retired": "true"`, so old rows show their label and clients leave them out of options; except a set registered with its own `keepRetired`. |

### ILookups

| Member | What it does |
| --- | --- |
| `GetCatalogueAsync(ct)` | Every shared set, ordered by key, under one ETag. Throws `InvalidOperationException` when two providers serve the same key. |
| `GetSetsAsync(keys, ct)` | The shared sets named, in the order asked, under an ETag of those sets. Reads only those sets. A `LookupResult`. |
| `GetScopedSetsAsync(keys, ct)` | The current scope's sets named, under an ETag of those sets. A `LookupResult`. |
| `AllKeys()` | Every shared and scoped key, ordered, without duplicates. |
| `InvalidateAsync(key, ct)` | Evicts the set `key`: the shared set, and the scoped set of that key for every scope. |
| `InvalidateScopedAsync(key, scope = null, ct)` | Evicts a scoped set for one scope, or for every scope when `scope` is null. |
| `InvalidateScopeAsync(scope, ct)` | Evicts every scoped set of `scope`, whatever its key. Shared sets and other scopes keep theirs. |
| `InvalidateAllAsync(ct)` | Evicts every cached set, shared and scoped, of every scope. |

### Providers and scope

| Type | Members |
| --- | --- |
| `ILookupProvider` | `Keys`; `GetEntriesAsync(key, ct)`. |
| `IScopedLookupProvider` | `Keys`; `GetEntriesAsync(key, scope, ct)`. |
| `ILookupScope` | `Current`: the scope, or null outside any. |

### Records

| Type | Members |
| --- | --- |
| `LookupEntry(Value, Name, Label, Attributes = null)` | One entry. `Attributes` is left out of JSON when null. |
| `LookupSet(Key, Entries)` | One set. |
| `LookupCatalogue(ETag, Sets)` | Sets under a quoted strong ETag. `Create(sets)` computes the ETag; `Find(key)` ignores case; `ComputeETag(sets)` is public. |
| `LookupResult(Catalogue, Error, Keys)` | `IsSuccess`; `Success(catalogue)`; `Failure(error, keys)`; `Describe()` gives a sentence for problem details. |

### LookupError

| Value | Meaning | HTTP |
| --- | --- | --- |
| `None` | Success. | 200 |
| `NoKeys` | The request named no keys. | 400 |
| `TooManyKeys` | More than `LookupKeys.MaxKeys` (32). | 400 |
| `MalformedKey` | A key breaks the key rule (see `LookupKeys.IsWellFormed`). | 400 |
| `UnknownKey` | No provider serves the key. | 404 |
| `NoScope` | A scoped set was asked outside any scope. | 403 |

### LookupKeys and EnumLookups

| Member | What it does |
| --- | --- |
| `LookupKeys.MaxKeys`, `LookupKeys.MaxKeyLength` | 32 keys per request, 64 characters per key. |
| `LookupKeys.IsWellFormed(key)` | An ASCII letter, then letters, digits, `.`, `_` or `-`. |
| `LookupKeys.Split(keys)` | The keys of a comma-separated list, trimmed, empty items dropped. |
| `LookupKeys.Check(keys, out distinct)` | The keys without duplicates, or the refusal. |
| `EnumLookups.From<TEnum>(isRetired, attributes, keepRetired = false)` | An enum's entries; retired members left out, or kept with the attribute `retired` set to `true`. |
| `EnumLookups.RetiredAttribute`, `EnumLookups.IsRetired(entry)` | The `retired` attribute, and whether an entry has it set to `true`. |
| `EnumLookups.Relabel(entries, labels)` | The entries with labels replaced by name. |
| `EnumLookups.Humanize(name)` | `DateTime` to "Date Time", `URLPath` to "URL Path". |

## MasonLab.Lookups.EntityFrameworkCore

Namespace `MasonLab.Lookups.EntityFrameworkCore`. See [Table sets](flows/table-sets.md).

### TableLookupsBuilderExtensions

| Member | What it does |
| --- | --- |
| `AddTable<TContext, TEntity>(string key, Expression<Func<TEntity, object?>> value, Expression<Func<TEntity, string?>> name, Expression<Func<TEntity, string?>> label, Func<IQueryable<TEntity>, IQueryable<TEntity>>? query = null)` | Serves `TEntity` rows of `TContext` as the set `key`, one entry per row. Unordered queries are ordered by name, then value. Registers `ITableLookups` (scoped). Throws `ArgumentException` for a malformed key. |
| `AddTableEntries<TContext, TEntity>(string key, Expression<Func<TEntity, LookupEntry>> select, Func<IQueryable<TEntity>, IQueryable<TEntity>>? query = null)` | The same with a projection of your own, for entries with attributes. |
| `EvictTableOn<TEntity>(string key)` | Also evicts the table set `key` when `TEntity` rows change in its context, for a set whose query or projection reads another table. Once per further type. |

A key registered twice, ignoring case, or an `EvictTableOn` key no table set has, throws `InvalidOperationException`
at first use.

### LookupDbContextOptionsBuilderExtensions

| Member | What it does |
| --- | --- |
| `AddLookupInvalidation(this DbContextOptionsBuilder options, IServiceProvider services)` | Adds the interceptor that evicts table sets once a `SaveChanges` that added, changed or deleted their rows is committed: when the save returns, or at the commit of the transaction it ran in (`BeginTransaction`, `TransactionScope`). Throws `InvalidOperationException` when no table set is registered. |

### ITableLookups

| Member | What it does |
| --- | --- |
| `KeysFor<TEntity>()` | The keys of every table set over `TEntity` or one of its base types, or naming it with `EvictTableOn`, ordered. |
| `InvalidateAsync<TEntity>(ct)` | Evicts those sets. For `ExecuteUpdate`, `ExecuteDelete`, raw SQL and saves inside a transaction of a non-relational provider. |

## MasonLab.Lookups.AspNetCore

Namespace `MasonLab.Lookups.AspNetCore`.

| Member | What it does |
| --- | --- |
| `MapLookups(this IEndpointRouteBuilder endpoints, string pattern = "lookups")` | Maps `GET {pattern}` (operation `GetLookups`) and `GET {pattern}/{keys}` (`GetLookupSets`), tagged `Lookups`. Returns the group, for `RequireAuthorization()` and the like. |
| `MapScopedLookups(this IEndpointRouteBuilder endpoints, string pattern = "scoped-lookups")` | Maps `GET {pattern}/{keys}` (`GetScopedLookupSets`), tagged `ScopedLookups`. |
| `MapLookups(endpoints, pattern, Action<LookupEndpointOptions> configure)`, `MapScopedLookups(endpoints, pattern, configure)` | The same, with names, tags and refusals set by `configure`. |
| `LookupEndpointOptions` | `NamePrefix` (put in front of each operation name, to map the endpoints twice), `Tags` (null keeps the default, empty leaves them untagged), `Refused` (`Func<HttpContext, LookupResult, IResult>` answering an unknown key, malformed keys or no scope; null keeps the problem details). |
| `AddLookupKeys(this OpenApiOptions options)` | Lists every key as an enum on `LookupSet.key` in the OpenAPI document. |
| `AddLookupKeys<T>(this OpenApiOptions options, string property)` | Lists every key as an enum on `property` (its JSON name) of your own type `T`. Call once per type. |
| `LookupKeySchemaTransformer` | The transformer `AddLookupKeys` adds. |

Every answer carries `ETag` and `Cache-Control: private, max-age=0, must-revalidate`, so browsers and proxies keep a
copy but always ask before using it. `If-None-Match` is compared weakly, so `W/"..."` from a compressing proxy still
matches. Refusals are problem details with a `code` extension holding the `LookupError` name, written through
`IProblemDetailsService` when the app registers one, unless `Refused` answers them.

### Fit the endpoints into your app

The endpoints are minimal API endpoints in the group each `Map` method returns. Anything you add to that group
applies to every lookup endpoint in it:

```csharp
app.MapGroup("/api").MapLookups()
    .RequireAuthorization()                                  // then document the 401 too:
    .ProducesProblem(StatusCodes.Status401Unauthorized)
    .AddEndpointFilter<AuditFilter>()                        // your validation, logging or dispatcher hooks
    .WithMetadata(new SkipOrganizationCheckAttribute());    // markers your own middleware reads
```

- **The app's pipeline.** Middleware runs as for any endpoint. MVC filters, and handlers that only run through your
  own dispatcher, do not: add the same checks as endpoint filters on the group.
- **Authorization and 401.** The package adds no auth metadata, because only your app knows the policy. `403` is
  documented on the scoped route because the package itself answers it outside any scope.
- **Exempt from a scope requirement.** The scoped endpoint reads the scope through `ILookupScope` and answers `403`
  itself outside one. If your app also guards every route with its own scope check, exempt the group the way that
  check expects, such as with a marker attribute through `WithMetadata`.
- **Your own error codes.** Refusals go through `IProblemDetailsService` when one is registered, so
  `CustomizeProblemDetails` can rename the `code`:

```csharp
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    if (context.ProblemDetails.Extensions.TryGetValue("code", out var code) && code is "UnknownKey")
    {
        context.ProblemDetails.Extensions["code"] = "Lookups.NotFound";
    }
});
```

## @masonlab/lookups

| Export | What it does |
| --- | --- |
| `LookupClient<K>(url, transport = fetchTransport())` | `load()`, `entries`, `label`, `options`, `enumOptions`, `subscribe(listener)`; getters `loaded`, `error`, `eTag`, `keys`. |
| `ScopedLookupClient<K>(url, scope, transport = fetchTransport())` | `load(...keys)`, `entries`, `label`, `options`, `enumOptions`, `forget(...keys)`, `reset(scope)`, `subscribe(listener)`; getters `scope`, `error`. |
| `fetchTransport({ fetch?, init? })` | The default transport: sends `If-None-Match`, `null` on 304, rejects with `LookupRequestError` otherwise. |
| `LookupTransport` | `(request: LookupRequest) => Promise<LookupCatalogue \| null>`, for any other HTTP client. |
| `LookupRequest` | `url` and `eTag` (null when nothing is held). |
| `LookupRequestError` | `status` and `url` of a refused request. |
| `lookupLabel(entries, value, fallback?)` | A label by value or name. |
| `lookupOptions(entries, by = 'value')` | Select options valued by value or by name. Retired entries are left out. |
| `isRetiredLookup(entry)` | Whether the entry is a retired enum member kept only for its label. |
| `LookupEntry`, `LookupSet`, `LookupCatalogue`, `LookupOption` | The types. |

## @masonlab/ng-lookups

Re-exports the types and the three helpers above.

| Export | What it does |
| --- | --- |
| `provideLookups(options)` | Registers the config, both stores and the start-up load. Options: `url`, `scopedUrl`, `scope`, `loadWhen`, `loadOnStart`. In a lazy route's `providers`, the route gets its own stores from its own options. |
| `injectLookups<K>()` | The `LookupStore`. |
| `injectScopedLookups<K>()` | The `ScopedLookupStore`. Throws when `scopedUrl` or `scope` is missing. |
| `LookupStore` | `fromConfig()` builds one from the nearest options; `load()`, `entries`, `label`, `options`, `enumOptions`; signals `loaded`, `error`, `eTag`, `keys`. |
| `ScopedLookupStore` | `fromConfig()`; `load(...keys)`, `entries`, `label`, `options`, `enumOptions`, `forget(...keys)`, `reset(scope)`; signals `scope`, `error`. |
| `httpClientTransport(http)` | A `LookupTransport` over `HttpClient`; the stores use it. |
| `LOOKUPS_CONFIG` | The injection token holding the options. |
| `LookupsOptions` | The options type. |

## Dart packages

Library `masonlab_lookups`, exported again by `masonlab_lookups_http` and `masonlab_lookups_dio`. See
[Dart and Flutter](flows/dart.md).

| Member | What it does |
| --- | --- |
| `LookupClient(url, transport:)` | The shared catalogue: `load()`, `loaded`, `error`, `eTag`, `keys`, `entries`, `label`, `options`, `enumOptions`, `subscribe`, `changes`, `dispose`. |
| `ScopedLookupClient(url, scope:, transport:)` | A scope's own sets: `load(keys)`, `scope`, `error`, `entries`, `label`, `options`, `enumOptions`, `forget(keys)`, `reset(scope)`, `subscribe`, `changes`, `dispose`. |
| `LookupCatalogue`, `LookupSet`, `LookupEntry` | The JSON the server sends; `fromJson` throws `FormatException` on another shape. Entries compare by value, name, label and attributes. |
| `lookupLabel(entries, value, fallback:)` | The label for a value or name; an enum by its name. |
| `lookupOptions(entries, by:)`, `LookupOption`, `LookupOptionValue` | Entries as dropdown options, bound by value or by name. Retired entries are left out. |
| `isRetiredLookup(entry)` | Whether the entry is a retired enum member kept only for its label. |
| `LookupTransport`, `LookupRequest` | `Future<LookupCatalogue?> Function(LookupRequest)`: null on `304`. |
| `LookupRequestException` | A status other than 2xx or 304: `status`, `url`. |
| `httpLookupTransport({client, headers})` | In `masonlab_lookups_http`. |
| `dioLookupTransport(dio)` | In `masonlab_lookups_dio`. |

## Previous and next

- Previous: [Dart and Flutter](flows/dart.md)
- Next: [Troubleshooting and FAQ](troubleshooting.md)
