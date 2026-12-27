import { HttpErrorResponse } from '@angular/common/http';

/** The HTTP status of a failed request, also when an interceptor turned it into a problem-details error. */
export function httpStatus(error: unknown): number | undefined {
  if (error instanceof HttpErrorResponse) {
    return error.status;
  }
  const problem = (error as { problem?: { status?: unknown }; status?: unknown } | null) ?? null;
  const status = problem?.problem?.status ?? problem?.status;
  return typeof status === 'number' ? status : undefined;
}
