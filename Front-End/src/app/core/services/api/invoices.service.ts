import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { InvoiceDto, PagedResult, StronglyTypedId } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class InvoicesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/invoice`;

  getPage(pageNumber = 1, pageSize = 20): Observable<PagedResult<InvoiceDto>> {
    const params = new HttpParams()
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));
    return this.http.get<PagedResult<InvoiceDto>>(this.baseUrl, { params });
  }

  getAll(pageNumber = 1, pageSize = 20): Observable<InvoiceDto[]> {
    return this.getPage(pageNumber, pageSize).pipe(map((page) => page.items));
  }

  getById(invoiceId: string): Observable<InvoiceDto> {
    return this.http.get<InvoiceDto>(`${this.baseUrl}/${invoiceId}`);
  }

  create(): Observable<StronglyTypedId> {
    return this.http.post<StronglyTypedId>(this.baseUrl, {});
  }

  addItem(
    invoiceId: string,
    payload: { description: string; price: number; quantity: number }
  ): Observable<unknown> {
    const headers = new HttpHeaders().set('invoiceId', invoiceId);
    return this.http.post(`${this.baseUrl}/${invoiceId}/add-item`, payload, { headers });
  }

  issue(invoiceId: string): Observable<unknown> {
    return this.http.post(`${this.baseUrl}/${invoiceId}/issue`, {});
  }

  cancel(invoiceId: string): Observable<unknown> {
    return this.http.post(`${this.baseUrl}/${invoiceId}/cancel`, {});
  }
}
