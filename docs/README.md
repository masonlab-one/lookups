# MasonLab.Lookups documentation

How the lookup catalogue is built, versioned, cached and served, and how the JavaScript, Angular, Dart and Flutter
clients hold it. The project [README](https://github.com/masonlab-one/lookups#readme) has the short pitch.

## Reading order

New to the packages? Read [Getting started](getting-started.md) first. Every page ends with links to the previous and
next page in this order.

| Step | Page | What it covers |
| --- | --- | --- |
| 1 | [Getting started](getting-started.md) | Install, register sets, map the endpoints, and read them in Angular. |
| 2 | [The catalogue and its ETag](flows/catalogue-and-etag.md) | How sets merge, how the ETag is computed, and the 304 round trip. |
| 3 | [Enum sets](flows/enum-sets.md) | Values, names, labels, retired members and attributes from a C# enum. |
| 4 | [Table sets](flows/table-sets.md) | Sets read from Entity Framework Core tables, evicted when a save changes their rows. |
| 5 | [Scoped sets](flows/scoped-sets.md) | Sets that differ per tenant or organization, and how the scope is found. |
| 6 | [Caching and eviction](flows/caching.md) | `HybridCache`, cache keys and tags, and evicting after a write. |
| 7 | [The Angular stores](flows/angular.md) | `provideLookups`, labels, select options, and the scoped store. |
| 8 | [Any JavaScript app](flows/javascript.md) | `@masonlab/lookups` with fetch, React, Vue or your own HTTP client. |
| 9 | [Dart and Flutter](flows/dart.md) | `masonlab_lookups` with `package:http`, Dio or a transport of your own. |
| 10 | [API reference](reference.md) | Every public type, endpoint and option. |
| 11 | [Troubleshooting and FAQ](troubleshooting.md) | Duplicate keys, empty selects, stale labels, and common questions. |

## Terms

- **Set:** one named list of entries, such as `priority` or `country`. Its name is its **key**.
- **Entry:** one item of a set: a `value` the API stores, a stable `name` code branches on, a `label` people read, and
  optional `attributes` (facets such as a colour or a group).
- **Catalogue:** every shared set together, under one ETag.
- **Provider:** a class you write that returns the entries of the keys it serves, from a table, a file or a service.
- **Scope:** the tenant (organization, workspace) a scoped set belongs to. Shared sets are the same for everyone.
