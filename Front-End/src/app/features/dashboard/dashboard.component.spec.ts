import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { ClaimsService } from '../../core/services/api/claims.service';
import { DriversService } from '../../core/services/api/drivers.service';
import { InventoryService } from '../../core/services/api/inventory.service';
import { InvoicesService } from '../../core/services/api/invoices.service';
import { PaymentsService } from '../../core/services/api/payments.service';
import { ShiftsService } from '../../core/services/api/shifts.service';
import { ShipmentsService } from '../../core/services/api/shipments.service';
import { VehiclesService } from '../../core/services/api/vehicles.service';
import { WarehousesService } from '../../core/services/api/warehouses.service';
import { DashboardComponent } from './dashboard.component';

describe('DashboardComponent', () => {
  const getVehiclesPage = vi.fn();

  beforeEach(async () => {
    getVehiclesPage.mockReset();
    getVehiclesPage.mockReturnValue(
      of({
        items: [],
        pageNumber: 1,
        pageSize: 1,
        totalCount: 7,
        totalPages: 7,
        hasPreviousPage: false,
        hasNextPage: true
      })
    );

    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [
        provideRouter([]),
        { provide: ShipmentsService, useValue: { getAll: () => of([]) } },
        { provide: DriversService, useValue: { getAll: () => of([]) } },
        { provide: ShiftsService, useValue: { getAll: () => of([]) } },
        { provide: WarehousesService, useValue: { getAll: () => of([]) } },
        { provide: InventoryService, useValue: { getAll: () => of([]) } },
        { provide: InvoicesService, useValue: { getAll: () => of([]) } },
        { provide: PaymentsService, useValue: { getHistory: () => of([]) } },
        { provide: ClaimsService, useValue: { getPending: () => of([]) } },
        { provide: VehiclesService, useValue: { getPage: getVehiclesPage } }
      ]
    }).compileComponents();
  });

  it('shows the fleet count returned by the vehicles endpoint', () => {
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();

    expect(getVehiclesPage).toHaveBeenCalledWith(1, 1);
    expect(fixture.componentInstance.fleetVehiclesCount()).toBe(7);
    expect(fixture.componentInstance.loading()).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('7 tracked vehicles');
  });

  it('degrades to zero vehicles when the fleet endpoint fails', () => {
    getVehiclesPage.mockReturnValue(throwError(() => new Error('fleet endpoint down')));

    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.fleetVehiclesCount()).toBe(0);
    expect(fixture.componentInstance.loading()).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('0 tracked vehicles');
  });
});
