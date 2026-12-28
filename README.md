<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/lookups/main/assets/logo.png" alt="MasonLab" width="96"></p>

# MasonLab.Lookups

[![CI](https://github.com/masonlab-one/lookups/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/lookups/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/MasonLab.Lookups?label=NuGet)](https://www.nuget.org/packages/MasonLab.Lookups)
[![npm](https://img.shields.io/npm/v/@masonlab/lookups?label=npm)](https://www.npmjs.com/package/@masonlab/lookups)
[![npm Angular](https://img.shields.io/npm/v/@masonlab/ng-lookups?label=npm%20angular)](https://www.npmjs.com/package/@masonlab/ng-lookups)
[![pub](https://img.shields.io/pub/v/masonlab_lookups?label=pub)](https://pub.dev/packages/masonlab_lookups)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](https://dotnet.microsoft.com/)
[![Angular](https://img.shields.io/badge/Angular-20%20%7C%2021%20%7C%2022-DD0031)](https://angular.dev/)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/lookups#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/lookups/)

One endpoint for every dropdown, badge and filter list in your app: enums, reference tables and per-tenant lists,
served as one catalogue with an ETag, cached on the server, and held in Angular signals, any JavaScript app or a
Dart and Flutter app on the client.

Most apps grow a `GET /statuses`, a `GET /priorities` and a hard-coded copy of each enum in the front end. The copies
drift, every screen refetches the same lists, and a renamed label needs a front-end release. This repository replaces
that with:

| Package | What it gives you |
| --- | --- |
| [MasonLab.Lookups](https://www.nuget.org/packages/MasonLab.Lookups) | `AddLookups()`: enum sets in one line, providers for table-backed sets, per-scope (tenant) sets, one ETag for the whole catalogue, caching through `HybridCache` with tag eviction. |
| [MasonLab.Lookups.AspNetCore](https://www.nuget.org/packages/MasonLab.Lookups.AspNetCore) | `MapLookups()` and `MapScopedLookups()`: minimal API endpoints that answer `304 Not Modified` on a matching `If-None-Match`, problem details for bad keys, and an OpenAPI enum of every key. |
| [MasonLab.Lookups.EntityFrameworkCore](https://www.nuget.org/packages/MasonLab.Lookups.EntityFrameworkCore) | `AddTable<TContext, TEntity>()`: a set straight from a table your `DbContext` maps, evicted when a `SaveChanges` changes its rows, with any EF Core provider. |
| [@masonlab/lookups](https://www.npmjs.com/package/@masonlab/lookups) | `LookupClient` and `ScopedLookupClient` for any JavaScript app (fetch, React, Vue, Svelte, Node.js): the catalogue held in memory, revalidated by ETag, with labels, select options and change notifications. No dependencies. |
| [@masonlab/ng-lookups](https://www.npmjs.com/package/@masonlab/ng-lookups) | `provideLookups()` and `injectLookups()`: a signal store that loads the catalogue once, revalidates it by ETag, and gives labels and select options; a scoped store that resets when the tenant changes. |
| [masonlab_lookups](https://pub.dev/packages/masonlab_lookups) | The same client for Dart and Flutter, with [`masonlab_lookups_http`](https://pub.dev/packages/masonlab_lookups_http) and [`masonlab_lookups_dio`](https://pub.dev/packages/masonlab_lookups_dio) transports: one catalogue, revalidated by ETag, and per-tenant sets. |

## Quick start

```sh
dotnet add package MasonLab.Lookups.AspNetCore
```

`MasonLab.Lookups.AspNetCore` brings `Microsoft.AspNetCore.OpenApi` with all its assets, as if you had installed it
yourself. That includes its source generator, which runs in your app's build and adds your XML comments to the
OpenAPI document.

On .NET 11 the `MasonLab.Lookups` package lists no dependencies. It needs nothing beyond the shared framework:
`Microsoft.Extensions.Caching.Abstractions`, `Options` and `DependencyInjection.Abstractions` ship in .NET 11 itself, so
NuGet leaves them out. On .NET 10 they come as packages.

```csharp
builder.Services.AddHybridCache();                 // optional: sets are cached when a HybridCache is registered
builder.Services.AddLookups()
    .AddEnum<Priority>("priority")
    .AddEnum<FileKind>("file-kind", labels: new Dictionary<string, string> { ["Csv"] = "CSV" })
    .AddProvider<CountryLookups>(ServiceLifetime.Scoped);

var app = builder.Build();
app.MapGroup("/api").MapLookups();                 // GET /api/lookups and GET /api/lookups/priority,file-kind
```

```json
{
  "eTag": "\"6f1c0e5b2a9d4c7e8f01a2b3c4d5e6f7\"",
  "sets": [
    {
      "key": "priority",
      "entries": [
        { "value": "0", "name": "Low", "label": "Low" },
        { "value": "5", "name": "Normal", "label": "Normal" }
      ]
    }
  ]
}
```

In any JavaScript app:

```ts
const lookups = new LookupClient<'priority' | 'file-kind'>('/api/lookups');
await lookups.load();
lookups.label('priority', 5); // "Normal"
```

Or in Angular:

```sh
npm install @masonlab/ng-lookups
```

```ts
providers: [provideHttpClient(), provideRouter(routes), provideLookups({ url: '/api/lookups' })];

readonly lookups = injectLookups<'priority' | 'file-kind'>();
readonly priorities = computed(() => this.lookups.options('priority'));
```

Or in Dart and Flutter:

```dart
final lookups = LookupClient('https://api.example.com/api/lookups', transport: httpLookupTransport());
await lookups.load();
lookups.label('priority', 5); // "Normal"
```

The [getting started guide](https://docs.masonlab.one/packages/lookups/getting-started/) walks through both sides.

## Using controllers

The endpoints work beside MVC controllers and need no controller of their own. Protect them where you map them:
an MVC filter such as `AuthorizeFilter`, or `app.MapControllers().RequireAuthorization()`, covers controllers only.

```csharp
app.MapControllers();
app.MapGroup("/api").MapLookups().RequireAuthorization();
```

See [Apps with controllers](https://docs.masonlab.one/packages/lookups/getting-started/#apps-with-controllers).

## What it does not do

- It does not translate labels. Serve a set per language from your own provider if you need that.
- It does not store anything. Your providers read enums, tables or files; the package merges, versions and caches.
- It is not for large or searchable lists (customers, products). Those belong in a paged search endpoint.

## Documentation

Everything else is on [docs.masonlab.one](https://docs.masonlab.one/packages/lookups/): the catalogue and its ETag,
enum sets, table sets, scoped sets, caching and eviction, the Angular stores, Dart and Flutter, the API reference and troubleshooting.

## Licence

Licensed under either of [MIT](https://github.com/masonlab-one/lookups/blob/main/LICENSE-MIT) or
[Apache-2.0](https://github.com/masonlab-one/lookups/blob/main/LICENSE-APACHE), at your option.
