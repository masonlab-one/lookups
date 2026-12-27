import type { LookupEntry } from './lookup-entry.js';
import type { LookupOption } from './lookup-option.js';

/**
 * A set's entries as select options. `by: 'value'` (the default) binds each entry's value; `by: 'name'` binds its
 * stable name, the form an API that reads enums by name expects.
 */
export function lookupOptions<T extends string = string>(
  entries: readonly LookupEntry[],
  by: 'value' | 'name' = 'value',
): readonly LookupOption<T>[] {
  return entries.map((entry) => ({ value: (by === 'name' ? entry.name : entry.value) as T, label: entry.label }));
}
