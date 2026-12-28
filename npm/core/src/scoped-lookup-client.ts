import { fetchTransport } from './fetch-transport.js';
import type { LookupEntry } from './lookup-entry.js';
import { lookupLabel } from './lookup-label.js';
import type { LookupOption } from './lookup-option.js';
import { lookupOptions } from './lookup-options.js';
import type { LookupTransport } from './lookup-transport.js';

/**
 * Holds the current scope's own lookup sets (an organization's teams, ledgers), fetched by key on first use. When the
 * scope changes ({@link ScopedLookupClient.reset}), everything held is dropped, and an answer for a scope the session
 * has left is ignored, so one organization's sets never show in another's form.
 *
 * @example
 * ```ts
 * const teams = new ScopedLookupClient<'team'>('/api/organization-lookups', session.organizationId);
 * await teams.load('team');
 * session.onSwitch((id) => teams.reset(id));
 * ```
 */
export class ScopedLookupClient<K extends string = string> {
  private held: Partial<Record<string, readonly LookupEntry[]>> = {};
  private heldScope: string | null;
  private failure: unknown = null;
  private readonly inFlight = new Map<string, Promise<void>>();
  private readonly listeners = new Set<() => void>();

  /**
   * @param url - The scoped endpoint, such as `/api/organization-lookups`. Keys are appended as `/team,ledger`.
   * @param scope - The current scope, or null outside one.
   * @param transport - How requests are sent; {@link fetchTransport} by default.
   */
  constructor(
    private readonly url: string,
    scope: string | null,
    private readonly transport: LookupTransport = fetchTransport(),
  ) {
    this.heldScope = scope;
  }

  /** The scope the sets held belong to; null outside one. */
  get scope(): string | null {
    return this.heldScope;
  }

  /** The last load's failure, or null. The sets already held stay in use. */
  get error(): unknown {
    return this.failure;
  }

  /**
   * Fetches the named sets not held yet, in one request; callers asking for the same sets share it. Never rejects: a
   * failure is kept in `error`. Outside a scope it asks for nothing.
   */
  load(...keys: K[]): Promise<void> {
    const scope = this.heldScope;
    const missing = [...new Set(keys)].filter((key) => !(key in this.held));
    if (scope === null || missing.length === 0) {
      return Promise.resolve();
    }
    // Sorted, so callers asking for the same sets in another order share one request.
    missing.sort((a, b) => a.localeCompare(b));
    const id = `${scope}|${missing.join(',')}`;
    let request = this.inFlight.get(id);
    if (!request) {
      request = this.fetch(scope, missing).finally(() => this.inFlight.delete(id));
      this.inFlight.set(id, request);
    }
    return request;
  }

  /** A set's entries in display order; empty until loaded. */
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

  /** Drops held sets so the next `load` fetches them again, after the page itself changed their rows. */
  forget(...keys: K[]): void {
    const dropped = new Set<string>(keys);
    this.held = Object.fromEntries(Object.entries(this.held).filter(([key]) => !dropped.has(key)));
    this.notify();
  }

  /** Forgets every held set, now for `scope`. Call it when the user switches scope. */
  reset(scope: string | null): void {
    this.heldScope = scope;
    this.held = {};
    this.failure = null;
    this.notify();
  }

  /** Calls `listener` after every change to the sets, the scope or `error`. Returns a function that unsubscribes. */
  subscribe(listener: () => void): () => void {
    this.listeners.add(listener);
    return () => {
      this.listeners.delete(listener);
    };
  }

  private async fetch(scope: string, keys: readonly string[]): Promise<void> {
    try {
      const url = `${this.url.replace(/\/+$/, '')}/${keys.map(encodeURIComponent).join(',')}`;
      const catalogue = await this.transport({ url, eTag: null });
      if (this.heldScope !== scope || catalogue === null) {
        return;
      }
      this.held = { ...this.held, ...Object.fromEntries(catalogue.sets.map((set) => [set.key, set.entries])) };
      this.failure = null;
    } catch (error) {
      if (this.heldScope !== scope) {
        return;
      }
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
