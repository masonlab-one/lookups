# API reference

_Step 8 of 9 in the [reading order](README.md#reading-order)._

## MasonLab.Lookups

Namespace `MasonLab.Lookups`.

### LookupServiceCollectionExtensions

| Member | What it does |
| --- | --- |
| `AddLookups(this IServiceCollection services, Action<LookupOptions>? configure = null)` | Registers `ILookups` (scoped) and the options. Returns a `LookupsBuilder`. Safe to call more than once. |

### LookupsBuilder

| Member | What it does |
| --- | --- |
| `AddEnum<TEnum>(string key, IReadOnlyDictionary<string, string>? labels = null, Func<TEnum, bool>? isRetired = null, Func<TEnum, IReadOnlyDictionary<string, string>?>? attributes = null)` | Serves an enum as the set `key` (see [Enum sets](flows/enum-sets.md)). |
| `AddProvider<TProvider>(ServiceLifetime lifetime = Singleton)` | Adds an `ILookupProvider`. Use `Scoped` for one that uses a scoped `DbContext`. |
| `AddScopedProvider<TProvider>(ServiceLifetime lifetime = Scoped)` | Adds an `IScopedLookupProvider`. |
| `AddScope<TScope>()` | Registers an `ILookupScope`. Replaces any scope registered before. |
| `AddScope(Func<IServiceProvider, string?> current)` | Names the scope with a function of the request's services. |
| `Services` | The service collection. |

### LookupOptions

| Property | Default | What it does |
| --- | --- | --- |
| `CacheDuration` | 1 hour | How long a set stays cached. Needs a `HybridCache`. |
| `CachePrefix` | `lookups` | The prefix of every cache key and tag. |

### ILookups

| Member | What it does |
| --- | --- |
| `GetCatalogueAsync(ct)` | Every shared set, ordered by key, under one ETag. Throws `InvalidOperationException` when two providers serve the same key. |
| `GetSetsAsync(keys, ct)` | The shared sets named, in the order asked, under the whole catalogue's ETag. A `LookupResult`. |
| `GetScopedSetsAsync(keys, ct)` | The current scope's sets named, under an ETag of those sets. A `LookupResult`. |
| `AllKeys()` | Every shared and scoped key, ordered, without duplicates. |
| `InvalidateAsync(key, ct)` | Evicts a shared set. |
| `InvalidateScopedAsync(key, scope = null, ct)` | Evicts a scoped set for one scope, or for every scope when `scope` is null. |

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
| `EnumLookups.From<TEnum>(isRetired, attributes)` | An enum's entries. |
| `EnumLookups.Relabel(entries, labels)` | The entries with labels replaced by name. |
| `EnumLookups.Humanize(name)` | `DateTime` to "Date Time", `URLPath` to "URL Path". |

## MasonLab.Lookups.AspNetCore

Namespace `MasonLab.Lookups.AspNetCore`.

| Member | What it does |
| --- | --- |
| `MapLookups(this IEndpointRouteBuilder endpoints, string pattern = "lookups")` | Maps `GET {pattern}` (operation `GetLookups`) and `GET {pattern}/{keys}` (`GetLookupSets`), tagged `Lookups`. Returns the group, for `RequireAuthorization()` and the like. |
| `MapScopedLookups(this IEndpointRouteBuilder endpoints, string pattern = "scoped-lookups")` | Maps `GET {pattern}/{keys}` (`GetScopedLookupSets`). |
| `AddLookupKeys(this OpenApiOptions options)` | Lists every key as an enum on `LookupSet.key` in the OpenAPI document. |
| `LookupKeySchemaTransformer` | The transformer `AddLookupKeys` adds. |

Every answer carries `ETag` and `Cache-Control: private, max-age=0, must-revalidate`, so browsers and proxies keep a
copy but always ask before using it. `If-None-Match` is compared weakly, so `W/"..."` from a compressing proxy still
matches. Refusals are problem details with a `code` extension holding the `LookupError` name.

## @masonlab/lookups

| Export | What it does |
| --- | --- |
| `LookupClient<K>(url, transport = fetchTransport())` | `load()`, `entries`, `label`, `options`, `enumOptions`, `subscribe(listener)`; getters `loaded`, `error`, `eTag`, `keys`. |
| `ScopedLookupClient<K>(url, scope, transport = fetchTransport())` | `load(...keys)`, `entries`, `label`, `options`, `forget(...keys)`, `reset(scope)`, `subscribe(listener)`; getters `scope`, `error`. |
| `fetchTransport({ fetch?, init? })` | The default transport: sends `If-None-Match`, `null` on 304, rejects with `LookupRequestError` otherwise. |
| `LookupTransport` | `(request: LookupRequest) => Promise<LookupCatalogue \| null>`, for any other HTTP client. |
| `LookupRequest` | `url` and `eTag` (null when nothing is held). |
| `LookupRequestError` | `status` and `url` of a refused request. |
| `lookupLabel(entries, value, fallback?)` | A label by value or name. |
| `lookupOptions(entries, by = 'value')` | Select options valued by value or by name. |
| `LookupEntry`, `LookupSet`, `LookupCatalogue`, `LookupOption` | The types. |

## @masonlab/ng-lookups

Re-exports the types and the two helpers above.

| Export | What it does |
| --- | --- |
| `provideLookups(options)` | Registers the config and the start-up load. Options: `url`, `scopedUrl`, `scope`, `loadWhen`, `loadOnStart`. |
| `injectLookups<K>()` | The `LookupStore`. |
| `injectScopedLookups<K>()` | The `ScopedLookupStore`. Throws when `scopedUrl` or `scope` is missing. |
| `LookupStore` | `load()`, `entries`, `label`, `options`, `enumOptions`; signals `loaded`, `error`, `eTag`, `keys`. |
| `ScopedLookupStore` | `load(...keys)`, `entries`, `label`, `options`, `forget(...keys)`, `reset(scope)`; signals `scope`, `error`. |
| `httpClientTransport(http)` | A `LookupTransport` over `HttpClient`; the stores use it. |
| `LOOKUPS_CONFIG` | The injection token holding the options. |
| `LookupsOptions` | The options type. |

## Previous and next

- Previous: [Any JavaScript app](flows/javascript.md)
- Next: [Troubleshooting and FAQ](troubleshooting.md)
