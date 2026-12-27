import { fetchTransport } from './fetch-transport.js';
import { LookupRequestError } from './lookup-request-error.js';

const respond = (status: number, body?: unknown): typeof fetch => {
  const sent: { url: string; headers: Headers }[] = [];
  const fake = (input: string, init?: RequestInit): Promise<Response> => {
    sent.push({ url: input, headers: new Headers(init?.headers) });
    return Promise.resolve(
      new Response(body === undefined ? null : JSON.stringify(body), {
        status,
        headers: { 'Content-Type': 'application/json' },
      }),
    );
  };
  return Object.assign(fake, { sent }) as unknown as typeof fetch;
};

describe('fetchTransport', () => {
  it('sends If-None-Match and returns null on 304', async () => {
    const fake = respond(304);
    const transport = fetchTransport({ fetch: fake, init: { credentials: 'include' } });

    const answer = await transport({ url: '/api/lookups', eTag: '"v1"' });

    expect(answer).toBeNull();
    const [request] = (fake as unknown as { sent: { headers: Headers }[] }).sent;
    expect(request!.headers.get('If-None-Match')).toBe('"v1"');
  });

  it('returns the catalogue on 200', async () => {
    const transport = fetchTransport({ fetch: respond(200, { eTag: '"v2"', sets: [] }) });

    await expect(transport({ url: '/api/lookups', eTag: null })).resolves.toEqual({ eTag: '"v2"', sets: [] });
  });

  it('rejects with the status on any other answer', async () => {
    const transport = fetchTransport({ fetch: respond(404, { title: 'Lookup set not found' }) });

    const failure = transport({ url: '/api/lookups/nope', eTag: null });

    await expect(failure).rejects.toBeInstanceOf(LookupRequestError);
    await expect(failure).rejects.toMatchObject({ status: 404, url: '/api/lookups/nope' });
  });
});
