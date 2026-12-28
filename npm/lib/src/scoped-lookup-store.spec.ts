import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { injectScopedLookups } from './inject-scoped-lookups';
import { LOOKUPS_CONFIG } from './lookups-config';

type Key = 'ledger' | 'team';

function setup(initial: string | null = 'org-1') {
  const scope = signal<string | null>(initial);
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      {
        provide: LOOKUPS_CONFIG,
        useValue: { url: '/api/lookups', scopedUrl: '/api/organization-lookups/', scope: () => scope() },
      },
    ],
  });
  const store = TestBed.runInInjectionContext(() => injectScopedLookups<Key>());
  return { store, scope, http: TestBed.inject(HttpTestingController) };
}

const sets = (scope: string, ...keys: string[]) => ({
  eTag: '"x"',
  sets: keys.map((key) => ({ key, entries: [{ value: '1', name: `${key}-${scope}`, label: `${key} of ${scope}` }] })),
});

describe('ScopedLookupStore', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('fetches missing sets in one sorted request and keeps them', async () => {
    const { store, http } = setup();
    const loading = store.load('team', 'ledger', 'team');
    http.expectOne('/api/organization-lookups/ledger,team').flush(sets('org-1', 'ledger', 'team'));
    await loading;

    expect(store.label('team', 1)).toBe('team of org-1');
    expect(store.options('team')).toEqual([{ value: '1', label: 'team of org-1' }]);
    expect(store.enumOptions('team')).toEqual([{ value: 'team-org-1', label: 'team of org-1' }]);
    await store.load('team');
    http.expectNone(() => true);
  });

  it('drops everything when the scope changes, and ignores a late answer', async () => {
    const { store, scope, http } = setup();
    const first = store.load('team');
    http.expectOne('/api/organization-lookups/team').flush(sets('org-1', 'team'));
    await first;

    const late = store.load('ledger');
    scope.set('org-2');
    TestBed.tick();
    expect(store.scope()).toBe('org-2');
    expect(store.entries('team')).toEqual([]);

    http.expectOne('/api/organization-lookups/ledger').flush(sets('org-1', 'ledger'));
    await late;
    expect(store.entries('ledger')).toEqual([]);
  });

  it('asks for nothing outside a scope', async () => {
    const { store, http } = setup(null);
    await store.load('team');
    http.expectNone(() => true);
  });

  it('refetches a forgotten set', async () => {
    const { store, http } = setup();
    const first = store.load('team');
    http.expectOne('/api/organization-lookups/team').flush(sets('org-1', 'team'));
    await first;

    store.forget('team');
    const again = store.load('team');
    http.expectOne('/api/organization-lookups/team').flush(sets('org-1', 'team'));
    await again;
    expect(store.entries('team')).toHaveLength(1);
  });

  it('records a failure for the current scope', async () => {
    const { store, http } = setup();
    const loading = store.load('team');
    http.expectOne('/api/organization-lookups/team').flush('no', { status: 403, statusText: 'Forbidden' });
    await loading;
    expect(store.error()).not.toBeNull();
  });
});
