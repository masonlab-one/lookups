import type { LookupEntry } from './lookup-entry.js';

/**
 * The label for a value, matched by `value` or by `name`. An unknown value shows `fallback`, or else the value
 * itself, never a blank cell; `null` and `undefined` show `fallback` or an empty string.
 *
 * @example
 * ```ts
 * lookupLabel(entries, 5); // "Normal"
 * lookupLabel(entries, 'Normal'); // "Normal"
 * lookupLabel(entries, 99); // "99"
 * ```
 */
export function lookupLabel(
  entries: readonly LookupEntry[],
  value: string | number | null | undefined,
  fallback?: string,
): string {
  if (value === null || value === undefined) {
    return fallback ?? '';
  }
  const text = String(value);
  const entry = entries.find((candidate) => candidate.value === text || candidate.name === text);
  return entry?.label ?? fallback ?? text;
}
