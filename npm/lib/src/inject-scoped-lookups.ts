import { inject } from '@angular/core';
import { ScopedLookupStore } from './scoped-lookup-store';

/**
 * The application's `ScopedLookupStore`, with keys typed as `K`. Needs `scopedUrl` and `scope` in `provideLookups`.
 * Call it in an injection context, then `load` the sets a page needs.
 */
export function injectScopedLookups<K extends string = string>(): ScopedLookupStore<K> {
  return inject(ScopedLookupStore.token);
}
