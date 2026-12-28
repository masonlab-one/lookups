# @masonlab/ng-lookups

Angular signal stores for lookup sets: every dropdown's options and every badge's label from one catalogue, fetched
once and revalidated by ETag, plus per-tenant sets that reset when the tenant changes.

Pairs with the .NET packages [MasonLab.Lookups](https://www.nuget.org/packages/MasonLab.Lookups) and
[MasonLab.Lookups.AspNetCore](https://www.nuget.org/packages/MasonLab.Lookups.AspNetCore), or any server that
answers `GET /lookups` with `{ eTag, sets: [{ key, entries: [{ value, name, label }] }] }`.

```sh
npm install @masonlab/ng-lookups
```

```ts
bootstrapApplication(App, {
  providers: [provideHttpClient(), provideRouter(routes), provideLookups({ url: '/api/lookups' })],
});

// In a component
readonly lookups = injectLookups<'priority' | 'file-kind'>();
readonly priorities = computed(() => this.lookups.options('priority'));
label(priority: number) {
  return this.lookups.label('priority', priority);
}
```

Requests go through `HttpClient`, so your interceptors apply. Not using Angular? The framework-free core is
[@masonlab/lookups](https://www.npmjs.com/package/@masonlab/lookups).

Supports Angular 20, 21 and 22. Full guide: [docs.masonlab.one](https://docs.masonlab.one/packages/lookups/).

Licensed under either of MIT or Apache-2.0, at your option.
