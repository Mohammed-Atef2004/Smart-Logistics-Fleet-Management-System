import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const toast = inject(ToastService);

  const token = auth.getAccessToken();
  const isAuthEndpoint = req.url.includes('/authentication/login') ||
    req.url.includes('/authentication/register') ||
    req.url.includes('/authentication/verify-2fa-login') ||
    req.url.includes('/authentication/forgot-password') ||
    req.url.includes('/authentication/reset-password');

  const request = token && !isAuthEndpoint
    ? req.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`
        }
      })
    : req;

  return next(request).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401 && !isAuthEndpoint) {
        toast.warning('Session expired', 'Please sign in again to continue.');
        auth.clearSessionAndRedirect();
      }
      return throwError(() => err);
    })
  );
};
