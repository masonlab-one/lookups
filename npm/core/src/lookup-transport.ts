import type { LookupCatalogue } from './lookup-catalogue.js';
import type { LookupRequest } from './lookup-request.js';

/**
 * Sends a lookup request and returns the catalogue, or `null` when the server answered `304 Not Modified`. Rejects on
 * any other failure. {@link fetchTransport} is the default; pass your own to go through an HTTP client that adds
 * authentication, such as Angular's `HttpClient` or axios.
 */
export type LookupTransport = (request: LookupRequest) => Promise<LookupCatalogue | null>;
