/** One choice for a select or a filter: structurally the `{ value, label }` shape most component kits take. */
export interface LookupOption<T extends string = string> {
  /** The value to bind. */
  readonly value: T;
  /** The text to show. */
  readonly label: string;
}
