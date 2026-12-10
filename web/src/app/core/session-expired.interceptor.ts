import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

/**
 * When the cookie has expired the API answers 401. Send the user to the login page with a
 * "session expired" message, and bring them back to the same page after they sign in again.
 * Login and /me are left alone: their 401 is a normal answer that the caller handles itself.
 */
export const sessionExpiredInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: unknown) => {
      const isAuthCall = request.url.startsWith('/api/auth/');
      if (error instanceof HttpErrorResponse && error.status === 401 && !isAuthCall) {
        auth.clear();
        void router.navigate(['/login'], { queryParams: { expired: true, returnUrl: router.url } });
      }
      return throwError(() => error);
    }),
  );
};
