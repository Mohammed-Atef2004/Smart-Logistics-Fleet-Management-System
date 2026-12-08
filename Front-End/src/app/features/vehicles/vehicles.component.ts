import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { VehicleListItemDto } from '../../core/models/api.models';
import { VehiclesService } from '../../core/services/api/vehicles.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { TableSkeletonComponent } from '../../shared/components/table-skeleton.component';
import { ModalDirective } from '../../shared/directives/modal.directive';

@Component({
  selector: 'app-vehicles',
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
        <h1>Fleet Vehicles</h1>
        <p>Browse the registered fleet, open a vehicle to manage maintenance, fuel logs and status.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">
          <app-icon name="refresh" [size]="15" /> Refresh
        </button>
        <button type="button" class="btn btn-primary" (click)="showRegister.set(true)">
          <app-icon name="plus" [size]="15" /> Register Vehicle
        </button>
      </div>
    </div>

    @if (errorMsg()) {
      <div class="alert alert-danger">{{ errorMsg() }}</div>
    }

    <div class="card">
      <div class="toolbar">
        <div class="filter-pills">
          @for (status of statuses; track status) {
            <button
              type="button"
              class="filter-pill"
              [class.active]="statusFilter() === status"
              (click)="setStatus(status)"
            >
              {{ status }}
            </button>
          }
        </div>
      </div>

      @if (loading()) {
        <app-table-skeleton [rows]="6" [columns]="6" />
      } @else if (vehicles().length === 0) {
        <div class="empty-state">
          <div class="empty-icon"><app-icon name="truck" [size]="22" /></div>
          <h3>No vehicles found</h3>
          <p>Register a vehicle or change the status filter.</p>
        </div>
      } @else {
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Plate Number</th>
                <th>Model</th>
                <th>Year</th>
                <th>Engine</th>
                <th>Status</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (v of vehicles(); track v.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/vehicles', v.id]" class="mono">
                      <strong>{{ v.plateNumber }}</strong>
                    </a>
                  </td>
                  <td>{{ v.model }}</td>
                  <td class="tabular">{{ v.year }}</td>
                  <td>{{ v.engineType }}</td>
                  <td><app-status-badge [status]="v.status" /></td>
                  <td style="text-align:right">
                    <a [routerLink]="['/vehicles', v.id]" class="btn btn-sm btn-secondary">Manage</a>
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

    @if (showRegister()) {
      <div class="modal-backdrop" (click)="showRegister.set(false)">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Register New Vehicle"
          (closed)="showRegister.set(false)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Register New Vehicle</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="showRegister.set(false)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="registerVehicle()">
            <div class="modal-body form-grid">
              <div class="form-field">
                <label>Plate Number</label>
                <input name="plate" required [(ngModel)]="form.plateNumber" placeholder="ABC-1234" class="mono" />
              </div>
              <div class="form-field">
                <label>Model</label>
                <input name="model" required [(ngModel)]="form.model" placeholder="Volvo FH16" />
              </div>
              <div class="form-field">
                <label>Year</label>
                <input name="year" type="number" required [(ngModel)]="form.year" />
              </div>
              <div class="form-field">
                <label>Engine Type</label>
                <select name="engineType" [(ngModel)]="form.engineType">
                  <option value="Diesel">Diesel</option>
                  <option value="Petrol">Petrol</option>
                  <option value="Electric">Electric</option>
                  <option value="Hybrid">Hybrid</option>
                </select>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="showRegister.set(false)">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="submitting()">
                {{ submitting() ? 'Registering...' : 'Register Vehicle' }}
              </button>
            </div>
          </form>
        </div>
      </div>
    }
  `
})
export class VehiclesComponent implements OnInit {
  private readonly api = inject(VehiclesService);
  private readonly toast = inject(ToastService);

  readonly statuses = ['All', 'Available', 'InUse', 'InMaintenance', 'Retired'];
  readonly pageSize = 20;

  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly showRegister = signal(false);
  readonly errorMsg = signal('');
  readonly vehicles = signal<VehicleListItemDto[]>([]);
  readonly statusFilter = signal('All');
  readonly page = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);

  form = {
    plateNumber: '',
    model: '',
    year: new Date().getFullYear(),
    engineType: 'Diesel'
  };

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.errorMsg.set('');
    this.api.getPage(this.page(), this.pageSize, this.statusFilter()).subscribe({
      next: (result) => {
        this.vehicles.set(result.items);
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

  setStatus(status: string): void {
    if (this.statusFilter() === status) return;
    this.statusFilter.set(status);
    this.page.set(1);
    this.load();
  }

  goToPage(page: number): void {
    this.page.set(page);
    this.load();
  }

  registerVehicle(): void {
    this.submitting.set(true);
    this.api.register(this.form).subscribe({
      next: () => {
        this.submitting.set(false);
        this.showRegister.set(false);
        this.toast.success('Vehicle registered', `Plate ${this.form.plateNumber}`);
        this.form = {
          plateNumber: '',
          model: '',
          year: new Date().getFullYear(),
          engineType: 'Diesel'
        };
        this.page.set(1);
        this.load();
      },
      error: (err) => {
        this.submitting.set(false);
        this.toast.error('Registration failed', parseApiError(err));
      }
    });
  }
}
