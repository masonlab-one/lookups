/** Where the lookup endpoints are and when to load. Passed to `provideLookups`. */
export interface LookupsOptions {
  /** The shared catalogue endpoint, such as `/api/lookups`. */
  readonly url: string;
  /** The scoped sets endpoint, such as `/api/organization-lookups`. Needed only for `ScopedLookupStore`. */
  readonly scopedUrl?: string;
  /**
   * The current scope (an organization or tenant id), or null outside one. Always called in an injection context, so
   * it may use `inject`; when the value changes, the scoped sets held are dropped. Usually a signal from your session.
   */
  readonly scope?: () => string | null;
  /**
   * Whether the catalogue may load now, such as once the user is signed in. Default: always. Called in an injection
   * context at start-up and after each navigation, until a load succeeds.
   */
  readonly loadWhen?: () => boolean;
  /** Load the catalogue at start-up. Default true; set false to load on first use with `LookupStore.load()`. */
  readonly loadOnStart?: boolean;
}
