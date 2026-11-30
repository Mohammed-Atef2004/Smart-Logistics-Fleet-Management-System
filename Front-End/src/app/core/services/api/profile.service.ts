import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResult, Setup2FAResponse, UserProfile } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class ProfileService {
  private readonly http = inject(HttpClient);
  private readonly profileUrl = `${environment.apiUrl}/profile`;
  private readonly securityUrl = `${environment.apiUrl}/security`;

  getProfile(): Observable<UserProfile> {
    return this.http.get<UserProfile>(this.profileUrl);
  }

  changeName(firstName: string, lastName: string): Observable<void> {
    return this.http.put<void>(`${this.profileUrl}/change-name`, { firstName, lastName });
  }

  changeEmail(
    newEmail: string,
    currentPassword: string,
    twoFactorCode?: string | null
  ): Observable<string> {
    return this.http.post(
      `${this.profileUrl}/change-email`,
      { newEmail, currentPassword, twoFactorCode: twoFactorCode || null },
      { responseType: 'text' }
    );
  }

  changePassword(
    currentPassword: string,
    newPassword: string,
    twoFactorCode?: string | null
  ): Observable<void> {
    return this.http.put<void>(`${this.profileUrl}/change-password`, {
      currentPassword,
      newPassword,
      twoFactorCode: twoFactorCode || null
    });
  }

  setPhoneNumber(
    newPhoneNumber: string,
    currentPassword: string,
    twoFactorCode?: string | null
  ): Observable<void> {
    return this.http.put<void>(`${this.profileUrl}/set-phone-number`, {
      newPhoneNumber,
      currentPassword,
      twoFactorCode: twoFactorCode || null
    });
  }

  setup2FA(): Observable<ApiResult<Setup2FAResponse>> {
    return this.http.get<ApiResult<Setup2FAResponse>>(`${this.securityUrl}/setup-2fa`);
  }

  confirm2FASetup(totpCode: string, newSecret: string): Observable<string> {
    return this.http.post(
      `${this.securityUrl}/confirm-2fa-setup`,
      { totpCode, newSecret },
      { responseType: 'text' }
    );
  }

  disable2FA(password: string, totpCode: string): Observable<void> {
    return this.http.post<void>(`${this.securityUrl}/2fa/disable`, { password, totpCode });
  }
}
