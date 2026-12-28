# @masonlab/lookups

Lookup sets for any JavaScript app: every dropdown's options and every badge's label from one catalogue, fetched once
and revalidated by ETag, plus per-tenant sets that reset when the tenant changes. Works with `fetch`, React, Vue,
Svelte, Node.js and any HTTP client. No dependencies.

Pairs with the .NET packages [MasonLab.Lookups](https://www.nuget.org/packages/MasonLab.Lookups) and
[MasonLab.Lookups.AspNetCore](https://www.nuget.org/packages/MasonLab.Lookups.AspNetCore), or any server that
answers `GET /lookups` with `{ eTag, sets: [{ key, entries: [{ value, name, label }] }] }`. For Angular, use
[@masonlab/ng-lookups](https://www.npmjs.com/package/@masonlab/ng-lookups), which builds on this package.

```sh
npm install @masonlab/lookups
```

```ts
import { LookupClient } from '@masonlab/lookups';

const lookups = new LookupClient<'priority' | 'file-kind'>('/api/lookups');
await lookups.load(); // later loads send the ETag; an unchanged catalogue costs a 304

lookups.label('priority', 5); // "Normal"
lookups.options('priority'); // [{ value: '0', label: 'Low' }, { value: '5', label: 'Normal' }]
lookups.enumOptions('priority'); // [{ value: 'Low', label: 'Low' }, ...] for an API that reads enums by name
lookups.subscribe(() => render());
```

Full guide: [docs.masonlab.one](https://docs.masonlab.one/packages/lookups/).

Licensed under either of MIT or Apache-2.0, at your option.
