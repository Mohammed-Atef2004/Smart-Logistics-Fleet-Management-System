import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  PagedResult,
  RegisterVehicleRequest,
  StronglyTypedId,
  VehicleDetailsDto,
  VehicleListItemDto,
  VehicleStatus,
  extractId
} from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class VehiclesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/vehicles`;

  getPage(
    pageNumber = 1,
    pageSize = 20,
    status = 'All'
  ): Observable<PagedResult<VehicleListItemDto>> {
    let params = new HttpParams()
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));

    if (status && status !== 'All') params = params.set('status', status);

    return this.http.get<PagedResult<VehicleListItemDto>>(this.baseUrl, { params });
  }

  getById(id: string): Observable<VehicleDetailsDto> {
    return this.http.get<VehicleDetailsDto>(`${this.baseUrl}/${id}`);
  }

  register(payload: RegisterVehicleRequest): Observable<string> {
    return this.http.post<StronglyTypedId>(this.baseUrl, payload).pipe(
      map((res) => extractId(res))
    );
  }

  scheduleMaintenance(
    id: string,
    payload: { scheduledDate: string; description: string }
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/maintenance`, payload);
  }

  rescheduleMaintenance(id: string, scheduleId: string, newDate: string): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/maintenance/${scheduleId}`, { newDate });
  }

  completeMaintenance(id: string, scheduleId: string, remarks?: string | null): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/maintenance/${scheduleId}/complete`, {
      remarks: remarks || null
    });
  }

  recordFuel(id: string, liters: number, odometerReading: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/fuel`, { liters, odometerReading });
  }

  updateStatus(id: string, newStatus: VehicleStatus): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/status`, { newStatus });
  }

  retire(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/retire`, {});
  }
}
