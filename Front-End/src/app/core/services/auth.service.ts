import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, interval, map, of, shareReplay, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApiResult,
  AuthenticatedSession,
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
  RefreshTokenResponse,
  RegisterRequest,
  ResetPasswordRequest,
  VerifyTwoFactorLoginRequest,
  VerifyTwoFactorLoginResponse
} from '../models/api.models';
import { RecentRegistryService } from './recent-registry.service';

const ACCESS_TOKEN_KEY = 'slfms_access_token';
const REFRESH_TOKEN_KEY = 'slfms_refresh_token';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly registry = inject(RecentRegistryService);
  private readonly baseUrl = `${environment.apiUrl}/authentication`;

  private readonly _token = signal<string | null>(this.readStoredToken());

  // Reactive clock: a token can expire while the app stays open. Without a
  // tick source the `isAuthenticated` computed would keep returning the value
  // it cached at the last token change and guards would never notice.
  private readonly clock = toSignal(
    interval(30_000).pipe(map(() => Date.now())),
    { initialValue: Date.now() }
  );

  private refreshInFlight: Observable<boolean> | null = null;

  readonly session = computed<AuthenticatedSession | null>(() => {
    const token = this._token();
    return token ? this.decodeToken(token) : null;
  });

  readonly isAuthenticated = computed(() => {
    const s = this.session();
    if (!s) return false;
    return s.exp * 1000 > this.clock();
  });

  readonly userRole = computed(() => this.session()?.role ?? '');
  readonly isAdmin = computed(() => ['Admin', 'SuperAdmin'].includes(this.userRole()));
  readonly isDispatcherOrAdmin = computed(() =>
    ['Dispatcher', 'Admin', 'SuperAdmin'].includes(this.userRole())
  );

  getAccessToken(): string | null {
    return this._token();
  }

  getRefreshToken(): string | null {
    try {
      return localStorage.getItem(REFRESH_TOKEN_KEY);
    } catch {
      return null;
    }
  }

  /**
   * Exchanges the stored refresh token for a new access/refresh pair.
   *
   * Concurrent callers share a single in-flight request (single-flight), so a
   * page that fires several API calls at once only rotates the refresh token
   * once — important because the backend invalidates the presented token.
   *
   * Emits `true` when new tokens were stored and `false` for every failure.
   * It never redirects; the interceptor decides what to show the user.
   */
  refreshSession(): Observable<boolean> {
    if (this.refreshInFlight) return this.refreshInFlight;

    const refreshToken = this.getRefreshToken();
    if (!refreshToken) return of(false);

    this.refreshInFlight = this.http
      .post<ApiResult<RefreshTokenResponse>>(`${this.baseUrl}/refresh-token`, { refreshToken })
      .pipe(
        map((res) => {
          if (res.isSuccess && res.value?.token) {
            this.setTokens(res.value.token, res.value.refreshToken);
            return true;
          }
          this.clearSession();
          return false;
        }),
        catchError(() => {
          this.clearSession();
          return of(false);
        }),
        finalize(() => {
          this.refreshInFlight = null;
        }),
        shareReplay({ bufferSize: 1, refCount: false })
      );

    return this.refreshInFlight;
  }

  register(payload: RegisterRequest): Observable<ApiResult<string>> {
    return this.http.post<ApiResult<string>>(`${this.baseUrl}/register`, payload);
  }

  login(payload: LoginRequest): Observable<ApiResult<LoginResponse>> {
    return this.http.post<ApiResult<LoginResponse>>(`${this.baseUrl}/login`, payload).pipe(
      tap((res) => {
        if (res.isSuccess && res.value && !res.value.requiresTwoFactor && res.value.token) {
          this.setTokens(res.value.token, res.value.refreshToken);
        }
      })
    );
  }

  verifyTwoFactorLogin(
    payload: VerifyTwoFactorLoginRequest
  ): Observable<ApiResult<VerifyTwoFactorLoginResponse>> {
    return this.http
      .post<ApiResult<VerifyTwoFactorLoginResponse>>(`${this.baseUrl}/verify-2fa-login`, payload)
      .pipe(
        tap((res) => {
          if (res.isSuccess && res.value?.token) {
            this.setTokens(res.value.token, res.value.refreshToken);
          }
        })
      );
  }

  logout(): Observable<unknown> {
    return this.http.post(`${this.baseUrl}/logout`, {}).pipe(
      tap({
        next: () => this.clearSessionAndRedirect(),
        error: () => this.clearSessionAndRedirect()
      })
    );
  }

  confirmEmail(userId: string, token: string): Observable<string> {
    const params = new HttpParams().set('userId', userId).set('token', token);
    return this.http.get(`${this.baseUrl}/confirm-email`, { params, responseType: 'text' });
  }

  confirmEmailChange(userId: string, newEmail: string, token: string): Observable<string> {
    const params = new HttpParams()
      .set('userId', userId)
      .set('newEmail', newEmail)
      .set('token', token);
    return this.http.get(`${this.baseUrl}/confirm-email-change`, { params, responseType: 'text' });
  }

  forgotPassword(payload: ForgotPasswordRequest): Observable<string> {
    return this.http.post(`${this.baseUrl}/forgot-password`, payload, { responseType: 'text' });
  }

  resetPassword(payload: ResetPasswordRequest): Observable<string> {
    return this.http.post(`${this.baseUrl}/reset-password`, payload, { responseType: 'text' });
  }

  /** Drops the stored credentials without navigating. */
  clearSession(): void {
    try {
      localStorage.removeItem(ACCESS_TOKEN_KEY);
      localStorage.removeItem(REFRESH_TOKEN_KEY);
    } catch {
      // Storage can be unavailable (private mode / blocked cookies); the
      // in-memory signal is still cleared below.
    }
    this._token.set(null);
  }

  clearSessionAndRedirect(): void {
    this.clearSession();
    void this.router.navigate(['/auth/login']);
  }

  private setTokens(token: string, refreshToken?: string | null): void {
    localStorage.setItem(ACCESS_TOKEN_KEY, token);
    if (refreshToken) {
      localStorage.setItem(REFRESH_TOKEN_KEY, refreshToken);
    }
    this._token.set(token);

    const decoded = this.decodeToken(token);
    if (decoded?.userId) {
      this.registry.upsertUser({
        id: decoded.userId,
        label: `${decoded.username} (${decoded.email})`,
        role: decoded.role,
        addedAt: new Date().toISOString()
      });
    }
  }

  private readStoredToken(): string | null {
    try {
      const token = localStorage.getItem(ACCESS_TOKEN_KEY);
      if (!token) return null;
      const decoded = this.decodeToken(token);
      if (!decoded || decoded.exp * 1000 <= Date.now()) {
        localStorage.removeItem(ACCESS_TOKEN_KEY);
        localStorage.removeItem(REFRESH_TOKEN_KEY);
        return null;
      }
      return token;
    } catch {
      return null;
    }
  }

  private decodeToken(token: string): AuthenticatedSession | null {
    try {
      const parts = token.split('.');
      if (parts.length !== 3) return null;
      const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
      const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
      const payload = JSON.parse(atob(padded)) as Record<string, unknown>;

      const roleClaim =
        payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ??
        payload['role'] ??
        'Customer';

      return {
        identityId: String(payload['sub'] ?? ''),
        userId: String(payload['domain_user_id'] ?? ''),
        email: String(payload['email'] ?? ''),
        username: String(payload['username'] ?? ''),
        role: Array.isArray(roleClaim) ? String(roleClaim[0]) : String(roleClaim),
        exp: Number(payload['exp'] ?? 0)
      };
    } catch {
      return null;
    }
  }
}
