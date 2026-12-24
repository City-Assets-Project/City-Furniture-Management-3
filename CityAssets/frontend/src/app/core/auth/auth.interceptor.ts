import { inject } from '@angular/core';
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { readToken } from './token';

/** Adds the token to our own API calls only, and returns to sign-in when the API says it is no longer valid. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/')) return next(request);
  const auth = inject(AuthService);
  const router = inject(Router);
  const token = readToken();
  return next(token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request).pipe(
    catchError((error: unknown) => {
      // The sign-in page and the route guard handle their own 401. auth.user() makes parallel requests redirect once.
      if (error instanceof HttpErrorResponse && error.status === 401 && !request.url.startsWith('/api/auth/') && auth.user()) {
        auth.logout();
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url, expired: 1 } });
      }
      return throwError(() => error);
    }),
  );
};
