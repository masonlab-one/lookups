/** A lookup request the server answered with a status other than 200 or 304. */
export class LookupRequestError extends Error {
  /** The HTTP status code. */
  readonly status: number;
  /** The URL that was asked. */
  readonly url: string;

  constructor(status: number, url: string) {
    super(`The lookup request to ${url} failed with HTTP ${String(status)}.`);
    this.name = 'LookupRequestError';
    this.status = status;
    this.url = url;
  }
}
