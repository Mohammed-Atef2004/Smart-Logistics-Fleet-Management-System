import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { WarehouseDetails, WarehouseListItem } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class WarehousesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/warehouses`;

  getAll(activeOnly = true): Observable<WarehouseListItem[]> {
    const params = new HttpParams().set('activeOnly', String(activeOnly));
    return this.http.get<WarehouseListItem[]>(this.baseUrl, { params });
  }

  getById(id: string): Observable<WarehouseDetails> {
    return this.http.get<WarehouseDetails>(`${this.baseUrl}/${id}`);
  }

  create(payload: {
    name: string;
    street: string;
    city: string;
    country: string;
    zipCode: string;
  }): Observable<{ warehouseId: string }> {
    return this.http.post<{ warehouseId: string }>(this.baseUrl, payload);
  }

  addStorageLocation(
    warehouseId: string,
    payload: { name: string; maxSlots: number }
  ): Observable<{ storageLocationId: string }> {
    return this.http.post<{ storageLocationId: string }>(
      `${this.baseUrl}/${warehouseId}/storage-locations`,
      payload
    );
  }

  removeStorageLocation(warehouseId: string, locationId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.baseUrl}/${warehouseId}/storage-locations/${locationId}`
    );
  }

  assignItem(warehouseId: string, locationId: string, itemId: string): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/${warehouseId}/storage-locations/${locationId}/items/${itemId}`,
      {}
    );
  }

  unassignItem(warehouseId: string, locationId: string, itemId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.baseUrl}/${warehouseId}/storage-locations/${locationId}/items/${itemId}`
    );
  }

  updateAddress(
    warehouseId: string,
    payload: { street: string; city: string; country: string; zipCode: string }
  ): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${warehouseId}/address`, payload);
  }

  deactivate(warehouseId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${warehouseId}`);
  }
}
