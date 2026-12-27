/** Options for {@link fetchTransport}. */
export interface FetchTransportOptions {
  /** The `fetch` to call. Defaults to the global one; pass a wrapped one to add headers or handle sign-in. */
  readonly fetch?: typeof fetch;
  /** Extra request options, such as `credentials` or headers. `If-None-Match` is set by the transport. */
  readonly init?: RequestInit;
}
