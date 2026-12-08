import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { WarehouseListItem, extractId } from '../../core/models/api.models';
import { WarehousesService } from '../../core/services/api/warehouses.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { TableSkeletonComponent } from '../../shared/components/table-skeleton.component';
import { ModalDirective } from '../../shared/directives/modal.directive';

@Component({
  selector: 'app-warehouses-list',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    AppIconComponent,
    PaginationComponent,
    StatusBadgeComponent,
    TableSkeletonComponent,
    ModalDirective
  ],
  template: `
    <div class="page-header">
      <div>
        <h1>Warehouses</h1>
        <p>Manage fulfillment facilities, storage locations, slot capacities, and inventory assignments.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">
          <app-icon name="refresh" [size]="15" /> Refresh
        </button>
        <button type="button" class="btn btn-primary" (click)="showCreate.set(true)">
          <app-icon name="plus" [size]="15" /> New Warehouse
        </button>
      </div>
    </div>

    @if (errorMsg()) {
      <div class="alert alert-danger">{{ errorMsg() }}</div>
    }

    <div class="card">
      <div class="toolbar">
        <div class="filter-pills">
          <button
            type="button"
            class="filter-pill"
            [class.active]="activeOnly()"
            (click)="setActiveOnly(true)"
          >
            Active Only
          </button>
          <button
            type="button"
            class="filter-pill"
            [class.active]="!activeOnly()"
            (click)="setActiveOnly(false)"
          >
            Include Inactive
          </button>
        </div>
      </div>

      @if (loading()) {
        <app-table-skeleton [rows]="5" [columns]="6" />
      } @else if (warehouses().length === 0) {
        <div class="empty-state">
          <div class="empty-icon"><app-icon name="warehouse" [size]="22" /></div>
          <h3>No warehouses found</h3>
          <p>Create a warehouse facility to start organizing storage locations.</p>
        </div>
      } @else {
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Warehouse Name</th>
                <th>City</th>
                <th>Country</th>
                <th>Locations</th>
                <th>Status</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (w of warehouses(); track extractId(w.id)) {
                <tr>
                  <td>
                    <a [routerLink]="['/warehouses', extractId(w.id)]">
                      <strong>{{ w.name }}</strong>
                    </a>
                  </td>
                  <td>{{ w.city }}</td>
                  <td>{{ w.country }}</td>
                  <td class="tabular">{{ w.totalLocations }}</td>
                  <td>
                    <app-status-badge [status]="w.isActive ? 'Active' : 'Inactive'" />
                  </td>
                  <td style="text-align:right">
                    <a [routerLink]="['/warehouses', extractId(w.id)]" class="btn btn-sm btn-secondary">
                      Open Facility
                    </a>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <app-pagination
        [page]="page()"
        [pageSize]="pageSize"
        [totalCount]="totalCount()"
        [totalPages]="totalPages()"
        [disabled]="loading()"
        (pageChange)="goToPage($event)"
      />
    </div>

    @if (showCreate()) {
      <div class="modal-backdrop" (click)="showCreate.set(false)">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Create Warehouse"
          (closed)="showCreate.set(false)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Create Warehouse</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="showCreate.set(false)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="createWarehouse()">
            <div class="modal-body form-grid">
              <div class="form-field full">
                <label>Warehouse Name</label>
                <input name="name" required [(ngModel)]="form.name" placeholder="Cairo Central Hub" />
              </div>
              <div class="form-field full">
                <label>Street Address</label>
                <input name="street" required [(ngModel)]="form.street" />
              </div>
              <div class="form-field">
                <label>City</label>
                <input name="city" required [(ngModel)]="form.city" />
              </div>
              <div class="form-field">
                <label>Country</label>
                <input name="country" required [(ngModel)]="form.country" />
              </div>
              <div class="form-field full">
                <label>Zip Code</label>
                <input name="zipCode" required [(ngModel)]="form.zipCode" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="showCreate.set(false)">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="submitting()">Create Warehouse</button>
            </div>
          </form>
        </div>
      </div>
    }
  `
})
export class WarehousesListComponent implements OnInit {
  private readonly api = inject(WarehousesService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly errorMsg = signal('');
  readonly warehouses = signal<WarehouseListItem[]>([]);
  readonly activeOnly = signal(true);
  readonly showCreate = signal(false);
  readonly page = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);
  readonly pageSize = 20;

  readonly extractId = extractId;

  form = { name: '', street: '', city: '', country: '', zipCode: '' };

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.errorMsg.set('');
    this.api.getPage(this.activeOnly(), this.page(), this.pageSize).subscribe({
      next: (result) => {
        this.warehouses.set(result.items);
        this.page.set(result.pageNumber);
        this.totalPages.set(result.totalPages);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMsg.set(parseApiError(err));
      }
    });
  }

  setActiveOnly(activeOnly: boolean): void {
    this.activeOnly.set(activeOnly);
    this.page.set(1);
    this.load();
  }

  goToPage(page: number): void {
    this.page.set(page);
    this.load();
  }

  createWarehouse(): void {
    this.submitting.set(true);
    this.api.create(this.form).subscribe({
      next: (res) => {
        this.submitting.set(false);
        this.showCreate.set(false);
        this.toast.success('Warehouse created');
        this.router.navigate(['/warehouses', res.warehouseId]);
      },
      error: (err) => {
        this.submitting.set(false);
        this.toast.error('Failed to create warehouse', parseApiError(err));
      }
    });
  }
}
