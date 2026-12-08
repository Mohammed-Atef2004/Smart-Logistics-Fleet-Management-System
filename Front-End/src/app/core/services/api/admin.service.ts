import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { AdminUserDto, PagedResult, UserRole } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/admin/users`;

  getPage(
    pageNumber = 1,
    pageSize = 20,
    search = '',
    role = 'All',
    status = 'All'
  ): Observable<PagedResult<AdminUserDto>> {
    let params = new HttpParams()
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));

    if (search.trim()) params = params.set('search', search.trim());
    if (role && role !== 'All') params = params.set('role', role);
    if (status && status !== 'All') params = params.set('status', status);

    return this.http.get<PagedResult<AdminUserDto>>(this.baseUrl, { params });
  }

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
