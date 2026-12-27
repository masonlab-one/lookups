import type { LookupCatalogue } from './lookup-catalogue.js';
import { LookupClient } from './lookup-client.js';
import type { LookupRequest } from './lookup-request.js';

const catalogue: LookupCatalogue = {
  eTag: '"v1"',
  sets: [
    {
      key: 'priority',
      entries: [
        { value: '0', name: 'Low', label: 'Low' },
        { value: '5', name: 'Normal', label: 'Normal' },
      ],
    },
  ],
};

describe('LookupClient', () => {
  it('loads the catalogue and reads labels and options', async () => {
    const client = new LookupClient<'priority'>('/api/lookups', () => Promise.resolve(catalogue));

    await client.load();

    expect(client.loaded).toBe(true);
    expect(client.eTag).toBe('"v1"');
    expect(client.keys).toEqual(['priority']);
    expect(client.label('priority', 5)).toBe('Normal');
    expect(client.options('priority')).toEqual([
      { value: '0', label: 'Low' },
      { value: '5', label: 'Normal' },
    ]);
    expect(client.enumOptions('priority').map((option) => option.value)).toEqual(['Low', 'Normal']);
  });

  it('sends the ETag held and keeps the sets on a 304', async () => {
    const requests: LookupRequest[] = [];
    let answer: LookupCatalogue | null = catalogue;
    const client = new LookupClient('/api/lookups', (request) => {
      requests.push(request);
      return Promise.resolve(answer);
    });

    await client.load();
    answer = null;
    await client.load();

    expect(requests.map((request) => request.eTag)).toEqual([null, '"v1"']);
    expect(client.label('priority', 0)).toBe('Low');
  });

  it('shares one request between callers at the same time', async () => {
    let calls = 0;
    const client = new LookupClient('/api/lookups', () => {
      calls++;
      return Promise.resolve(catalogue);
    });

    await Promise.all([client.load(), client.load()]);

    expect(calls).toBe(1);
  });

  it('keeps a failure in error without rejecting, and clears it on the next good load', async () => {
    let fail = true;
    const client = new LookupClient('/api/lookups', () =>
      fail ? Promise.reject(new Error('offline')) : Promise.resolve(catalogue),
    );

    await client.load();
    expect(client.loaded).toBe(false);
    expect((client.error as Error).message).toBe('offline');

    fail = false;
    await client.load();
    expect(client.error).toBeNull();
    expect(client.loaded).toBe(true);
  });

  it('tells subscribers after each load until they unsubscribe', async () => {
    const client = new LookupClient('/api/lookups', () => Promise.resolve(catalogue));
    let calls = 0;
    const unsubscribe = client.subscribe(() => calls++);

    await client.load();
    unsubscribe();
    await client.load();

    expect(calls).toBe(1);
  });

  it('answers empty for a key it does not hold', () => {
    const client = new LookupClient('/api/lookups', () => Promise.resolve(catalogue));

    expect(client.entries('missing')).toEqual([]);
    expect(client.label('missing', 7)).toBe('7');
  });
});
