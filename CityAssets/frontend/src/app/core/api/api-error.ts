import { HttpErrorResponse } from '@angular/common/http';

/** One readable sentence for any failed request. The API sends ProblemDetails: errors, detail or title. */
export function describeError(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0 || error.status === 504) return 'Cannot reach the server. Check your connection and try again.';
    if (error.status === 401) return 'Your session has expired. Sign in again.';
    if (error.status === 403) return 'Your account does not have permission for this action.';
    if (error.status >= 500) return 'The server could not complete the request. Try again in a moment.';
    const body = error.error;
    if (body?.errors) return Object.values(body.errors).flat().join(' ');
    return body?.detail || (error.status === 404 ? 'This record does not exist any more.' : body?.title) || 'The request was refused.';
  }
  return error instanceof Error ? error.message : 'Something went wrong. Try again.';
}
