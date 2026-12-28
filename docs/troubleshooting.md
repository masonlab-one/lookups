# Troubleshooting and FAQ

_Step 11 of 11 in the [reading order](README.md#reading-order)._

## "The lookup set key 'x' is served by more than one provider"

Two providers (or an enum and a provider) list the same key, ignoring case. Rename one. The package refuses rather
than picking one, because which one won would depend on registration order.

## A select is empty

- Check `loaded()` and `error()` on the store. A failed load keeps the error and is tried again at the next
  navigation.
- `loadWhen` may still be false (signed out). The store loads after the first navigation where it is true.
- The key is misspelled. Type the store (`injectLookups<'priority'>()`) so a typo fails to compile.
- For scoped sets, call `load('key')`; scoped sets are fetched on first use, not at start-up.

## A label changed in the database but the app shows the old one

The set is cached. Call `InvalidateAsync(key)` (or `InvalidateScopedAsync`) after the write. For a set registered with
`AddTable`, check that the context has `AddLookupInvalidation(services)`, and that the write went through `SaveChanges`:
`ExecuteUpdate`, `ExecuteDelete`, raw SQL and saves inside a transaction of a non-relational provider need
`ITableLookups.InvalidateAsync<TEntity>()` (see [Table sets](flows/table-sets.md)). A save inside a transaction you
opened is evicted only when it commits: until then the old set is served, as it should be. With several servers and
no backplane, others keep the old set until `CacheDuration` passes (see [Caching and eviction](flows/caching.md)).

## Every request returns 200, never 304

- The client must send the ETag back exactly, quotes included, in `If-None-Match`.
- A set whose provider returns entries in a different order each time changes the ETag each time. Order the query.
- A provider that puts a time or a counter in a label or attribute does the same.

## The lookups answer without signing in

An MVC `AuthorizeFilter`, `[Authorize]` on controllers and `MapControllers().RequireAuthorization()` do not cover
minimal API endpoints. Call `RequireAuthorization()` on the group `MapLookups()` returns, or set a fallback policy. See
[Apps with controllers](getting-started.md#apps-with-controllers).

## Scoped requests return 403 with code NoScope

`ILookupScope.Current` returned null or empty. Check the claim or service your `AddScope` reads, and that the
endpoint group requires an authenticated user.

## Why one ETag for all shared sets, not one per set?

So a client never shows sets from two versions side by side, and revalidates everything it holds with one value. The
catalogue is small; a 200 after any change costs a few kilobytes.

## Can I serve labels in several languages?

Not built in. Serve one key per language from your provider (`priority.ur`), or translate on the client from the
stable `name`.

## Do I need the Angular package?

No. `@masonlab/lookups` works in any JavaScript app, and the endpoints return plain JSON with standard ETag headers,
so any client can use them directly. The Angular package adds signals, start-up loading and the scope reset.

## "AddLookupInvalidation needs at least one table set"

`AddLookupInvalidation(services)` ran in a context's options, but no `AddTable` or `AddTableEntries` was registered.
Register the table sets with `AddLookups()` before the context is first created, or remove the call.

## "The table lookup set 'x' is registered twice"

Two `AddTable` calls use the same key, ignoring case. With `AddLookupInvalidation`, the first context the app creates
throws it; without, the first catalogue read.

## Previous and next

- Previous: [API reference](reference.md)
