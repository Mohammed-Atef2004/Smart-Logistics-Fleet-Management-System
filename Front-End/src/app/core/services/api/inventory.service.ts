import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  InventoryItemDetailsDto,
  InventoryItemListDto,
  PagedResult
} from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class InventoryService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/inventory`;

  getPage(
    activeOnly = true,
    pageNumber = 1,
    pageSize = 20
  ): Observable<PagedResult<InventoryItemListDto>> {
    const params = new HttpParams()
      .set('activeOnly', String(activeOnly))
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));
    return this.http.get<PagedResult<InventoryItemListDto>>(this.baseUrl, { params });
  }

  getAll(
    activeOnly = true,
    pageNumber = 1,
    pageSize = 20
  ): Observable<InventoryItemListDto[]> {
    return this.getPage(activeOnly, pageNumber, pageSize).pipe(
      map((page) => page.items)
    );
  }

  getById(id: string): Observable<InventoryItemDetailsDto> {
    return this.http.get<InventoryItemDetailsDto>(`${this.baseUrl}/${id}`);
  }

  create(payload: {
    sku: string;
    name: string;
    description?: string | null;
    initialQuantity: number;
    reorderThreshold: number;
    weightValue: number;
    weightUnit: string;
  }): Observable<{ inventoryItemId: string }> {
    return this.http.post<{ inventoryItemId: string }>(this.baseUrl, payload);
  }

  addStock(id: string, units: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/stock/add`, { units });
  }

  removeStock(id: string, units: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/stock/remove`, { units });
  }

  adjustReorderThreshold(id: string, newThreshold: number): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/reorder-threshold`, { newThreshold });
  }

  updateProductInfo(
    id: string,
    payload: { sku: string; name: string; description?: string | null }
  ): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}/product-info`, payload);
  }

  updateWeight(id: string, weightValue: number, weightUnit: string): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${id}/weight`, { weightValue, weightUnit });
  }

  deactivate(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
