# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0.0 on, a breaking change to the public API (tracked
in `PublicAPI.*.txt`) needs a new major version.

## [Unreleased]

## [0.4.0] - 2026-12-30

### Added

- `LookupOptions.KeepRetiredEnumMembers` and `AddEnum(..., keepRetired: true | false)`: retired enum members
  (`[Obsolete]` or `isRetired`) can stay in their set with the attribute `"retired": "true"`, so rows that still hold a
  retired value show its label while the client packages leave it out of their options. Off by default. An
  `[Obsolete]` alias of a current member is always left out. `EnumLookups.From` takes `keepRetired`, and
  `EnumLookups.RetiredAttribute` and `EnumLookups.IsRetired(entry)` read the mark. Recompile after the upgrade:
  `AddEnum` and `EnumLookups.From` have a new optional parameter.
- `ILookups.InvalidateScopeAsync(scope)` evicts every scoped set of one scope, whatever its key, such as when the
  scope's owner is deleted.
- `MapLookups` and `MapScopedLookups` take `LookupEndpointOptions`: a `NamePrefix` for the operation names, `Tags`,
  and a `Refused` hook that answers an unknown key, malformed keys or no scope in your own shape.
- `EvictTableOn<TEntity>(key)` (EntityFrameworkCore): a table set whose query or projection reads another table is
  also evicted when rows of that table change.

### Changed

- `AddScope(Func<IServiceProvider, string?>)` runs the function on every read instead of once per service scope, so a
  job that works through several tenants in one service scope reads each tenant's sets.

### Fixed

- `InvalidateScopedAsync(key, scope)` removed the set by key, so when another server had just read the set and was
  still writing it to the distributed cache, that late write brought the old set back until it expired (one hour by
  default). Each scoped set now carries a tag of its own and is evicted by tag, like every other eviction, which also
  rejects such a late write; sets cached before the upgrade are removed by key as well.

### Documentation

- The caching guide says when an eviction has reached the distributed cache and when other servers' memory copies
  follow, and how to make FusionCache wait for its backplane when a caller needs to. It also covers evicting from a
  message handler.
- Table sets: a set that reads another table. Catalogue: endpoint names, tags and refusals of your own.

## [0.3.0] - 2026-12-28

### Added

- `AddEnum(..., valuesByName: true | false)`: one enum set chooses values by name or by number, whatever
  `EnumValuesByName` says, so a consumer can move one set without changing the values and ETag of the others.
  Recompile after the upgrade: `AddEnum` has a new optional parameter.

### Changed

- `InvalidateAsync(key)` also evicts the scoped set of that key for every scope, so one call clears a key everywhere.

### Fixed

- `MasonLab.Lookups.EntityFrameworkCore`: a save inside a transaction opened with `BeginTransaction` is now evicted
  when the transaction commits, not when `SaveChanges` returns, so a read between the save and the commit can no
  longer cache the old rows again. A rollback evicts nothing. A save inside a `TransactionScope` is evicted when the
  scope completes. A transaction passed in with `UseTransaction` is evicted at the save and again at a commit made
  through EF Core. The package now depends on `Microsoft.EntityFrameworkCore.Relational`; non-relational providers
  still evict when `SaveChanges` returns.
- A synchronous `SaveChanges` or commit evicts with no synchronization context, so a cache that completes
  asynchronously cannot deadlock the calling thread.

### Documentation

- The README says why `MasonLab.Lookups` lists no dependencies on .NET 11.

## [0.2.0] - 2026-12-28

### Changed

- **Breaking:** `GET /lookups/{keys}` and `ILookups.GetSetsAsync` answer with an ETag of the sets returned, not the
  whole catalogue's. An ETag held for one subset (or the whole catalogue) no longer earns a `304` for another, and
  only the sets asked are read. A client that caches subsets by ETag gets a `200` for each subset once after the
  upgrade, then `304`s again; a client that reused one ETag across subsets must now keep one per URL. Clients that
  load the whole catalogue (`GET /lookups`, the npm and Dart packages) see no change.
- The `MasonLab.Lookups.AspNetCore` DLL no longer carries the unused XML-comment code that the OpenAPI source
  generator wrote into it.

### Added

- `LookupOptions.EnumValuesByName` (default `false`): values every enum set's entries by member name, for APIs that
  read enums by name, and `EnumLookups.ValuedByName(entries)` for building such entries yourself.
- `ILookups.InvalidateAllAsync()`: evicts every cached set, shared and scoped, of every scope. Every cache entry now
  also carries the tag `{CachePrefix}:all`.
- `AddLookupKeys<T>(property)`: lists the registered keys on a property of your own type in the OpenAPI document.
- `MasonLab.Lookups.EntityFrameworkCore`, targeting .NET 10 and 11 with any EF Core provider: `AddTable<TContext,
  TEntity>()` serves a set from a mapped table with value, name and label selectors (`AddTableEntries` takes a whole
  projection, for attributes), reading through `IDbContextFactory` when one is registered.
  `AddLookupInvalidation(services)` adds a `SaveChanges` interceptor that evicts the sets whose rows a successful save
  added, changed or deleted, including sets over a base type, so the catalogue ETag moves. `ITableLookups` evicts by
  entity type after `ExecuteUpdate`, `ExecuteDelete`, raw SQL or a commit.
- The Dart packages `masonlab_lookups`, `masonlab_lookups_http` and `masonlab_lookups_dio` (0.1.0) have their own
  changelogs in `dart/`. `LookupClient` and `ScopedLookupClient` have `enumOptions`.

### Documentation

- How to use the endpoints in an app with controllers: which authorization settings cover them, and the extra call
  Swashbuckle needs.
- Fitting the endpoints into an app: endpoint filters, 401 metadata, markers for your own scope checks, and renaming
  the `code` of refusals through `CustomizeProblemDetails`.
- What a failing provider does with Microsoft's `HybridCache` and with FusionCache's fail-safe.
- Values by name: `EnumValuesByName` on the server, or `enumOptions` in the JavaScript and Dart clients.

## [0.1.0] - 2026-12-27

### Added

- First release of `MasonLab.Lookups` and `MasonLab.Lookups.AspNetCore`, targeting .NET 10 and 11: `AddLookups()`
  with enum sets (`AddEnum`), table-backed providers (`ILookupProvider`), per-scope sets (`IScopedLookupProvider`,
  `ILookupScope`), one strong ETag over the whole catalogue, per-set caching through `HybridCache` with tag eviction,
  and the `MapLookups()` and `MapScopedLookups()` endpoints with `304 Not Modified` revalidation, problem details and
  an OpenAPI enum of every key (`AddLookupKeys()`).
- The npm packages have their own changelogs: `@masonlab/lookups` in `npm/core/CHANGELOG.md`, `@masonlab/ng-lookups`
  in `npm/CHANGELOG.md`.
