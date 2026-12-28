# Caching and eviction

_Step 6 of 11 in the [reading order](../README.md#reading-order)._

Lookup sets are read far more often than they change, so each set is cached on its own. The package caches through
the `HybridCache` abstraction, so any implementation works: Microsoft's `Microsoft.Extensions.Caching.Hybrid`,
FusionCache through `.AsHybridCache()`, or your own.

## Turn it on

```csharp
builder.Services.AddHybridCache();                       // in-memory, plus a distributed cache if one is registered
builder.Services.AddLookups(options =>
{
    options.CacheDuration = TimeSpan.FromMinutes(30);   // default 1 hour
    options.CachePrefix = "lookups";                     // default; keeps keys apart from your own entries
});
```

With FusionCache instead:

```csharp
builder.Services.AddFusionCache().AsHybridCache();
```

Without any `HybridCache` registered, nothing is cached and every request reads the providers. That is fine for
enum-only catalogues, which are computed in memory.

## What is cached, under which key

| Set | Cache key | Tags |
| --- | --- | --- |
| Shared set `priority` | `lookups:set:priority` | `lookups:set:priority` |
| Scoped set `team` for `org-7` | `lookups:scope:org-7:team` | `lookups:scoped:team`, `lookups:scope:org-7` |

Set keys are lower-cased; the scope is used as given. Each set is cached as its entries, not as a whole catalogue,
so one changed set never throws away the others. The catalogue and its ETag are rebuilt from the cached sets on each
request, which costs a hash of a few kilobytes.

## Evict after a write

```mermaid
sequenceDiagram
    autonumber
    participant A as Admin screen
    participant W as Your write endpoint
    participant L as ILookups
    participant H as HybridCache
    participant C as Other clients

    A->>W: PUT /countries/PK (new label)
    W->>W: Save to the database
    W->>L: InvalidateAsync("country")
    L->>H: RemoveByTagAsync("lookups:set:country")
    C->>H: Next GET /lookups (If-None-Match: old ETag)
    H-->>C: Miss, provider read, new ETag, 200 with new sets
```

| Call | Removes |
| --- | --- |
| `InvalidateAsync("country")` | The shared set `country`. The catalogue ETag changes at the next read. |
| `InvalidateScopedAsync("team", "org-7")` | The `team` set of organization `org-7` only. |
| `InvalidateScopedAsync("team")` | The `team` set of every organization. |

Table sets registered with `AddTable` are evicted for you when a `SaveChanges` changes their rows (see
[Table sets](table-sets.md)).

Enum sets never need eviction: they change only with a deployment, and a new process starts with an empty cache.

## Several servers

With an L2 (distributed) cache behind `HybridCache`, a set read on one server is reused by the others. Eviction by
tag reaches the other servers only when your `HybridCache` implementation spreads it: FusionCache does with its
backplane. Without that, other servers serve the old set until `CacheDuration` passes, and clients holding the old
ETag get the new one after that.

## Previous and next

- Previous: [Scoped sets](scoped-sets.md)
- Next: [The Angular stores](angular.md)
