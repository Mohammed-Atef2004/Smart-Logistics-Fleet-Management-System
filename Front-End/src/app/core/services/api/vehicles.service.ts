import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  RegisterVehicleRequest,
  StronglyTypedId,
  VehicleDetailsDto,
  VehicleStatus,
  extractId
} from '../../models/api.models';
import { RecentRegistryService } from '../recent-registry.service';

@Injectable({ providedIn: 'root' })
export class VehiclesService {
  private readonly http = inject(HttpClient);
  private readonly registry = inject(RecentRegistryService);
  private readonly baseUrl = `${environment.apiUrl}/vehicles`;

  getById(id: string): Observable<VehicleDetailsDto> {
    return this.http.get<VehicleDetailsDto>(`${this.baseUrl}/${id}`).pipe(
      tap((v) =>
        this.registry.upsertVehicle({
          id: v.id,
          plateNumber: v.plateNumber,
          model: v.model,
          year: v.year,
          status: v.status,
          addedAt: new Date().toISOString()
        })
      )
    );
  }

  register(payload: RegisterVehicleRequest): Observable<string> {
    return this.http.post<StronglyTypedId>(this.baseUrl, payload).pipe(
      map((res) => extractId(res)),
      tap((id) => {
        if (id) {
          this.registry.upsertVehicle({
            id,
            plateNumber: payload.plateNumber,
            model: payload.model,
            year: payload.year,
            status: 'Available',
            addedAt: new Date().toISOString()
          });
        }
      })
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
