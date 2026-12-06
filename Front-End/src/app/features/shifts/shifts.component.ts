import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DriverDto, ShiftDto, ShiftStatus } from '../../core/models/api.models';
import { DriversService } from '../../core/services/api/drivers.service';
import { ShiftsService } from '../../core/services/api/shifts.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { TableSkeletonComponent } from '../../shared/components/table-skeleton.component';
import { ModalDirective } from '../../shared/directives/modal.directive';

@Component({
  selector: 'app-shifts',
  standalone: true,
  imports: [
    FormsModule,
    DatePipe,
    AppIconComponent,
    PaginationComponent,
    StatusBadgeComponent,
    TableSkeletonComponent,
    ModalDirective
  ],
  template: `
    <div class="page-header">
      <div>
        <h1>Driver Shifts</h1>
        <p>Schedule, start, reschedule, complete, abort, or cancel driver shifts.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">
          <app-icon name="refresh" [size]="15" /> Refresh
        </button>
        <button type="button" class="btn btn-primary" (click)="showCreate.set(true)">
          <app-icon name="plus" [size]="15" /> Create Shift
        </button>
      </div>
    </div>

    @if (errorMsg()) {
      <div class="alert alert-danger">{{ errorMsg() }}</div>
    }

    <div class="card">
      <div class="toolbar">
        <div class="filter-pills">
          @for (opt of statusFilters; track opt.label) {
            <button
              type="button"
              class="filter-pill"
              [class.active]="selectedStatus() === opt.value"
              (click)="setStatus(opt.value)"
            >
              {{ opt.label }}
            </button>
          }
        </div>
        <select
          class="driver-filter"
          [ngModel]="selectedDriverId()"
          (ngModelChange)="setDriver($event)"
        >
          <option value="">All Drivers</option>
          @for (d of drivers(); track d.id) {
            <option [value]="d.id">{{ d.fullName }}</option>
          }
        </select>
      </div>

      @if (loading()) {
        <app-table-skeleton [rows]="5" [columns]="6" />
      } @else if (shifts().length === 0) {
        <div class="empty-state">
          <div class="empty-icon"><app-icon name="clock" [size]="22" /></div>
          <h3>No shifts found</h3>
          <p>Create a shift for an active driver to begin tracking.</p>
        </div>
      } @else {
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Shift ID</th>
                <th>Driver</th>
                <th>Planned Window</th>
                <th>Status</th>
                <th>Actual Start / End</th>
                <th style="text-align:right">Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (s of shifts(); track s.id) {
                <tr>
                  <td class="mono">{{ s.id.slice(0, 8) }}...</td>
                  <td>{{ driverName(s.driverId) }}</td>
                  <td class="tabular">
                    {{ s.start | date: 'short' }} → {{ s.end | date: 'short' }}
                  </td>
                  <td><app-status-badge [status]="s.status" /></td>
                  <td class="tabular">
                    {{ s.startedAtUtc ? (s.startedAtUtc | date: 'shortTime') : '—' }} /
                    {{ s.endedAtUtc ? (s.endedAtUtc | date: 'shortTime') : '—' }}
                  </td>
                  <td style="text-align:right">
                    <div class="row-actions">
                      @if (s.status === 'Planned') {
                        <button type="button" class="btn btn-sm btn-primary" (click)="action(s.id, 'start')">Start</button>
                        <button type="button" class="btn btn-sm btn-secondary" (click)="openReschedule(s)">Reschedule</button>
                        <button type="button" class="btn btn-sm btn-danger" (click)="action(s.id, 'cancel')">Cancel</button>
                      }
                      @if (s.status === 'Active') {
                        <button type="button" class="btn btn-sm btn-success" (click)="action(s.id, 'complete')">Complete</button>
                        <button type="button" class="btn btn-sm btn-warning" (click)="action(s.id, 'abort')">Abort</button>
                      }
                    </div>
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
          appModalTitle="Create Shift"
          (closed)="showCreate.set(false)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Create Shift</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="showCreate.set(false)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="createShift()">
            <div class="modal-body form-grid">
              <div class="form-field full">
                <label>Driver</label>
                <select name="driverId" required [(ngModel)]="createForm.driverId">
                  <option value="" disabled>Select a driver</option>
                  @for (d of drivers(); track d.id) {
                    <option [value]="d.id">{{ d.fullName }} ({{ d.status }})</option>
                  }
                </select>
              </div>
              <div class="form-field">
                <label>Start Time</label>
                <input name="start" type="datetime-local" required [(ngModel)]="createForm.start" />
              </div>
              <div class="form-field">
                <label>End Time</label>
                <input name="end" type="datetime-local" required [(ngModel)]="createForm.end" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="showCreate.set(false)">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="submitting()">Create Shift</button>
            </div>
          </form>
        </div>
      </div>
    }

    @if (rescheduleShift()) {
      <div class="modal-backdrop" (click)="rescheduleShift.set(null)">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Reschedule Shift"
          (closed)="rescheduleShift.set(null)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Reschedule Shift</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="rescheduleShift.set(null)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="submitReschedule()">
            <div class="modal-body form-grid">
              <div class="form-field">
                <label>New Start</label>
                <input name="rStart" type="datetime-local" required [(ngModel)]="rescheduleForm.start" />
              </div>
              <div class="form-field">
                <label>New End</label>
                <input name="rEnd" type="datetime-local" required [(ngModel)]="rescheduleForm.end" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="rescheduleShift.set(null)">Cancel</button>
              <button type="submit" class="btn btn-primary" [disabled]="submitting()">Save Window</button>
            </div>
          </form>
        </div>
      </div>
    }
  `,
  styles: [`
    .driver-filter {
      height: 36px;
      padding: 0 10px;
      border: 1px solid var(--border-strong);
      border-radius: var(--radius-sm);
      font-size: 13.5px;
      background: var(--bg-surface);
    }
    .row-actions {
      display: inline-flex;
      gap: 6px;
      justify-content: flex-end;
    }
  `]
})
export class ShiftsComponent implements OnInit {
  private readonly api = inject(ShiftsService);
  private readonly driversApi = inject(DriversService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly errorMsg = signal('');
  readonly shifts = signal<ShiftDto[]>([]);
  readonly drivers = signal<DriverDto[]>([]);
  readonly selectedStatus = signal<ShiftStatus | ''>('');
  readonly selectedDriverId = signal('');
  readonly page = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);
  readonly pageSize = 20;
  readonly showCreate = signal(false);
  readonly rescheduleShift = signal<ShiftDto | null>(null);

  readonly statusFilters: { label: string; value: ShiftStatus | '' }[] = [
    { label: 'All', value: '' },
    { label: 'Planned', value: ShiftStatus.Planned },
    { label: 'Active', value: ShiftStatus.Active },
    { label: 'Completed', value: ShiftStatus.Completed },
    { label: 'Cancelled', value: ShiftStatus.Cancelled },
    { label: 'Aborted', value: ShiftStatus.Aborted }
  ];

  createForm = { driverId: '', start: '', end: '' };
  rescheduleForm = { start: '', end: '' };

  ngOnInit(): void {
    this.driversApi.getAll().subscribe({
      next: (d) => this.drivers.set(d),
      error: () => {}
    });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.errorMsg.set('');
    this.api
      .getPage(
        this.selectedDriverId() || undefined,
        this.selectedStatus(),
        this.page(),
        this.pageSize
      )
      .subscribe({
        next: (result) => {
          this.shifts.set(result.items);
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

  setStatus(status: ShiftStatus | ''): void {
    this.selectedStatus.set(status);
    this.page.set(1);
    this.load();
  }

  setDriver(driverId: string): void {
    this.selectedDriverId.set(driverId);
    this.page.set(1);
    this.load();
  }

  goToPage(page: number): void {
    this.page.set(page);
    this.load();
  }

  driverName(driverId: string): string {
    return this.drivers().find((d) => d.id === driverId)?.fullName ?? driverId.slice(0, 8) + '...';
  }

  createShift(): void {
    this.submitting.set(true);
    this.api
      .create({
        driverId: this.createForm.driverId,
        start: new Date(this.createForm.start).toISOString(),
        end: new Date(this.createForm.end).toISOString()
      })
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.showCreate.set(false);
          this.toast.success('Shift created');
          this.load();
        },
        error: (err) => {
          this.submitting.set(false);
          this.toast.error('Failed to create shift', parseApiError(err));
        }
      });
  }

  action(shiftId: string, type: 'start' | 'complete' | 'abort' | 'cancel'): void {
    this.api[type](shiftId).subscribe({
      next: () => {
        this.toast.success(`Shift ${type}ed`);
        this.load();
      },
      error: (err) => this.toast.error('Action failed', parseApiError(err))
    });
  }

  openReschedule(shift: ShiftDto): void {
    this.rescheduleShift.set(shift);
    this.rescheduleForm = {
      start: shift.start.slice(0, 16),
      end: shift.end.slice(0, 16)
    };
  }

  submitReschedule(): void {
    const s = this.rescheduleShift();
    if (!s) return;
    this.submitting.set(true);
    this.api
      .reschedule(
        s.id,
        new Date(this.rescheduleForm.start).toISOString(),
        new Date(this.rescheduleForm.end).toISOString()
      )
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.rescheduleShift.set(null);
          this.toast.success('Shift rescheduled');
          this.load();
        },
        error: (err) => {
          this.submitting.set(false);
          this.toast.error('Reschedule failed', parseApiError(err));
        }
      });
  }
}
