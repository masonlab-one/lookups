import type { FetchTransportOptions } from './fetch-transport-options.js';
import type { LookupCatalogue } from './lookup-catalogue.js';
import { LookupRequestError } from './lookup-request-error.js';
import type { LookupTransport } from './lookup-transport.js';

/**
 * A {@link LookupTransport} over `fetch`: sends `If-None-Match`, returns `null` on `304`, the parsed catalogue on
 * `200`, and rejects with a {@link LookupRequestError} on any other status.
 */
export function fetchTransport(options: FetchTransportOptions = {}): LookupTransport {
  return async ({ url, eTag }) => {
    const send = options.fetch ?? globalThis.fetch;
    const headers = new Headers(options.init?.headers);
    headers.set('Accept', 'application/json');
    if (eTag !== null) {
      headers.set('If-None-Match', eTag);
    }
    const response = await send(url, { ...options.init, method: 'GET', headers });
    if (response.status === 304) {
      return null;
    }
    if (!response.ok) {
      throw new LookupRequestError(response.status, url);
    }
    return (await response.json()) as LookupCatalogue;
  };
}
