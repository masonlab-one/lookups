# Any JavaScript app

_Step 7 of 9 in the [reading order](../README.md#reading-order)._

`@masonlab/lookups` holds the catalogue in memory for any JavaScript app: plain `fetch`, React, Vue, Svelte, Solid,
Node.js or a mobile web view. It has no dependencies. The Angular package is built on it.

```sh
npm install @masonlab/lookups
```

## The shared catalogue

```ts
import { LookupClient } from '@masonlab/lookups';

export const lookups = new LookupClient<'priority' | 'status'>('/api/lookups');

await lookups.load();
lookups.label('priority', 5); // "Normal"
lookups.options('status'); // [{ value: '1', label: 'Open' }, ...]
lookups.enumOptions('status'); // valued by name: [{ value: 'Open', label: 'Open' }, ...]
```

`load()` works as in the Angular store: it sends the ETag held, keeps the sets on a `304`, shares one request between
callers at the same moment, and never rejects (a failure is kept in `error`). Call it at start-up and again when you
want to revalidate, such as when the tab regains focus.

## Re-render on change

`subscribe(listener)` calls the listener after every load and returns a function that unsubscribes. In React:

```ts
import { useSyncExternalStore } from 'react';

let version = 0;
lookups.subscribe(() => version++);

export function useLookups() {
  useSyncExternalStore(
    (onChange) => lookups.subscribe(onChange),
    () => version,
  );
  return lookups;
}
```

In Vue, bump a `ref` in the listener and read it in a `computed`; in Svelte, wrap the client in a `readable` store.

## Your own HTTP client

The client sends requests through a **transport**: a function that takes `{ url, eTag }` and returns the catalogue, or
`null` for a `304`. The default, `fetchTransport()`, uses the global `fetch`:

```ts
const lookups = new LookupClient('/api/lookups', fetchTransport({ init: { credentials: 'include' } }));
```

To go through a client that adds sign-in headers, write a transport for it:

```ts
import axios from 'axios';
import type { LookupTransport } from '@masonlab/lookups';

const viaAxios: LookupTransport = async ({ url, eTag }) => {
  const response = await axios.get(url, {
    headers: eTag ? { 'If-None-Match': eTag } : {},
    validateStatus: (status) => status === 200 || status === 304,
  });
  return response.status === 304 ? null : response.data;
};
```

`fetchTransport` rejects with a `LookupRequestError` carrying the `status` and `url` when the server answers anything
other than `200` or `304`.

## Scoped sets

```ts
import { ScopedLookupClient } from '@masonlab/lookups';

const teams = new ScopedLookupClient<'team'>('/api/organization-lookups', session.organizationId);
await teams.load('team');

session.onSwitch((organizationId) => teams.reset(organizationId));
```

`reset(scope)` drops every set held, and an answer that arrives for the old scope is ignored. The Angular store calls
it for you when its `scope` signal changes.

## Previous and next

- Previous: [The Angular stores](angular.md)
- Next: [API reference](../reference.md)
