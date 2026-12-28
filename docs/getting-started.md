# Getting started

_Step 1 of 11 in the [reading order](README.md#reading-order)._

This page serves two sets from an ASP.NET Core app and shows them in an Angular select.

## 1. Install

```sh
dotnet add package MasonLab.Lookups.AspNetCore
```

`MasonLab.Lookups.AspNetCore` brings `MasonLab.Lookups` with it. A class library that only declares providers needs
just `MasonLab.Lookups`. Both target .NET 10 and .NET 11.

## 2. Register sets

```csharp
public enum Priority
{
    Low = 0,
    Normal = 5,
    High = 10,
}

builder.Services.AddHybridCache();
builder.Services.AddLookups()
    .AddEnum<Priority>("priority")
    .AddProvider<CountryLookups>(ServiceLifetime.Scoped);
```

`AddEnum` serves an enum as a set. `AddProvider` adds a class that reads sets from anywhere, here a database table
through a scoped `DbContext`:

```csharp
public sealed class CountryLookups(AppDbContext db) : ILookupProvider
{
    public IReadOnlyCollection<string> Keys => ["country"];

    public async Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(string key, CancellationToken cancellationToken = default) =>
        await db.Countries
            .OrderBy(country => country.Name)
            .Select(country => new LookupEntry(country.Code, country.Code, country.Name, null))
            .ToListAsync(cancellationToken);
}
```

For a set that is a plain table, `MasonLab.Lookups.EntityFrameworkCore` needs no provider class and evicts the set
when a save changes its rows (see [Table sets](flows/table-sets.md)):

```csharp
builder.Services.AddLookups()
    .AddTable<AppDbContext, Country>(
        "country", country => country.Code, country => country.Code, country => country.Name);
builder.Services.AddDbContext<AppDbContext>((services, options) => options.UseNpgsql(connection).AddLookupInvalidation(services));
```

`AddHybridCache()` is optional. With it, each set is read from its provider once per hour (see
[Caching and eviction](flows/caching.md)); without it, every request asks the providers.

## 3. Map the endpoints

```csharp
var api = app.MapGroup("/api");
api.MapLookups();
```

That maps:

| Request | Answer |
| --- | --- |
| `GET /api/lookups` | Every shared set, with an `ETag` header. |
| `GET /api/lookups/priority,country` | Only the sets named, with an ETag of those sets. |
| Either, with `If-None-Match` naming the current ETag | `304 Not Modified`, no body. |

Add `options.AddLookupKeys()` inside `AddOpenApi(...)` so the OpenAPI document lists every key as an enum.

### Apps with controllers

`MapLookups()` and `MapScopedLookups()` are minimal API endpoints. They run beside `MapControllers()` and appear in
the same OpenAPI document, but MVC settings do not reach them. Authorization is the one to check:

| How the app requires a signed-in user | Covers the lookup endpoints |
| --- | --- |
| `[Authorize]` on controllers or a base controller | No |
| A global `AuthorizeFilter` in `AddControllers(...)` | No |
| `app.MapControllers().RequireAuthorization()` | No |
| `FallbackPolicy` in `AddAuthorization(...)` | Yes |
| `RequireAuthorization()` on the group the method returns | Yes |

Where the answer is no, anyone can read the lookups until you protect the group:

```csharp
app.MapControllers();
app.MapGroup("/api").MapLookups().RequireAuthorization();
```

With Swashbuckle, also call `builder.Services.AddEndpointsApiExplorer()`. Without it the document lists only the
controllers. `AddOpenApi()` needs no extra call.

## 4. Read them in Angular

```sh
npm install @masonlab/ng-lookups
```

```ts
bootstrapApplication(App, {
  providers: [provideHttpClient(), provideRouter(routes), provideLookups({ url: '/api/lookups' })],
});
```

```ts
export class TaskForm {
  readonly lookups = injectLookups<'priority' | 'country'>();
  readonly priorities = computed(() => this.lookups.options('priority'));

  priorityLabel(value: number): string {
    return this.lookups.label('priority', value);
  }
}
```

The catalogue loads once at start-up. Later loads send its ETag, so an unchanged catalogue costs a `304`.

## Next

- Next: [The catalogue and its ETag](flows/catalogue-and-etag.md)
