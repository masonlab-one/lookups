import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { EnvironmentInjector, createEnvironmentInjector, inject, runInInjectionContext, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { injectLookups } from './inject-lookups';
import { injectScopedLookups } from './inject-scoped-lookups';
import { provideLookups } from './provide-lookups';

class Session {
  readonly signedIn = signal(false);
}

function setup(loadOnStart?: boolean, signedIn = false) {
  const session = new Session();
  session.signedIn.set(signedIn);
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([{ path: '**', children: [] }]),
      { provide: Session, useValue: session },
      provideLookups({ url: '/api/lookups', loadWhen: () => inject(Session).signedIn(), loadOnStart }),
    ],
  });
  return { session, http: TestBed.inject(HttpTestingController) };
}

describe('provideLookups', () => {
  it('waits for loadWhen, then loads after the next navigation', async () => {
    const { session, http } = setup();
    TestBed.runInInjectionContext(() => injectLookups());
    http.expectNone('/api/lookups');

    session.signedIn.set(true);
    await TestBed.inject(Router).navigateByUrl('/home');
    http.expectOne('/api/lookups').flush({ eTag: '"1"', sets: [] });
    http.verify();
  });

  it('loads at start-up when allowed', () => {
    const { http } = setup(undefined, true);
    http.expectOne('/api/lookups').flush({ eTag: '"1"', sets: [] });
  });

  it('does nothing at start-up when loadOnStart is false', async () => {
    const { http } = setup(false, true);
    TestBed.runInInjectionContext(() => injectLookups());
    await TestBed.inject(Router).navigateByUrl('/home');
    http.expectNone('/api/lookups');
  });
});

describe('provideLookups in route providers', () => {
  it('gives the route its own stores, read from its own options', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const route = createEnvironmentInjector(
      [provideLookups({ url: '/api/admin-lookups', scopedUrl: '/api/admin-scoped', scope: () => 'org-1' })],
      TestBed.inject(EnvironmentInjector),
    );
    const http = TestBed.inject(HttpTestingController);

    const store = runInInjectionContext(route, () => injectLookups());
    const scoped = runInInjectionContext(route, () => injectScopedLookups());
    const loading = store.load();
    http.expectOne('/api/admin-lookups').flush({ eTag: '"1"', sets: [] });
    await loading;

    expect(store.eTag()).toBe('"1"');
    expect(scoped.scope()).toBe('org-1');
    route.destroy();
  });
});
