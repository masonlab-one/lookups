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
| Shared set `priority` | `lookups:set:priority` | `lookups:set:priority`, `lookups:all` |
| Scoped set `team` for `org-7` | `lookups:scope:org-7:team` | `lookups:scope:org-7:team`, `lookups:scoped:team`, `lookups:scope:org-7`, `lookups:all` |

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
| `InvalidateAsync("country")` | The set `country`: the shared set, and a scoped set of that key for every organization. The catalogue ETag changes at the next read. |
| `InvalidateScopedAsync("team", "org-7")` | The `team` set of organization `org-7` only. |
| `InvalidateScopedAsync("team")` | The `team` set of every organization. |
| `InvalidateScopeAsync("org-7")` | Every scoped set of organization `org-7`, whatever its key, such as when the organization is deleted. Shared sets and other organizations keep theirs. |
| `InvalidateAllAsync()` | Every cached set, shared and scoped, of every organization, such as after a bulk import. |

Every call evicts by tag. From a message handler or a background job, take `ILookups` from the container like any
scoped service: as a handler parameter (Wolverine and MassTransit inject it), or from a scope you create in a hosted
service.

Table sets registered with `AddTable` are evicted for you when a `SaveChanges` changes their rows (see
[Table sets](table-sets.md)).

Enum sets never need eviction: they change only with a deployment, and a new process starts with an empty cache.

## When a provider fails

What a failing provider does to a read depends on the `HybridCache` behind it, and holds for every set: enum, table
or scoped.

- **While a set is cached**, the provider is not asked, so a database outage goes unnoticed until the entry expires.
- **Microsoft's `HybridCache`** has no fail-safe. Once the entry has expired, the next read asks the provider, and its
  exception fails the request (a `500` from the endpoint). No stale set is served.
- **FusionCache with fail-safe on** keeps the last good set past its expiry and serves it when the provider throws,
  so clients keep their dropdowns and their ETag through the outage:

```csharp
builder.Services.AddFusionCache()
    .WithDefaultEntryOptions(options =>
    {
        options.IsFailSafeEnabled = true;
        options.FailSafeMaxDuration = TimeSpan.FromHours(12);   // how long a stale set may stand in
    })
    .AsHybridCache();
```

`CacheDuration` still decides when the provider is asked again; fail-safe only decides what happens when that ask
fails.

## Several servers

With an L2 (distributed) cache behind `HybridCache`, a set read on one server is reused by the others. Eviction by
tag reaches the other servers only when your `HybridCache` implementation spreads it: FusionCache does with its
backplane. Without that, other servers serve the old set until `CacheDuration` passes, and clients holding the old
ETag get the new one after that.

Every eviction call has reached the distributed cache by the time it returns, also with FusionCache's
`AllowBackgroundDistributedCacheOperations` on, so a server that misses its memory cache right after reads the new
set. What can lag is another server's own memory copy: it drops the set only when the backplane message arrives, and
FusionCache sends that in the background by default. When a caller has to know every server sees the change, such as
a test or a write that is read back on another node at once, have FusionCache wait for the backplane too:

```csharp
builder.Services.AddFusionCache()
    .WithDefaultEntryOptions(options => options.AllowBackgroundBackplaneOperations = false)
    .AsHybridCache();
```

That makes every write and eviction wait for the network, so keep the default unless you need it. Even then, the
other servers drop their copy when the message reaches them, not when it is sent.

## Previous and next

- Previous: [Scoped sets](scoped-sets.md)
- Next: [The Angular stores](angular.md)
