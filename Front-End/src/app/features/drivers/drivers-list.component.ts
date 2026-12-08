import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { DriverDto } from '../../core/models/api.models';
import { DriversService } from '../../core/services/api/drivers.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { TableSkeletonComponent } from '../../shared/components/table-skeleton.component';
import { ModalDirective } from '../../shared/directives/modal.directive';

@Component({
  selector: 'app-drivers-list',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    DatePipe,
    DecimalPipe,
    AppIconComponent,
    PaginationComponent,
    StatusBadgeComponent,
    TableSkeletonComponent,
    ModalDirective
  ],
  template: `
    <div class="page-header">
      <div>
        <h1>Drivers</h1>
        <p>Manage driver onboarding, licenses, trip ratings, suspensions, and shift assignments.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">
          <app-icon name="refresh" [size]="15" /> Refresh
        </button>
        <button type="button" class="btn btn-primary" (click)="showHire.set(true)">
          <app-icon name="plus" [size]="15" /> Hire Driver
        </button>
      </div>
    </div>

    @if (errorMsg()) {
      <div class="alert alert-danger">{{ errorMsg() }}</div>
    }

    <div class="card">
      <div class="toolbar">
        <div class="filter-pills">
          @for (s of ['All', 'Active', 'Suspended', 'Terminated']; track s) {
            <button
              type="button"
              class="filter-pill"
              [class.active]="statusFilter() === s"
              (click)="statusFilter.set(s)"
            >
              {{ s }}
            </button>
          }
        </div>
        <div class="search-box">
          <span class="search-icon"><app-icon name="search" [size]="15" /></span>
          <input
            type="text"
            placeholder="Search name or license..."
            [value]="searchTerm()"
            (input)="searchTerm.set($any($event.target).value)"
          />
        </div>
      </div>

      @if (loading()) {
        <app-table-skeleton [rows]="6" [columns]="8" />
      } @else if (filteredDrivers().length === 0) {
        <div class="empty-state">
          <div class="empty-icon"><app-icon name="users" [size]="22" /></div>
          <h3>No drivers match your filter</h3>
          <p>Hire a driver to build your fleet roster.</p>
        </div>
      } @else {
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Full Name</th>
                <th>Status</th>
                <th>Rating</th>
                <th>License #</th>
                <th>Category</th>
                <th>License Expiry</th>
                <th>Current Shift</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (d of filteredDrivers(); track d.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/drivers', d.id]"><strong>{{ d.fullName }}</strong></a>
                  </td>
                  <td><app-status-badge [status]="d.status" /></td>
                  <td class="tabular">{{ d.rating | number: '1.1-2' }} ({{ d.ratingCount }})</td>
                  <td class="mono">{{ d.licenseNumber }}</td>
                  <td>{{ d.licenseCategory }}</td>
                  <td class="tabular">{{ d.licenseExpiryDate | date: 'mediumDate' }}</td>
                  <td class="mono">{{ d.currentShiftId ? d.currentShiftId.slice(0, 8) + '...' : 'None' }}</td>
                  <td style="text-align:right">
                    <a [routerLink]="['/drivers', d.id]" class="btn btn-sm btn-secondary">Manage</a>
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

    @if (showHire()) {
      <div class="modal-backdrop" (click)="showHire.set(false)">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Hire New Driver"
          (closed)="showHire.set(false)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Hire New Driver</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="showHire.set(false)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="hireDriver()">
            <div class="modal-body form-grid">
              <div class="form-field full">
                <label>Full Name</label>
                <input name="fullName" required [(ngModel)]="hireForm.fullName" placeholder="Ahmed Hassan" />
              </div>
              <div class="form-field">
                <label>License Number</label>
                <input name="licenseNumber" required [(ngModel)]="hireForm.licenseNumber" class="mono" />
              </div>
              <div class="form-field">
                <label>License Category</label>
                <input name="category" required [(ngModel)]="hireForm.category" placeholder="Commercial / Heavy" />
              </div>
              <div class="form-field full">
                <label>License Expiry Date</label>
                <input name="expiryDate" type="date" required [(ngModel)]="hireForm.expiryDate" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="showHire.set(false)">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="submitting()">
                {{ submitting() ? 'Hiring...' : 'Hire Driver' }}
              </button>
            </div>
          </form>
        </div>
      </div>
    }
  `
})
export class DriversListComponent implements OnInit {
  private readonly api = inject(DriversService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly errorMsg = signal('');
  readonly drivers = signal<DriverDto[]>([]);
  readonly statusFilter = signal('All');
  readonly searchTerm = signal('');
  readonly showHire = signal(false);
  readonly page = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);
  readonly pageSize = 20;

  hireForm = {
    fullName: '',
    licenseNumber: '',
    expiryDate: '',
    category: 'Commercial'
  };

  readonly filteredDrivers = computed(() => {
    const status = this.statusFilter();
    const q = this.searchTerm().trim().toLowerCase();
    return this.drivers().filter((d) => {
      if (status !== 'All' && d.status !== status) return false;
      if (q && !d.fullName.toLowerCase().includes(q) && !d.licenseNumber.toLowerCase().includes(q)) {
        return false;
      }
      return true;
    });
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.errorMsg.set('');
    this.api.getPage(this.page(), this.pageSize).subscribe({
      next: (result) => {
        this.drivers.set(result.items);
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

  goToPage(page: number): void {
    this.page.set(page);
    this.load();
  }

  hireDriver(): void {
    this.submitting.set(true);
    this.api
      .hire({
        ...this.hireForm,
        expiryDate: new Date(this.hireForm.expiryDate).toISOString()
      })
      .subscribe({
        next: (id) => {
          this.submitting.set(false);
          this.showHire.set(false);
          this.toast.success('Driver hired', `${this.hireForm.fullName} added to roster.`);
          this.router.navigate(['/drivers', id]);
        },
        error: (err) => {
          this.submitting.set(false);
          this.toast.error('Failed to hire driver', parseApiError(err));
        }
      });
  }
}
