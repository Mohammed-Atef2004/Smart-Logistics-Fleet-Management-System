import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  PaymentDetailsDto,
  PaymentListItemDto,
  ProcessPaymentRequest
} from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class PaymentsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/payments`;

  getHistory(invoiceId?: string, status?: string): Observable<PaymentListItemDto[]> {
    let params = new HttpParams();
    if (invoiceId) params = params.set('invoiceId', invoiceId);
    if (status) params = params.set('status', status);
    return this.http.get<PaymentListItemDto[]>(`${this.baseUrl}/history`, { params });
  }

  getById(id: string): Observable<PaymentDetailsDto> {
    return this.http.get<PaymentDetailsDto>(`${this.baseUrl}/${id}`);
  }

  process(payload: ProcessPaymentRequest): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(`${this.baseUrl}/process`, payload);
  }

  refund(id: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/refund`, {});
  }
}
