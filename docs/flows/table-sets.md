# Table sets

_Step 4 of 11 in the [reading order](../README.md#reading-order)._

`MasonLab.Lookups.EntityFrameworkCore` serves a set from a table your `DbContext` already maps, with no provider class
to write. A save that adds, changes or deletes rows of that table evicts the set, so the catalogue ETag moves and every
client refetches at its next revalidation. It works with any EF Core provider: SQL Server, PostgreSQL, SQLite, MySQL,
Cosmos DB or MongoDB.

## Install

```sh
dotnet add package MasonLab.Lookups.EntityFrameworkCore
```

## Register a set

```csharp
builder.Services.AddHybridCache();
builder.Services.AddLookups()
    .AddEnum<Priority>("priority")
    .AddTable<AppDbContext, Country>(
        "country",
        value: country => country.Id,
        name: country => country.Code,
        label: country => country.Name,
        query: rows => rows.Where(country => country.IsActive).OrderBy(country => country.Name));

builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .UseNpgsql(builder.Configuration.GetConnectionString("app"))
    .AddLookupInvalidation(services));
```

| Argument | What it does |
| --- | --- |
| `value` | The value the API stores or sends, usually the key column. Written as text with the invariant culture, so `42`, a `Guid` or a date reads the same on every server. |
| `name` | A stable name for code to branch on, such as a code column. |
| `label` | The text to show. |
| `query` | Optional. Filters and orders the rows. Without an `OrderBy`, entries are ordered by name, then value, so the ETag only moves when the rows do. |

Rows are read without tracking. `AddLookupInvalidation(services)` works the same in `AddDbContextPool` and
`AddDbContextFactory`.

### Entries with attributes

For entries that carry attributes, give the whole projection with `AddTableEntries`. Expression trees accept no
optional arguments and no indexer initializers, so pass `Attributes` explicitly and use the `{ key, value }` form:

```csharp
lookups.AddTableEntries<AppDbContext, Currency>(
    "currency",
    currency => new LookupEntry(
        currency.Code,
        currency.Code,
        currency.Name,
        new Dictionary<string, string> { { "symbol", currency.Symbol }, { "digits", currency.Digits.ToString() } }));
```

## Which context reads the set

When an `IDbContextFactory<AppDbContext>` is registered, each read gets a context of its own from the factory and
disposes it, so the read never shares the request's context. Otherwise the request's own scoped context reads. A context
is only used when a set is read from the database, not on a cache hit.

## How a save evicts the set

```mermaid
sequenceDiagram
    autonumber
    participant W as Your write endpoint
    participant D as DbContext
    participant I as Lookup interceptor
    participant H as HybridCache
    participant C as Clients

    W->>D: Add, change or delete a Country, SaveChangesAsync
    D->>I: SavingChanges: which tracked rows changed?
    I->>I: Country changed, so set "country"
    D->>D: Write to the database
    D->>I: SavedChanges
    I->>H: Evict "country"
    C->>H: Next GET /lookups (If-None-Match: old ETag)
    H-->>C: Miss, table read, new ETag, 200 with new sets
```

- Only sets over the changed entity type are evicted. Saving an order leaves `country` cached.
- A change to a derived type evicts the sets over its base types too: saving a `TimeUnit` evicts a set over `Unit`.
- A failed or cancelled save evicts nothing.
- Sync `SaveChanges` evicts too.

## Changes the interceptor cannot see

The interceptor sees only rows that pass through `SaveChanges`. For anything else, evict by entity type with
`ITableLookups`, which `AddTable` registers as a scoped service:

```csharp
await db.Countries.Where(country => country.Region == "EU")
    .ExecuteUpdateAsync(set => set.SetProperty(country => country.IsActive, false), cancellationToken);
await tables.InvalidateAsync<Country>(cancellationToken);
```

| Change | What to do |
| --- | --- |
| `ExecuteUpdate`, `ExecuteDelete`, raw SQL | Call `InvalidateAsync<TEntity>()` after it. |
| A save inside a transaction you opened | The set is evicted when `SaveChanges` returns, before the commit; a read in between caches the old rows. Call `InvalidateAsync<TEntity>()` after `CommitAsync()`. |
| Another app or a migration writes the table | Call `InvalidateAsync<TEntity>()` from wherever you learn of it, or let `CacheDuration` expire the set. |

`KeysFor<TEntity>()` lists the keys that `InvalidateAsync<TEntity>()` would evict.

## Several servers

Eviction goes through `ILookups.InvalidateAsync`, so it reaches other servers exactly as described in
[Caching and eviction](caching.md#several-servers).

## Previous and next

- Previous: [Enum sets](enum-sets.md)
- Next: [Scoped sets](scoped-sets.md)
