import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CreateShiftRequest, PagedResult, ShiftDto, ShiftStatus } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class ShiftsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/shifts`;

  getPage(
    driverId?: string,
    status?: ShiftStatus | '',
    pageNumber = 1,
    pageSize = 20
  ): Observable<PagedResult<ShiftDto>> {
    let params = new HttpParams()
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));
    if (driverId) params = params.set('driverId', driverId);
    if (status !== undefined && status !== '') params = params.set('status', String(status));
    return this.http.get<PagedResult<ShiftDto>>(this.baseUrl, { params });
  }

  getAll(
    driverId?: string,
    status?: ShiftStatus | '',
    pageNumber = 1,
    pageSize = 20
  ): Observable<ShiftDto[]> {
    return this.getPage(driverId, status, pageNumber, pageSize).pipe(
      map((page) => page.items)
    );
  }

  getById(shiftId: string): Observable<ShiftDto> {
    return this.http.get<ShiftDto>(`${this.baseUrl}/${shiftId}`);
  }

  create(payload: CreateShiftRequest): Observable<string> {
    return this.http.post<string>(this.baseUrl, payload);
  }

  start(shiftId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shiftId}/start`, {});
  }

  complete(shiftId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shiftId}/complete`, {});
  }

  abort(shiftId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shiftId}/abort`, {});
  }

  cancel(shiftId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shiftId}/cancel`, {});
  }

  reschedule(shiftId: string, start: string, end: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${shiftId}`, { start, end });
  }
}
