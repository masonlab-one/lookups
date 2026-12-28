import type { LookupEntry } from './lookup-entry.js';

/** Whether the server kept the entry only for labels: an enum member marked `"retired": "true"`. */
export function isRetiredLookup(entry: LookupEntry): boolean {
  return entry.attributes?.['retired'] === 'true';
}
