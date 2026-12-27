/**
 * One choice in a lookup set. Branch on `name`, never on `label`, which may be reworded. `attributes` carries
 * per-entry facets (a colour, a group), and is absent when the entry has none.
 */
export interface LookupEntry {
  /** The value stored or sent: an enum's number, a row's id, a code. */
  readonly value: string;
  /** A stable name for code to branch on: an enum member's name, a row's code. */
  readonly name: string;
  /** The text to show. */
  readonly label: string;
  /** Per-entry facets. */
  readonly attributes?: Readonly<Record<string, string>> | null;
}
