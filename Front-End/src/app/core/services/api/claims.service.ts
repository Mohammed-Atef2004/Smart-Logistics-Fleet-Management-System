import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ClaimDto, ClaimStatus, ClaimSummaryDto, SubmitClaimRequest } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class ClaimsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/claims`;

  getPending(): Observable<ClaimSummaryDto[]> {
    return this.http.get<ClaimSummaryDto[]>(`${this.baseUrl}/pending`);
  }

  getByStatus(status: ClaimStatus): Observable<ClaimSummaryDto[]> {
    const params = new HttpParams().set('status', String(status));
    return this.http.get<ClaimSummaryDto[]>(this.baseUrl, { params });
  }

  getById(id: string): Observable<ClaimDto> {
    return this.http.get<ClaimDto>(`${this.baseUrl}/${id}`);
  }

  submit(payload: SubmitClaimRequest): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(`${this.baseUrl}/submit`, payload);
  }

  startReview(id: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/start-review`, {});
  }

  approve(id: string, approvedAmount: number, currency: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/approve`, { approvedAmount, currency });
  }

  reject(id: string, reason: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/reject`, { reason });
  }

  processPayment(id: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/process-payment`, {});
  }
}
