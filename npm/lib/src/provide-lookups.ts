import {
  DestroyRef,
  Injector,
  type EnvironmentProviders,
  inject,
  makeEnvironmentProviders,
  provideEnvironmentInitializer,
  runInInjectionContext,
} from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { LookupStore } from './lookup-store';
import { ScopedLookupStore } from './scoped-lookup-store';
import { LOOKUPS_CONFIG } from './lookups-config';
import type { LookupsOptions } from './lookups-options';

/**
 * Sets up the lookup stores, and loads the catalogue at start-up when `loadWhen` allows. A load that failed, or was
 * not allowed yet, is tried again after each navigation, so one network blip does not leave every select empty.
 * Needs `provideHttpClient()` and the router. Given to a lazy route's `providers`, it sets up that route's own stores
 * from its own options, beside any the application has.
 *
 * @example
 * ```ts
 * bootstrapApplication(App, {
 *   providers: [
 *     provideHttpClient(),
 *     provideLookups({
 *       url: '/api/lookups',
 *       scopedUrl: '/api/organization-lookups',
 *       scope: () => inject(Session).organizationId(),
 *       loadWhen: () => inject(Session).isSignedIn(),
 *     }),
 *   ],
 * });
 * ```
 */
export function provideLookups(options: LookupsOptions): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: LOOKUPS_CONFIG, useValue: options },
    { provide: LookupStore.token, useFactory: () => LookupStore.fromConfig() },
    { provide: ScopedLookupStore.token, useFactory: () => ScopedLookupStore.fromConfig() },
    provideEnvironmentInitializer(() => {
      if (options.loadOnStart === false) {
        return;
      }
      const store = inject(LookupStore.token);
      const injector = inject(Injector);
      const loadWhen = options.loadWhen;
      const allowed = (): boolean => (loadWhen ? runInInjectionContext(injector, loadWhen) : true);
      const ensureLoaded = (): void => {
        if (allowed() && (!store.loaded() || store.error() !== null)) {
          void store.load();
        }
      };
      ensureLoaded();
      const router = inject(Router, { optional: true });
      if (router) {
        const subscription = router.events.subscribe((event) => {
          if (event instanceof NavigationEnd) {
            ensureLoaded();
          }
        });
        inject(DestroyRef).onDestroy(() => {
          subscription.unsubscribe();
        });
      }
    }),
  ]);
}
