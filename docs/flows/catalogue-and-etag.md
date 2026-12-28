# The catalogue and its ETag

_Step 2 of 11 in the [reading order](../README.md#reading-order)._

Every shared set your app serves is one **catalogue** with one **ETag**. A client that holds any part of it asks
"has anything changed since this ETag?" and gets either the new sets or a `304 Not Modified` with no body.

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
    L->>H: Each set of every provider
    H-->>L: Cached entries
    H->>P: Only on a miss: GetEntriesAsync(key)
    L->>L: Order the sets by key, compute the catalogue ETag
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

## Subsets share the catalogue's ETag

`GET /lookups/priority` and `GET /lookups/country` both answer with the **whole catalogue's** ETag, not one per
subset. A client that loaded two subsets on two screens holds one version, and revalidates both with one value. The
cost is that a change to any set makes every subset's `If-None-Match` miss once.

Scoped sets are the exception: they answer with an ETag over just the sets asked, because each tenant has its own
version (see [Scoped sets](scoped-sets.md)).

## Refused requests

| Request | Answer | `code` in the problem details |
| --- | --- | --- |
| `GET /lookups/` with only commas or spaces | 400 | `NoKeys` |
| More than 32 keys | 400 | `TooManyKeys` |
| A key that is not letters, digits, `.`, `_` or `-`, starts with a non-letter, or is over 64 characters | 400 | `MalformedKey` |
| A well-formed key no provider serves | 404 | `UnknownKey` |

Repeated keys are not an error: `priority,Priority` returns the set once.

## Previous and next

- Previous: [Getting started](../getting-started.md)
- Next: [Enum sets](enum-sets.md)
