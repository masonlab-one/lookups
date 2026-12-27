/** One request a {@link LookupTransport} sends: the URL, and the ETag of the sets held, if any. */
export interface LookupRequest {
  /** The URL to GET. */
  readonly url: string;
  /** Sent as `If-None-Match` when not null, so an unchanged catalogue answers `304 Not Modified`. */
  readonly eTag: string | null;
}
