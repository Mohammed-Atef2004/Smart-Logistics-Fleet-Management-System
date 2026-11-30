import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CreateShiftRequest, ShiftDto, ShiftStatus } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class ShiftsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/shifts`;

  getAll(driverId?: string, status?: ShiftStatus | ''): Observable<ShiftDto[]> {
    let params = new HttpParams();
    if (driverId) params = params.set('driverId', driverId);
    if (status !== undefined && status !== '') params = params.set('status', String(status));
    return this.http.get<ShiftDto[]>(this.baseUrl, { params });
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
