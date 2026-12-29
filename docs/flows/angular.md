# The Angular stores

_Step 7 of 11 in the [reading order](../README.md#reading-order)._

`@masonlab/ng-lookups` holds the catalogue in signals, so every component reads the same sets without fetching them.
It supports Angular 20, 21 and 22 and needs no state library. The stores are signal views of the framework-free
clients in `@masonlab/lookups` (see [Any JavaScript app](javascript.md)), and send their requests through
`HttpClient`, so your interceptors (sign-in, problem details) apply.

## Set up

```ts
bootstrapApplication(App, {
  providers: [
    provideHttpClient(),
    provideRouter(routes),
    provideLookups({
      url: '/api/lookups',
      scopedUrl: '/api/organization-lookups',
      scope: () => inject(Session).organizationId(),
      loadWhen: () => inject(Session).isSignedIn(),
    }),
  ],
});
```

| Option | Default | What it does |
| --- | --- | --- |
| `url` | required | The shared catalogue endpoint (`MapLookups`). |
| `scopedUrl` | none | The scoped endpoint (`MapScopedLookups`). Needed only for `injectScopedLookups`. |
| `scope` | none | A function, run in an injection context, that returns the current scope or null. Read a signal here. |
| `loadWhen` | always | A function, run in an injection context, that says whether the catalogue may load yet, such as "signed in". |
| `loadOnStart` | `true` | `false` leaves every load to your code (`injectLookups().load()`). |

## When the catalogue loads

```mermaid
sequenceDiagram
    autonumber
    participant A as App start-up
    participant S as LookupStore
    participant R as Router
    participant API as GET /api/lookups

    A->>S: loadWhen() true?
    S->>API: GET (no If-None-Match yet)
    API-->>S: 200, sets and ETag
    R->>S: NavigationEnd
    Note over S: Loaded and no error: nothing to do
    S->>API: load() later, If-None-Match: ETag
    API-->>S: 304, the sets held stay
```

- At start-up the store loads if `loadWhen` allows. If it does not yet (signed out), or the load failed, the store
  tries again after each navigation, so a login redirect or one network blip does not leave every select empty.
- `load()` sends the ETag held, so an unchanged catalogue costs a `304`. Calls at the same moment share one request.
- `load()` never rejects. A failure is kept in `error()`, and the sets already held stay in use.

## Read sets

```ts
export class TaskList {
  readonly lookups = injectLookups<'priority' | 'status'>();
  readonly statusOptions = computed(() => this.lookups.options('status'));

  priority(row: Task): string {
    return this.lookups.label('priority', row.priority, 'Unknown');
  }
}
```

| Member | Returns |
| --- | --- |
| `entries(key)` | The set's entries in display order; empty until loaded. |
| `label(key, value, fallback?)` | The label of the entry whose `value` or `name` matches. An unknown value shows `fallback`, else the value itself, never a blank. |
| `options(key)` | `{ value, label }[]` valued by each entry's value, for a select. |
| `enumOptions<T>(key)` | `{ value, label }[]` valued by member name, for an API that reads enums by name. |
| `loaded()`, `error()`, `eTag()`, `keys()` | Signals for load state. |

The type parameter (`injectLookups<'priority' | 'status'>()`) makes a typo in a key a compile error.

## Scoped sets

```ts
export class AssignTask {
  readonly teams = injectScopedLookups<'team'>();
  readonly teamOptions = computed(() => this.teams.options('team'));

  constructor() {
    void this.teams.load('team');
  }
}
```

- `load(...keys)` fetches the sets not held yet, in one request. Outside a scope it asks for nothing.
- When `scope()` changes (the user switches organization), every set held is dropped, and an answer that arrives for
  the old scope is ignored, so one organization's teams never show in another's form.
- `forget(...keys)` drops sets so the next `load` fetches them again, after the page itself changed their rows.

## A lazy route with its own lookups

`provideLookups()` can also go in a lazy route's `providers`, such as an admin area served by another API. The route
then gets its own stores, built from its own options, and its components inject them as usual:

```ts
export const routes: Routes = [
  {
    path: 'admin',
    providers: [provideLookups({ url: '/api/admin/lookups', loadWhen: () => inject(Session).isAdmin() })],
    loadChildren: () => import('./admin/routes'),
  },
];
```

## Testing components

Give the component the real stores and answer their requests with `HttpTestingController`:

```ts
TestBed.configureTestingModule({
  providers: [provideHttpClient(), provideHttpClientTesting(), provideLookups({ url: '/api/lookups', loadOnStart: false })],
});
const http = TestBed.inject(HttpTestingController);
const loading = TestBed.runInInjectionContext(() => injectLookups()).load();
http.expectOne('/api/lookups').flush({ eTag: '"1"', sets: [{ key: 'colour', entries: [{ value: '1', name: 'Red', label: 'Red' }] }] });
await loading;
```

## Previous and next

- Previous: [Caching and eviction](caching.md)
- Next: [Any JavaScript app](javascript.md)
