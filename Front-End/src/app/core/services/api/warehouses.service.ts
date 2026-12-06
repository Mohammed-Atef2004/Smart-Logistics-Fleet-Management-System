import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResult, WarehouseDetails, WarehouseListItem } from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class WarehousesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/warehouses`;

  getPage(
    activeOnly = true,
    pageNumber = 1,
    pageSize = 20
  ): Observable<PagedResult<WarehouseListItem>> {
    const params = new HttpParams()
      .set('activeOnly', String(activeOnly))
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));
    return this.http.get<PagedResult<WarehouseListItem>>(this.baseUrl, { params });
  }

  getAll(
    activeOnly = true,
    pageNumber = 1,
    pageSize = 20
  ): Observable<WarehouseListItem[]> {
    return this.getPage(activeOnly, pageNumber, pageSize).pipe(
      map((page) => page.items)
    );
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
