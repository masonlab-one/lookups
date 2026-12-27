import { HttpClient, HttpHeaders } from '@angular/common/http';
import type { LookupCatalogue, LookupTransport } from '@masonlab/lookups';
import { firstValueFrom } from 'rxjs';
import { httpStatus } from './http-status';

/**
 * A lookup transport over Angular's `HttpClient`, so the app's interceptors (sign-in, problem details) apply. Returns
 * `null` on `304`, which Angular reports as a failed request.
 */
export function httpClientTransport(http: HttpClient): LookupTransport {
  return async ({ url, eTag }) => {
    try {
      const response = await firstValueFrom(
        http.get<LookupCatalogue>(url, {
          observe: 'response',
          headers: eTag ? new HttpHeaders({ 'If-None-Match': eTag }) : undefined,
        }),
      );
      return response.status === 304 ? null : response.body;
    } catch (error) {
      if (httpStatus(error) === 304) {
        return null;
      }
      throw error;
    }
  };
}
