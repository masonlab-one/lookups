import { fetchTransport } from './fetch-transport.js';
import type { LookupEntry } from './lookup-entry.js';
import { lookupLabel } from './lookup-label.js';
import type { LookupOption } from './lookup-option.js';
import { lookupOptions } from './lookup-options.js';
import type { LookupTransport } from './lookup-transport.js';

/**
 * Holds the shared lookup catalogue for any JavaScript app: fetched once, then revalidated by ETag so an unchanged
 * catalogue costs a `304`. Read entries, labels and options here instead of copying a list into a component, and
 * `subscribe` to re-render when a load changes them.
 *
 * @example
 * ```ts
 * const lookups = new LookupClient<'priority' | 'file-kind'>('/api/lookups');
 * await lookups.load();
 * lookups.label('priority', 5); // "Normal"
 * ```
 */
export class LookupClient<K extends string = string> {
  private held: Partial<Record<string, readonly LookupEntry[]>> = {};
  private version: string | null = null;
  private done = false;
  private failure: unknown = null;
  private inFlight: Promise<void> | null = null;
  private readonly listeners = new Set<() => void>();

  /**
   * @param url - The catalogue endpoint, such as `/api/lookups`.
   * @param transport - How requests are sent; {@link fetchTransport} by default.
   */
  constructor(
    private readonly url: string,
    private readonly transport: LookupTransport = fetchTransport(),
  ) {}

  /** True once a load has answered, even with a `304`. */
  get loaded(): boolean {
    return this.done;
  }

  /** The last load's failure, or null. The sets already held stay in use. */
  get error(): unknown {
    return this.failure;
  }

  /** The version of the sets held, or null before the first load. */
  get eTag(): string | null {
    return this.version;
  }

  /** The keys of the sets held. */
  get keys(): readonly K[] {
    return Object.keys(this.held) as K[];
  }

  /**
   * Fetches the catalogue, or confirms the one held is current. Callers at the same time share one request. Never
   * rejects: a failure is kept in `error`, and the sets already held stay in use.
   */
  load(): Promise<void> {
    this.inFlight ??= this.fetch().finally(() => {
      this.inFlight = null;
    });
    return this.inFlight;
  }

  /** A set's entries in display order; empty until loaded, or for a key the server does not serve. */
  entries(key: K): readonly LookupEntry[] {
    return this.held[key] ?? [];
  }

  /** The label for a value, matched by value or name (see {@link lookupLabel}). */
  label(key: K, value: string | number | null | undefined, fallback?: string): string {
    return lookupLabel(this.entries(key), value, fallback);
  }

  /** A set as select options valued by each entry's value. */
  options(key: K): readonly LookupOption[] {
    return lookupOptions(this.entries(key));
  }

  /** An enum set as select options valued by member name, the form an API that reads enums by name expects. */
  enumOptions<T extends string = string>(key: K): readonly LookupOption<T>[] {
    return lookupOptions<T>(this.entries(key), 'name');
  }

  /** Calls `listener` after every change to the sets, `loaded` or `error`. Returns a function that unsubscribes. */
  subscribe(listener: () => void): () => void {
    this.listeners.add(listener);
    return () => {
      this.listeners.delete(listener);
    };
  }

  private async fetch(): Promise<void> {
    try {
      const catalogue = await this.transport({ url: this.url, eTag: this.version });
      if (catalogue !== null) {
        this.held = Object.fromEntries(catalogue.sets.map((set) => [set.key, set.entries]));
        this.version = catalogue.eTag;
      }
      this.done = true;
      this.failure = null;
    } catch (error) {
      this.failure = error;
    }
    this.notify();
  }

  private notify(): void {
    for (const listener of [...this.listeners]) {
      listener();
    }
  }
}
