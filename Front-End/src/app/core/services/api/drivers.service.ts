import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { DriverDto, DriverSuspensionReason, HireDriverRequest } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class DriversService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/drivers`;

  getAll(): Observable<DriverDto[]> {
    return this.http.get<DriverDto[]>(this.baseUrl);
  }

  getById(driverId: string): Observable<DriverDto> {
    return this.http.get<DriverDto>(`${this.baseUrl}/${driverId}`);
  }

  hire(payload: HireDriverRequest): Observable<string> {
    return this.http.post<string>(this.baseUrl, payload);
  }

  updateName(driverId: string, fullName: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${driverId}/name`, { fullName });
  }

  updateLicense(
    driverId: string,
    payload: { licenseNumber: string; expiryDate: string; category: string }
  ): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${driverId}/license`, payload);
  }

  suspend(driverId: string, reason: DriverSuspensionReason): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${driverId}/suspend`, { reason });
  }

  reactivate(driverId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${driverId}/reactivate`, {});
  }

  terminate(driverId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${driverId}/terminate`, {});
  }

  recordRating(driverId: string, rating: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${driverId}/ratings`, { rating });
  }

  assignShift(driverId: string, start: string, end: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${driverId}/shifts`, { start, end });
  }

  clearShift(driverId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${driverId}/shift`);
  }
}
