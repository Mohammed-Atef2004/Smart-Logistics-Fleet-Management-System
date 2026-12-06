import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  AddPackageRequest,
  CreateShipmentRequest,
  PackageDto,
  PagedResult,
  RoutePointType,
  ShipmentDetailsDto,
  ShipmentListDto,
  ShipmentStatus
} from '../../models/api.models';

@Injectable({ providedIn: 'root' })
export class ShipmentsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/shipments`;

  /** Full page, including the metadata the pager renders. */
  getPage(
    status?: ShipmentStatus | '',
    pageNumber = 1,
    pageSize = 20
  ): Observable<PagedResult<ShipmentListDto>> {
    let params = new HttpParams()
      .set('pageNumber', String(pageNumber))
      .set('pageSize', String(pageSize));
    if (status !== undefined && status !== '') {
      params = params.set('status', String(status));
    }
    return this.http.get<PagedResult<ShipmentListDto>>(this.baseUrl, { params });
  }

  /** Items only, for callers that do not render paging controls. */
  getAll(
    status?: ShipmentStatus | '',
    pageNumber = 1,
    pageSize = 20
  ): Observable<ShipmentListDto[]> {
    return this.getPage(status, pageNumber, pageSize).pipe(map((page) => page.items));
  }

  getById(shipmentId: string): Observable<ShipmentDetailsDto> {
    return this.http.get<ShipmentDetailsDto>(`${this.baseUrl}/${shipmentId}`);
  }

  getPackages(shipmentId: string): Observable<PackageDto[]> {
    return this.http.get<PackageDto[]>(`${this.baseUrl}/${shipmentId}/packages`);
  }

  create(payload: CreateShipmentRequest): Observable<string> {
    return this.http.post<string>(this.baseUrl, payload);
  }

  addPackage(shipmentId: string, payload: AddPackageRequest): Observable<string> {
    return this.http.post<string>(`${this.baseUrl}/${shipmentId}/packages`, payload);
  }

  removePackage(shipmentId: string, packageId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${shipmentId}/packages/${packageId}`);
  }

  assignCarrier(
    shipmentId: string,
    carrierName: string,
    estimatedDeliveryDate?: string | null
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shipmentId}/assign-carrier`, {
      carrierName,
      estimatedDeliveryDate: estimatedDeliveryDate || null
    });
  }

  dispatch(shipmentId: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shipmentId}/dispatch`, {});
  }

  markDelivered(shipmentId: string, deliveredAt: string, receivedBy?: string | null): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shipmentId}/deliver`, {
      deliveredAt,
      receivedBy: receivedBy || null
    });
  }

  markDeliveryFailed(shipmentId: string, reason: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shipmentId}/delivery-failed`, { reason });
  }

  cancel(shipmentId: string, reason: string, cancelledBy: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shipmentId}/cancel`, { reason, cancelledBy });
  }

  updateAddress(
    shipmentId: string,
    payload: {
      street: string;
      city: string;
      state: string;
      zipCode: string;
      country: string;
      apartmentUnit?: string | null;
    }
  ): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${shipmentId}/address`, payload);
  }

  addRoutePoint(
    shipmentId: string,
    payload: {
      location: string;
      description: string;
      arrivedAt: string;
      type: RoutePointType;
    }
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${shipmentId}/route-points`, payload);
  }
}
