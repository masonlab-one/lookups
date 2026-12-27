import type { LookupSet } from './lookup-set.js';

/** Lookup sets under one ETag, as the server sends them. */
export interface LookupCatalogue<K extends string = string> {
  /** The version of the sets, sent back as `If-None-Match`. */
  readonly eTag: string;
  /** The sets. */
  readonly sets: readonly LookupSet<K>[];
}
