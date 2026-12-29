import { HttpClient } from '@angular/common/http';
import {
  InjectionToken,
  Injector,
  type Signal,
  computed,
  effect,
  inject,
  runInInjectionContext,
  signal,
  untracked,
} from '@angular/core';
import { type LookupEntry, type LookupOption, ScopedLookupClient } from '@masonlab/lookups';
import { httpClientTransport } from './http-client-transport';
import { LOOKUPS_CONFIG } from './lookups-config';

/**
 * The current scope's own lookup sets (an organization's ledgers, teams), fetched by key on first use. When the scope
 * changes, everything held is dropped, and an answer for a scope the session has left is ignored. Get it with
 * `injectScopedLookups<YourKeys>()`. A signal view of `ScopedLookupClient` from `@masonlab/lookups`.
 */
export class ScopedLookupStore<K extends string = string> {
  /** The store of the injector `provideLookups()` was given to: the application's, or a lazy route's own. */
  static readonly token = new InjectionToken<ScopedLookupStore>('ScopedLookupStore', {
    providedIn: 'root',
    factory: () => ScopedLookupStore.fromConfig(),
  });

  /** Builds a store from the nearest `provideLookups()` options. Call it in an injection context. */
  static fromConfig(): ScopedLookupStore {
    const config = inject(LOOKUPS_CONFIG);
    if (!config.scopedUrl || !config.scope) {
      throw new Error('ScopedLookupStore needs scopedUrl and scope in provideLookups().');
    }
    const injector = inject(Injector);
    const scope = config.scope;
    return new ScopedLookupStore(inject(HttpClient), config.scopedUrl, () => runInInjectionContext(injector, scope));
  }

  private readonly client: ScopedLookupClient<K>;
  // Bumped on every change the client reports, so the signals below recompute.
  private readonly changes = signal(0);

  /** The scope the sets held belong to; null outside one. */
  readonly scope: Signal<string | null> = computed(() => this.read(() => this.client.scope));
  /** The last load's failure, or null. The sets already held stay in use. */
  readonly error: Signal<unknown> = computed(() => this.read(() => this.client.error));

  /** Watches `currentScope` for changes; call in an injection context. */
  constructor(http: HttpClient, url: string, currentScope: () => string | null) {
    this.client = new ScopedLookupClient<K>(url, untracked(currentScope), httpClientTransport(http));
    this.client.subscribe(() => {
      this.changes.update((count) => count + 1);
    });
    effect(() => {
      const scope = currentScope();
      untracked(() => {
        if (scope !== this.client.scope) {
          this.client.reset(scope);
        }
      });
    });
  }

  /**
   * Fetches the named sets not held yet, in one request; callers asking for the same sets share it. Never rejects: a
   * failure is kept in `error`. Outside a scope it asks for nothing.
   */
  load(...keys: K[]): Promise<void> {
    return this.client.load(...keys);
  }

  /** A set's entries in display order; empty until loaded. */
  entries(key: K): readonly LookupEntry[] {
    return this.read(() => this.client.entries(key));
  }

  /** The label for a value, matched by value or name (see `lookupLabel`). */
  label(key: K, value: string | number | null | undefined, fallback?: string): string {
    return this.read(() => this.client.label(key, value, fallback));
  }

  /** A set as select options valued by each entry's value. */
  options(key: K): readonly LookupOption[] {
    return this.read(() => this.client.options(key));
  }

  /**
   * An enum set as select options valued by member name, the form an API that reads enums by name expects. Type the
   * value with the generated enum: `enumOptions<Frequency>('frequency')`.
   */
  enumOptions<T extends string = string>(key: K): readonly LookupOption<T>[] {
    return this.read(() => this.client.enumOptions<T>(key));
  }

  /** Drops held sets so the next `load` fetches them again, after the page itself changed their rows. */
  forget(...keys: K[]): void {
    this.client.forget(...keys);
  }

  /** Forgets every held set, now for `scope`. Called by the store itself when the scope changes. */
  reset(scope: string | null): void {
    this.client.reset(scope);
  }

  private read<T>(value: () => T): T {
    this.changes();
    return value();
  }
}
