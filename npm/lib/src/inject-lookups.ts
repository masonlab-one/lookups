import { inject } from '@angular/core';
import { LookupStore } from './lookup-store';

/**
 * The application's `LookupStore`, with keys typed as `K` (for example a union generated from the OpenAPI document).
 * Call it in an injection context.
 *
 * @example
 * ```ts
 * type LookupKey = LookupSet['key']; // from your generated client
 * readonly lookups = injectLookups<LookupKey>();
 * readonly colours = computed(() => this.lookups.options('colour'));
 * ```
 */
export function injectLookups<K extends string = string>(): LookupStore<K> {
  return inject(LookupStore.token) as LookupStore<K>;
}
