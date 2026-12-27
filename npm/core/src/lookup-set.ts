import type { LookupEntry } from './lookup-entry.js';

/** A named lookup set: the choices of one dropdown, filter or badge, in display order. */
export interface LookupSet<K extends string = string> {
  /** The set's key. */
  readonly key: K;
  /** The entries, in display order. */
  readonly entries: readonly LookupEntry[];
}
