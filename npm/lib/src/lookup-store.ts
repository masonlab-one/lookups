import { HttpClient } from '@angular/common/http';
import { InjectionToken, type Signal, computed, inject, signal } from '@angular/core';
import { LookupClient, type LookupEntry, type LookupOption } from '@masonlab/lookups';
import { httpClientTransport } from './http-client-transport';
import { LOOKUPS_CONFIG } from './lookups-config';

/**
 * Every shared lookup set the UI shows, from the one catalogue: fetched once, then revalidated by ETag so an
 * unchanged catalogue costs a 304. Read entries, labels and options here instead of copying a list into a component.
 * Get it with `injectLookups<YourKeys>()` to type the keys. A signal view of `LookupClient` from `@masonlab/lookups`.
 */
export class LookupStore<K extends string = string> {
  /** The store of the injector `provideLookups()` was given to: the application's, or a lazy route's own. */
  static readonly token = new InjectionToken<LookupStore>('LookupStore', {
    providedIn: 'root',
    factory: () => LookupStore.fromConfig(),
  });

  /** Builds a store from the nearest `provideLookups()` options. Call it in an injection context. */
  static fromConfig(): LookupStore {
    return new LookupStore(inject(HttpClient), inject(LOOKUPS_CONFIG).url);
  }

  private readonly client: LookupClient<K>;
  // Bumped on every change the client reports, so the signals below recompute.
  private readonly changes = signal(0);

  /** True once a load has answered, even with a 304. */
  readonly loaded: Signal<boolean> = computed(() => this.read(() => this.client.loaded));
  /** The last load's failure, or null. The sets already held stay in use. */
  readonly error: Signal<unknown> = computed(() => this.read(() => this.client.error));
  /** The version of the sets held, or null before the first load. */
  readonly eTag: Signal<string | null> = computed(() => this.read(() => this.client.eTag));
  /** The keys of the sets held. */
  readonly keys: Signal<readonly K[]> = computed(() => this.read(() => this.client.keys));

  constructor(http: HttpClient, url: string) {
    this.client = new LookupClient<K>(url, httpClientTransport(http));
    this.client.subscribe(() => {
      this.changes.update((count) => count + 1);
    });
  }

  /**
   * Fetches the catalogue, or confirms the one held is current. Callers at the same time share one request. Never
   * rejects: a failure is kept in `error`, and the sets already held stay in use.
   */
  load(): Promise<void> {
    return this.client.load();
  }

  /** A set's entries in display order; empty until loaded, or for a key the server does not serve. */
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

  private read<T>(value: () => T): T {
    this.changes();
    return value();
  }
}
