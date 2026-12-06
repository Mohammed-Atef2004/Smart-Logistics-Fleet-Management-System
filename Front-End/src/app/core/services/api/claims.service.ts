import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  ClaimDto,
  ClaimStatus,
  ClaimSummaryDto,
  PagedResult,
  SubmitClaimRequest
} from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class ClaimsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/claims`;

  getPendingPage(pageNumber = 1, pageSize = 20): Observable<PagedResult<ClaimSummaryDto>> {
    const params = new HttpParams()
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));
    return this.http.get<PagedResult<ClaimSummaryDto>>(`${this.baseUrl}/pending`, { params });
  }

  getPending(pageNumber = 1, pageSize = 20): Observable<ClaimSummaryDto[]> {
    return this.getPendingPage(pageNumber, pageSize).pipe(map((page) => page.items));
  }

  getByStatusPage(
    status: ClaimStatus,
    pageNumber = 1,
    pageSize = 20
  ): Observable<PagedResult<ClaimSummaryDto>> {
    const params = new HttpParams()
      .set('status', String(status))
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));
    return this.http.get<PagedResult<ClaimSummaryDto>>(this.baseUrl, { params });
  }

  getByStatus(
    status: ClaimStatus,
    pageNumber = 1,
    pageSize = 20
  ): Observable<ClaimSummaryDto[]> {
    return this.getByStatusPage(status, pageNumber, pageSize).pipe(
      map((page) => page.items)
    );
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
