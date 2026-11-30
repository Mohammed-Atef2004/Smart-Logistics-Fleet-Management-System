import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { UserRole } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/admin/users`;

  changeRole(userId: string, newRole: UserRole): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${userId}/role`, { newRole });
  }

  deactivateUser(userId: string, reason: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${userId}/deactivate`, { reason });
  }

  reactivateUser(userId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${userId}/reactivate`, {});
  }

  deleteUser(userId: string, reason: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${userId}`, { body: { reason } });
  }

  unlockAccount(userId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${userId}/unlock`, {});
  }
}
