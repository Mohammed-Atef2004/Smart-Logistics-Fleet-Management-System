import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';
import {
  ClaimSummaryDto,
  DriverDto,
  InventoryItemListDto,
  InvoiceDto,
  PaymentListItemDto,
  ShiftDto,
  ShipmentListDto,
  WarehouseListItem,
  extractId
} from '../../core/models/api.models';
import { ClaimsService } from '../../core/services/api/claims.service';
import { DriversService } from '../../core/services/api/drivers.service';
import { InventoryService } from '../../core/services/api/inventory.service';
import { InvoicesService } from '../../core/services/api/invoices.service';
import { PaymentsService } from '../../core/services/api/payments.service';
import { ShiftsService } from '../../core/services/api/shifts.service';
import { ShipmentsService } from '../../core/services/api/shipments.service';
import { WarehousesService } from '../../core/services/api/warehouses.service';
import { VehiclesService } from '../../core/services/api/vehicles.service';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { TableSkeletonComponent } from '../../shared/components/table-skeleton.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    DatePipe,
    CurrencyPipe,
    AppIconComponent,
    StatusBadgeComponent,
    TableSkeletonComponent
  ],
  template: `
    <div class="page-header">
      <div>
        <h1>Control Tower Overview</h1>
        <p>Live operational pulse across shipments, fleet, drivers, warehouses, and billing.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">
          <app-icon name="refresh" [size]="15" />
          {{ loading() ? 'Refreshing...' : 'Refresh' }}
        </button>
        <a routerLink="/shipments" class="btn btn-primary">
          <app-icon name="plus" [size]="15" />
          Manage Shipments
        </a>
      </div>
    </div>

    <div class="stats-grid">
      <div class="stat-card">
        <div class="stat-top">
          <span>Shipments</span>
          <span class="stat-icon icon-cyan"><app-icon name="package" [size]="17" /></span>
        </div>
        @if (loading()) {
          <div class="skeleton stat-skeleton"></div>
          <div class="skeleton stat-sub-skeleton"></div>
        } @else {
          <div class="stat-value">{{ shipments().length }}</div>
          <div class="stat-sub">
            {{ inTransitCount() }} active in transit · {{ deliveredCount() }} delivered
          </div>
        }
      </div>

      <div class="stat-card">
        <div class="stat-top">
          <span>Drivers &amp; Shifts</span>
          <span class="stat-icon icon-success"><app-icon name="users" [size]="17" /></span>
        </div>
        @if (loading()) {
          <div class="skeleton stat-skeleton"></div>
          <div class="skeleton stat-sub-skeleton"></div>
        } @else {
          <div class="stat-value">{{ activeDriversCount() }} / {{ drivers().length }}</div>
          <div class="stat-sub">
            {{ activeShiftsCount() }} active shifts · {{ trackedVehiclesCount() }} tracked vehicles
          </div>
        }
      </div>

      <div class="stat-card">
        <div class="stat-top">
          <span>Warehouses &amp; Stock</span>
          <span class="stat-icon icon-warning"><app-icon name="warehouse" [size]="17" /></span>
        </div>
        @if (loading()) {
          <div class="skeleton stat-skeleton"></div>
          <div class="skeleton stat-sub-skeleton"></div>
        } @else {
          <div class="stat-value">{{ warehouses().length }} WH</div>
          <div class="stat-sub">
            {{ inventory().length }} SKUs · {{ lowStockCount() }} low/out of stock
          </div>
        }
      </div>

      <div class="stat-card">
        <div class="stat-top">
          <span>Finance &amp; Claims</span>
          <span class="stat-icon icon-danger"><app-icon name="credit-card" [size]="17" /></span>
        </div>
        @if (loading()) {
          <div class="skeleton stat-skeleton"></div>
          <div class="skeleton stat-sub-skeleton"></div>
        } @else {
          <div class="stat-value">{{ totalPaidAmount() | currency }}</div>
          <div class="stat-sub">
            {{ invoices().length }} invoices · {{ pendingClaims().length }} pending claims
          </div>
        }
      </div>
    </div>

    <div class="dash-grid">
      <div class="card">
        <div class="card-header">
          <h2>Recent Shipments</h2>
          <a routerLink="/shipments" class="btn btn-sm btn-secondary">View All</a>
        </div>
        @if (loading() && shipments().length === 0) {
          <app-table-skeleton [rows]="4" [columns]="5" />
        } @else if (shipments().length === 0) {
          <div class="empty-state">
            <div class="empty-icon"><app-icon name="package" [size]="20" /></div>
            <p>No shipments recorded yet.</p>
          </div>
        } @else {
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Tracking #</th>
                  <th>Destination</th>
                  <th>Carrier</th>
                  <th>Status</th>
                  <th>Created</th>
                </tr>
              </thead>
              <tbody>
                @for (s of shipments().slice(0, 6); track s.id) {
                  <tr>
                    <td>
                      <a [routerLink]="['/shipments', s.id]" class="mono">{{ s.trackingNumber }}</a>
                    </td>
                    <td>{{ s.destinationCity }}</td>
                    <td>{{ s.carrierName || 'Unassigned' }}</td>
                    <td><app-status-badge [status]="s.status" /></td>
                    <td class="tabular">{{ s.createdAt | date: 'shortDate' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </div>

      <div class="card">
        <div class="card-header">
          <h2>Pending Insurance Claims</h2>
          <a routerLink="/claims" class="btn btn-sm btn-secondary">Open Queue</a>
        </div>
        @if (loading() && pendingClaims().length === 0) {
          <app-table-skeleton [rows]="4" [columns]="4" />
        } @else if (pendingClaims().length === 0) {
          <div class="empty-state">
            <div class="empty-icon"><app-icon name="shield" [size]="20" /></div>
            <p>No pending claims awaiting review.</p>
          </div>
        } @else {
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Claim #</th>
                  <th>Amount</th>
                  <th>Status</th>
                  <th>Submitted</th>
                </tr>
              </thead>
              <tbody>
                @for (c of pendingClaims().slice(0, 6); track c.id) {
                  <tr>
                    <td>
                      <a [routerLink]="['/claims', c.id]" class="mono">{{ c.claimNumber }}</a>
                    </td>
                    <td class="tabular">{{ c.claimAmount | currency: c.currency }}</td>
                    <td><app-status-badge [status]="c.status" /></td>
                    <td class="tabular">{{ c.submittedAt | date: 'shortDate' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </div>
    </div>

    <div class="dash-grid" style="margin-top: 20px;">
      <div class="card">
        <div class="card-header">
          <h2>Inventory Alerts</h2>
          <a routerLink="/inventory" class="btn btn-sm btn-secondary">Manage Stock</a>
        </div>
        @if (loading() && lowStockItems().length === 0) {
          <app-table-skeleton [rows]="4" [columns]="4" />
        } @else if (lowStockItems().length === 0) {
          <div class="empty-state">
            <div class="empty-icon"><app-icon name="boxes" [size]="20" /></div>
            <p>All inventory items are above reorder thresholds.</p>
          </div>
        } @else {
          <div class="table-wrap">
            <table class="data-table">
              <thead>
                <tr>
                  <th>SKU</th>
                  <th>Product</th>
                  <th>Qty</th>
                  <th>Health</th>
                </tr>
              </thead>
              <tbody>
                @for (item of lowStockItems().slice(0, 6); track item.id) {
                  <tr>
                    <td class="mono">{{ item.sku }}</td>
                    <td>{{ item.productName }}</td>
                    <td class="tabular">{{ item.quantity }}</td>
                    <td>
                      <app-status-badge [status]="item.isOutOfStock ? 'OutOfStock' : 'LowStock'" />
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </div>

      <div class="card">
        <div class="card-header">
          <h2>Quick Launchpad</h2>
        </div>
        <div class="card-body launchpad">
          <a routerLink="/shipments" class="launch-tile">
            <app-icon name="package" [size]="20" />
            <div>
              <strong>Create &amp; Dispatch Shipment</strong>
              <span>Add packages, assign carrier, track route</span>
            </div>
          </a>
          <a routerLink="/drivers" class="launch-tile">
            <app-icon name="users" [size]="20" />
            <div>
              <strong>Driver Roster &amp; Licensing</strong>
              <span>Hire, rate, suspend, or assign shifts</span>
            </div>
          </a>
          <a routerLink="/vehicles" class="launch-tile">
            <app-icon name="truck" [size]="20" />
            <div>
              <strong>Fleet Maintenance &amp; Fuel</strong>
              <span>Register vehicles, log fuel, schedule service</span>
            </div>
          </a>
          <a routerLink="/warehouses" class="launch-tile">
            <app-icon name="warehouse" [size]="20" />
            <div>
              <strong>Warehouses &amp; Storage Slots</strong>
              <span>Manage zones and assign inventory SKUs</span>
            </div>
          </a>
        </div>
      </div>
    </div>
  `,
  styles: [
    `
    .stat-skeleton {
      height: 28px;
      width: 55%;
    }

    .stat-sub-skeleton {
      height: 11px;
      width: 80%;
    }

    .dash-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 20px;

      @media (max-width: 1024px) {
        grid-template-columns: 1fr;
      }
    }

    .launchpad {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 12px;

      @media (max-width: 600px) {
        grid-template-columns: 1fr;
      }
    }

    .launch-tile {
      display: flex;
      align-items: flex-start;
      gap: 12px;
      padding: 14px;
      border-radius: 10px;
      border: 1px solid var(--border-color);
      background: var(--bg-subtle);
      color: var(--text-primary);
      text-decoration: none;
      transition: border-color 0.15s ease, background 0.15s ease;

      &:hover {
        border-color: var(--primary);
        background: var(--primary-soft);
        text-decoration: none;
      }

      strong { display: block; font-size: 13.5px; margin-bottom: 2px; }
      span { display: block; font-size: 12px; color: var(--text-secondary); }
    }
  `]
})
export class DashboardComponent implements OnInit {
  private readonly shipmentsApi = inject(ShipmentsService);
  private readonly driversApi = inject(DriversService);
  private readonly shiftsApi = inject(ShiftsService);
  private readonly warehousesApi = inject(WarehousesService);
  private readonly inventoryApi = inject(InventoryService);
  private readonly invoicesApi = inject(InvoicesService);
  private readonly paymentsApi = inject(PaymentsService);
  private readonly claimsApi = inject(ClaimsService);
  private readonly vehiclesApi = inject(VehiclesService);

  readonly loading = signal(false);
  readonly shipments = signal<ShipmentListDto[]>([]);
  readonly drivers = signal<DriverDto[]>([]);
  readonly shifts = signal<ShiftDto[]>([]);
  readonly warehouses = signal<WarehouseListItem[]>([]);
  readonly inventory = signal<InventoryItemListDto[]>([]);
  readonly invoices = signal<InvoiceDto[]>([]);
  readonly payments = signal<PaymentListItemDto[]>([]);
  readonly pendingClaims = signal<ClaimSummaryDto[]>([]);
  readonly fleetVehiclesCount = signal(0);

  readonly inTransitCount = computed(
    () =>
      this.shipments().filter((s) =>
        ['InTransit', 'AtCustoms', 'OutForDelivery', 'ReadyForPickup'].includes(s.status)
      ).length
  );
  readonly deliveredCount = computed(
    () => this.shipments().filter((s) => s.status === 'Delivered').length
  );
  readonly activeDriversCount = computed(
    () => this.drivers().filter((d) => d.status === 'Active').length
  );
  readonly activeShiftsCount = computed(
    () => this.shifts().filter((s) => s.status === 'Active').length
  );
  readonly trackedVehiclesCount = computed(() => this.fleetVehiclesCount());
  readonly lowStockItems = computed(() =>
    this.inventory().filter((i) => i.needsReorder || i.isOutOfStock)
  );
  readonly lowStockCount = computed(() => this.lowStockItems().length);
  readonly totalPaidAmount = computed(() =>
    this.payments()
      .filter((p) => p.status === 'Processed')
      .reduce((acc, p) => acc + p.amount, 0)
  );

  readonly extractId = extractId;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    forkJoin({
      shipments: this.shipmentsApi.getAll().pipe(catchError(() => of([]))),
      drivers: this.driversApi.getAll().pipe(catchError(() => of([]))),
      shifts: this.shiftsApi.getAll().pipe(catchError(() => of([]))),
      warehouses: this.warehousesApi.getAll(true).pipe(catchError(() => of([]))),
      inventory: this.inventoryApi.getAll(true).pipe(catchError(() => of([]))),
      invoices: this.invoicesApi.getAll().pipe(catchError(() => of([]))),
      payments: this.paymentsApi.getHistory().pipe(catchError(() => of([]))),
      claims: this.claimsApi.getPending().pipe(catchError(() => of([]))),
      vehicles: this.vehiclesApi.getPage(1, 1).pipe(
        catchError(() => of({ totalCount: 0 })),
      )
    }).subscribe((res) => {
      this.shipments.set(res.shipments);
      this.drivers.set(res.drivers);
      this.shifts.set(res.shifts);
      this.warehouses.set(res.warehouses);
      this.inventory.set(res.inventory);
      this.invoices.set(res.invoices);
      this.payments.set(res.payments);
      this.pendingClaims.set(res.claims);
      this.fleetVehiclesCount.set(res.vehicles.totalCount);
      this.loading.set(false);
    });
  }
}
