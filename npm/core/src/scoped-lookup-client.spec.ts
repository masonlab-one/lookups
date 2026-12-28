import type { LookupCatalogue } from './lookup-catalogue.js';
import type { LookupRequest } from './lookup-request.js';
import { ScopedLookupClient } from './scoped-lookup-client.js';

const answerFor = (url: string): LookupCatalogue => {
  const keys = url.slice(url.lastIndexOf('/') + 1).split(',');
  return {
    eTag: '"s"',
    sets: keys.map((key) => ({ key, entries: [{ value: '1', name: key, label: `${key} at ${url}` }] })),
  };
};

describe('ScopedLookupClient', () => {
  it('fetches the missing sets in one sorted request, once', async () => {
    const requests: LookupRequest[] = [];
    const client = new ScopedLookupClient<'team' | 'ledger'>('/api/org-lookups/', 'org-1', (request) => {
      requests.push(request);
      return Promise.resolve(answerFor(request.url));
    });

    await Promise.all([client.load('team', 'ledger'), client.load('ledger', 'team')]);
    await client.load('team');

    expect(requests).toEqual([{ url: '/api/org-lookups/ledger,team', eTag: null }]);
    expect(client.entries('team')).toHaveLength(1);
    expect(client.options('team')).toEqual([{ value: '1', label: 'team at /api/org-lookups/ledger,team' }]);
    expect(client.enumOptions('team')).toEqual([{ value: 'team', label: 'team at /api/org-lookups/ledger,team' }]);
  });

  it('asks for nothing outside a scope', async () => {
    let calls = 0;
    const client = new ScopedLookupClient('/api/org-lookups', null, () => {
      calls++;
      return Promise.resolve(null);
    });

    await client.load('team');

    expect(calls).toBe(0);
  });

  it('drops the sets on reset and ignores an answer for the scope it left', async () => {
    let release: (value: LookupCatalogue) => void = () => undefined;
    const client = new ScopedLookupClient(
      '/api/org-lookups',
      'org-1',
      () => new Promise((resolve) => (release = resolve)),
    );

    const pending = client.load('team');
    client.reset('org-2');
    release(answerFor('/api/org-lookups/team'));
    await pending;

    expect(client.scope).toBe('org-2');
    expect(client.entries('team')).toEqual([]);
  });

  it('fetches again after forget', async () => {
    let calls = 0;
    const client = new ScopedLookupClient('/api/org-lookups', 'org-1', (request) => {
      calls++;
      return Promise.resolve(answerFor(request.url));
    });

    await client.load('team');
    client.forget('team');
    await client.load('team');

    expect(calls).toBe(2);
  });

  it('keeps a failure in error for the current scope only', async () => {
    const client = new ScopedLookupClient('/api/org-lookups', 'org-1', () => Promise.reject(new Error('down')));

    await client.load('team');

    expect((client.error as Error).message).toBe('down');
    client.reset('org-2');
    expect(client.error).toBeNull();
  });
});
