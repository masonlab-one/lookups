# Scoped sets

_Step 5 of 11 in the [reading order](../README.md#reading-order)._

Some lists differ per tenant: an organization's teams, its cost centres, its custom ticket types. Those are **scoped
sets**. They are served from their own endpoint, cached per scope, and never mixed into the shared catalogue.

## Serve one

```csharp
public sealed class TeamLookups(AppDbContext db) : IScopedLookupProvider
{
    public IReadOnlyCollection<string> Keys => ["team", "cost-centre"];

    public async Task<IReadOnlyList<LookupEntry>> GetEntriesAsync(
        string key, string scope, CancellationToken cancellationToken = default) =>
        key switch
        {
            "team" => await db.Teams
                .Where(team => team.OrganizationId == scope)
                .OrderBy(team => team.Name)
                .Select(team => new LookupEntry(team.Id, team.Slug, team.Name, null))
                .ToListAsync(cancellationToken),
            _ => await db.CostCentres
                .Where(centre => centre.OrganizationId == scope)
                .Select(centre => new LookupEntry(centre.Code, centre.Code, centre.Name, null))
                .ToListAsync(cancellationToken),
        };
}

builder.Services.AddLookups()
    .AddScopedProvider<TeamLookups>()
    .AddScope(services => services.GetRequiredService<IHttpContextAccessor>()
        .HttpContext?.User.FindFirst("org_id")?.Value);

app.MapGroup("/api").RequireAuthorization().MapScopedLookups("organization-lookups");
```

## How the scope is found

```mermaid
flowchart LR
    R[GET /api/organization-lookups/team] --> K{Keys well formed and served?}
    K -- no --> E1[400 or 404]
    K -- yes --> S{ILookupScope.Current}
    S -- null or empty --> E2[403, code NoScope]
    S -- org-7 --> C[Cache key lookups:scope:org-7:team]
    C --> P[TeamLookups.GetEntriesAsync team, org-7 on a miss]
    P --> A[200 with an ETag over the asked sets]
```

- `AddScope(Func<IServiceProvider, string?>)` reads the scope from the request's services, again on every read, so a
  background job that works through several tenants in one service scope reads each tenant's sets. `AddScope<TScope>()`
  registers a class of your own that implements `ILookupScope`, for when the logic needs its own dependencies.
- **Take the scope from something the user cannot forge**: a claim in the token, or a membership your app checked.
  The package trusts whatever `Current` returns; a raw request header would let any caller read another tenant's sets.
- No scope (signed out, or a platform user outside any organization) refuses the request with `403` and code
  `NoScope`. Shared sets keep working.

## Versions per scope

The scoped endpoint's ETag covers only the sets asked, for the current scope. Tenants never share a version, and a
change in one organization never makes another organization's clients reload.

## Evicting after a write

```csharp
await lookups.InvalidateScopedAsync("team", organizationId);   // one organization's team list
await lookups.InvalidateScopedAsync("team");                    // every organization's team list
await lookups.InvalidateAllAsync();                              // every set, shared and scoped, everywhere
```

See [Caching and eviction](caching.md) for what each call removes.

## Previous and next

- Previous: [Table sets](table-sets.md)
- Next: [Caching and eviction](caching.md)
