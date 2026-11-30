import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApiResult,
  AuthenticatedSession,
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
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
  readonly session = computed<AuthenticatedSession | null>(() => {
    const token = this._token();
    return token ? this.decodeToken(token) : null;
  });

  readonly isAuthenticated = computed(() => {
    const s = this.session();
    if (!s) return false;
    return s.exp * 1000 > Date.now();
  });

  readonly userRole = computed(() => this.session()?.role ?? '');
  readonly isAdmin = computed(() => ['Admin', 'SuperAdmin'].includes(this.userRole()));
  readonly isDispatcherOrAdmin = computed(() =>
    ['Dispatcher', 'Admin', 'SuperAdmin'].includes(this.userRole())
  );

  getAccessToken(): string | null {
    return this._token();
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

  clearSessionAndRedirect(): void {
    localStorage.removeItem(ACCESS_TOKEN_KEY);
    localStorage.removeItem(REFRESH_TOKEN_KEY);
    this._token.set(null);
    this.router.navigate(['/auth/login']);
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
