import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, of, switchMap, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';

// Endpoints that must not carry a bearer token. `refresh-token` is included
// so a rejected refresh cannot recurse into another refresh attempt.
const ANONYMOUS_ENDPOINTS = [
  '/authentication/login',
  '/authentication/register',
  '/authentication/verify-2fa-login',
  '/authentication/forgot-password',
  '/authentication/reset-password',
  '/authentication/refresh-token',
  '/health/'
];

function isAnonymous(url: string): boolean {
  return ANONYMOUS_ENDPOINTS.some((endpoint) => url.includes(endpoint));
}

/**
 * Attaches the access token and transparently recovers from an expired one.
 *
 * On a `401` the interceptor tries to rotate the refresh token once and then
 * replays the original request with the new access token. If another request
 * already refreshed while this one was in flight, the newer token is simply
 * used without rotating again. When a refresh is impossible the session is
 * cleared and the user is redirected to the login page.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const toast = inject(ToastService);

  const anonymous = isAnonymous(req.url);
  const token = auth.getAccessToken();
  const request =
    token && !anonymous
      ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : req;

  return next(request).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status !== 401 || anonymous) {
        return throwError(() => err);
      }

      // A concurrent request may already have refreshed the token.
      const current = auth.getAccessToken();
      if (current && current !== token) {
        return next(req.clone({ setHeaders: { Authorization: `Bearer ${current}` } }));
      }

      return auth.refreshSession().pipe(
        catchError(() => of(false)),
        switchMap((refreshed) => {
          const newToken = auth.getAccessToken();
          if (!refreshed || !newToken) {
            toast.warning('Session expired', 'Please sign in again to continue.');
            auth.clearSessionAndRedirect();
            return throwError(() => err);
          }

          return next(req.clone({ setHeaders: { Authorization: `Bearer ${newToken}` } }));
        })
      );
    })
  );
};
