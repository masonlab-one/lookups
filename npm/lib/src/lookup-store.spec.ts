import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { injectLookups } from './inject-lookups';
import type { LookupCatalogue } from '@masonlab/lookups';
import { LOOKUPS_CONFIG } from './lookups-config';

type Key = 'colour' | 'priority';

const catalogue: LookupCatalogue<Key> = {
  eTag: '"v1"',
  sets: [
    { key: 'colour', entries: [{ value: '1', name: 'Green', label: 'Green' }] },
    { key: 'priority', entries: [{ value: '5', name: 'Normal', label: 'Normal' }] },
  ],
};

function setup() {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: LOOKUPS_CONFIG, useValue: { url: '/api/lookups' } },
    ],
  });
  const store = TestBed.runInInjectionContext(() => injectLookups<Key>());
  return { store, http: TestBed.inject(HttpTestingController) };
}

describe('LookupStore', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('loads the catalogue and reads sets, labels and options', async () => {
    const { store, http } = setup();
    const loading = store.load();
    http.expectOne('/api/lookups').flush(catalogue);
    await loading;

    expect(store.loaded()).toBe(true);
    expect(store.eTag()).toBe('"v1"');
    expect(store.keys()).toEqual(['colour', 'priority']);
    expect(store.label('priority', 5)).toBe('Normal');
    expect(store.options('colour')).toEqual([{ value: '1', label: 'Green' }]);
    expect(store.enumOptions('colour')).toEqual([{ value: 'Green', label: 'Green' }]);
  });

  it('revalidates with If-None-Match and keeps the sets on 304', async () => {
    const { store, http } = setup();
    const first = store.load();
    http.expectOne('/api/lookups').flush(catalogue);
    await first;

    const second = store.load();
    const request = http.expectOne('/api/lookups');
    expect(request.request.headers.get('If-None-Match')).toBe('"v1"');
    request.flush(null, { status: 304, statusText: 'Not Modified' });
    await second;

    expect(store.error()).toBeNull();
    expect(store.entries('colour')).toHaveLength(1);
  });

  it('shares one request between callers', async () => {
    const { store, http } = setup();
    const both = Promise.all([store.load(), store.load()]);
    http.expectOne('/api/lookups').flush(catalogue);
    await both;
  });

  it('keeps what it holds when a load fails, and never rejects', async () => {
    const { store, http } = setup();
    const first = store.load();
    http.expectOne('/api/lookups').flush(catalogue);
    await first;

    const second = store.load();
    http.expectOne('/api/lookups').flush('down', { status: 503, statusText: 'Unavailable' });
    await second;

    expect(store.error()).not.toBeNull();
    expect(store.label('priority', '5')).toBe('Normal');
  });

  it('answers empty and falls back before the first load', () => {
    const { store } = setup();
    expect(store.loaded()).toBe(false);
    expect(store.entries('colour')).toEqual([]);
    expect(store.label('colour', 7)).toBe('7');
  });
});
