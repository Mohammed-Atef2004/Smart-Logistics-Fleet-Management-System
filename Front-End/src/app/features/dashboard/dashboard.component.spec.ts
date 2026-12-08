import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { DashboardSummaryDto } from '../../core/models/api.models';
import { ClaimsService } from '../../core/services/api/claims.service';
import { DashboardService } from '../../core/services/api/dashboard.service';
import { InventoryService } from '../../core/services/api/inventory.service';
import { ShipmentsService } from '../../core/services/api/shipments.service';
import { DashboardComponent } from './dashboard.component';

function summary(overrides: Partial<DashboardSummaryDto> = {}): DashboardSummaryDto {
  return {
    totalShipments: 0,
    inTransitShipments: 0,
    deliveredShipments: 0,
    totalDrivers: 0,
    activeDrivers: 0,
    activeShifts: 0,
    trackedVehicles: 0,
    totalWarehouses: 0,
    totalInventoryItems: 0,
    lowStockItems: 0,
    totalInvoices: 0,
    pendingClaims: 0,
    totalPaidAmount: 0,
    ...overrides
  };
}

describe('DashboardComponent', () => {
  const getSummary = vi.fn();

  beforeEach(async () => {
    getSummary.mockReset();
    getSummary.mockReturnValue(
      of(
        summary({
          totalShipments: 12,
          inTransitShipments: 4,
          deliveredShipments: 6,
          totalDrivers: 9,
          activeDrivers: 5,
          activeShifts: 3,
          trackedVehicles: 7,
          totalWarehouses: 2,
          totalInventoryItems: 40,
          lowStockItems: 2,
          totalInvoices: 11,
          pendingClaims: 3,
          totalPaidAmount: 2500
        })
      )
    );

    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [
        provideRouter([]),
        { provide: ShipmentsService, useValue: { getAll: () => of([]) } },
        { provide: InventoryService, useValue: { getAll: () => of([]) } },
        { provide: ClaimsService, useValue: { getPending: () => of([]) } },
        { provide: DashboardService, useValue: { getSummary } }
      ]
    }).compileComponents();
  });

  it('renders fleet-wide counters from the dashboard summary endpoint', () => {
    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();

    expect(getSummary).toHaveBeenCalledTimes(1);

    const component = fixture.componentInstance;
    expect(component.summary().totalShipments).toBe(12);
    expect(component.summary().trackedVehicles).toBe(7);
    expect(component.loading()).toBe(false);

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('12');
    expect(text).toContain('5 / 9');
    expect(text).toContain('7 tracked vehicles');
    expect(text).toContain('2 WH');
    expect(text).toContain('11 invoices');
  });

  it('degrades to zero counters when the summary endpoint fails', () => {
    getSummary.mockReturnValue(throwError(() => new Error('summary endpoint down')));

    const fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.summary().trackedVehicles).toBe(0);
    expect(fixture.componentInstance.loading()).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('0 tracked vehicles');
  });
});
