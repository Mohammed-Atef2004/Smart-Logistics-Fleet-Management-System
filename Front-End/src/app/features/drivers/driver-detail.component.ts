import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { DriverDto, DriverSuspensionReason } from '../../core/models/api.models';
import { DriversService } from '../../core/services/api/drivers.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { ModalDirective } from '../../shared/directives/modal.directive';

@Component({
  selector: 'app-driver-detail',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    DatePipe,
    DecimalPipe,
    AppIconComponent,
    StatusBadgeComponent,
    ModalDirective
  ],
  template: `
    <div class="page-header">
      <div>
        <a routerLink="/drivers" class="back-link">
          <app-icon name="arrow-left" [size]="15" /> Back to Drivers
        </a>
        @if (driver(); as d) {
          <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">
            <h1>{{ d.fullName }}</h1>
            <app-status-badge [status]="d.status" />
          </div>
          <p class="mono">Driver ID: {{ d.id }}</p>
        } @else {
          <h1>Driver Profile</h1>
        }
      </div>
      @if (driver(); as d) {
        <div class="header-actions">
          @if (d.status === 'Suspended') {
            <button type="button" class="btn btn-success" (click)="reactivate()">Reactivate</button>
          } @else if (d.status === 'Active') {
            <button type="button" class="btn btn-warning" (click)="showSuspend.set(true)">Suspend</button>
          }
          @if (d.status !== 'Terminated') {
            <button type="button" class="btn btn-danger" (click)="terminate()">Terminate</button>
          }
        </div>
      }
    </div>

    @if (errorMsg()) {
      <div class="alert alert-danger">{{ errorMsg() }}</div>
    }

    @if (driver(); as d) {
      <div class="stats-grid">
        <div class="stat-card">
          <div class="stat-top"><span>Trip Rating</span></div>
          <div class="stat-value">{{ d.rating | number: '1.1-2' }} / 5.0</div>
          <div class="stat-sub">Based on {{ d.ratingCount }} recorded trips</div>
        </div>
        <div class="stat-card">
          <div class="stat-top"><span>License</span></div>
          <div class="stat-value mono" style="font-size:19px">{{ d.licenseNumber }}</div>
          <div class="stat-sub">{{ d.licenseCategory }} · Exp {{ d.licenseExpiryDate | date: 'mediumDate' }}</div>
        </div>
        <div class="stat-card">
          <div class="stat-top"><span>Current Shift</span></div>
          <div class="stat-value mono" style="font-size:15px">{{ d.currentShiftId || 'Unassigned' }}</div>
          <div class="stat-sub">
            @if (d.currentShiftId) {
              <button type="button" class="btn btn-sm btn-secondary" style="margin-top:6px" (click)="clearShift()">
                Clear Shift
              </button>
            }
          </div>
        </div>
      </div>

      <div class="detail-panels">
        <div class="card">
          <div class="card-header"><h3>Update Profile Name</h3></div>
          <form class="card-body" (ngSubmit)="updateName()">
            <div class="form-field">
              <label>Full Name</label>
              <input name="fullName" required [(ngModel)]="nameInput" />
            </div>
            <button type="submit" class="btn btn-primary" style="margin-top:12px">Save Name</button>
          </form>
        </div>

        <div class="card">
          <div class="card-header"><h3>Update License</h3></div>
          <form class="card-body form-grid" (ngSubmit)="updateLicense()">
            <div class="form-field">
              <label>License Number</label>
              <input name="licNo" required [(ngModel)]="licenseForm.licenseNumber" class="mono" />
            </div>
            <div class="form-field">
              <label>Category</label>
              <input name="licCat" required [(ngModel)]="licenseForm.category" />
            </div>
            <div class="form-field full">
              <label>Expiry Date</label>
              <input name="licExp" type="date" required [(ngModel)]="licenseForm.expiryDate" />
            </div>
            <div class="form-field full">
              <button type="submit" class="btn btn-primary">Update License</button>
            </div>
          </form>
        </div>

        <div class="card">
          <div class="card-header"><h3>Record Trip Rating</h3></div>
          <form class="card-body" (ngSubmit)="recordRating()">
            <div class="form-field">
              <label>Rating (1.0 - 5.0)</label>
              <input name="rating" type="number" step="0.1" min="1" max="5" required [(ngModel)]="ratingValue" />
            </div>
            <button type="submit" class="btn btn-primary" style="margin-top:12px">Submit Rating</button>
          </form>
        </div>

        <div class="card">
          <div class="card-header"><h3>Assign Shift to Driver</h3></div>
          <form class="card-body form-grid" (ngSubmit)="assignShift()">
            <div class="form-field">
              <label>Shift Start</label>
              <input name="sStart" type="datetime-local" required [(ngModel)]="shiftForm.start" />
            </div>
            <div class="form-field">
              <label>Shift End</label>
              <input name="sEnd" type="datetime-local" required [(ngModel)]="shiftForm.end" />
            </div>
            <div class="form-field full">
              <button type="submit" class="btn btn-primary">Assign Shift</button>
            </div>
          </form>
        </div>
      </div>
    }

    @if (showSuspend()) {
      <div class="modal-backdrop" (click)="showSuspend.set(false)">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Suspend Driver"
          (closed)="showSuspend.set(false)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Suspend Driver</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="showSuspend.set(false)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="suspend()">
            <div class="modal-body">
              <div class="form-field">
                <label>Suspension Reason</label>
                <select name="reason" [(ngModel)]="suspensionReason">
                  <option [ngValue]="0">LowRating</option>
                  <option [ngValue]="1">Fraud</option>
                  <option [ngValue]="2">LicenseExpired</option>
                  <option [ngValue]="3">AdminAction</option>
                  <option [ngValue]="4">Misconduct</option>
                </select>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="showSuspend.set(false)">Cancel</button>
              <button type="submit" class="btn btn-warning">Suspend Driver</button>
            </div>
          </form>
        </div>
      </div>
    }
  `,
  styles: [`
    .back-link {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-size: 13px;
      margin-bottom: 6px;
    }
    .detail-panels {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 20px;

      @media (max-width: 900px) {
        grid-template-columns: 1fr;
      }
    }
  `]
})
export class DriverDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(DriversService);
  private readonly toast = inject(ToastService);

  readonly driver = signal<DriverDto | null>(null);
  readonly errorMsg = signal('');
  readonly showSuspend = signal(false);

  driverId = '';
  nameInput = '';
  licenseForm = { licenseNumber: '', category: '', expiryDate: '' };
  ratingValue = 5;
  shiftForm = { start: '', end: '' };
  suspensionReason = DriverSuspensionReason.AdminAction;

  ngOnInit(): void {
    this.route.paramMap.subscribe((p) => {
      this.driverId = p.get('id') ?? '';
      if (this.driverId) this.load();
    });
  }

  load(): void {
    this.errorMsg.set('');
    this.api.getById(this.driverId).subscribe({
      next: (d) => {
        this.driver.set(d);
        this.nameInput = d.fullName;
        this.licenseForm = {
          licenseNumber: d.licenseNumber,
          category: d.licenseCategory,
          expiryDate: d.licenseExpiryDate?.slice(0, 10) ?? ''
        };
      },
      error: (err) => this.errorMsg.set(parseApiError(err))
    });
  }

  updateName(): void {
    this.api.updateName(this.driverId, this.nameInput).subscribe({
      next: () => {
        this.toast.success('Name updated');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  updateLicense(): void {
    this.api
      .updateLicense(this.driverId, {
        ...this.licenseForm,
        expiryDate: new Date(this.licenseForm.expiryDate).toISOString()
      })
      .subscribe({
        next: () => {
          this.toast.success('License updated');
          this.load();
        },
        error: (err) => this.toast.error('Failed', parseApiError(err))
      });
  }

  recordRating(): void {
    this.api.recordRating(this.driverId, Number(this.ratingValue)).subscribe({
      next: () => {
        this.toast.success('Rating recorded');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  assignShift(): void {
    this.api
      .assignShift(
        this.driverId,
        new Date(this.shiftForm.start).toISOString(),
        new Date(this.shiftForm.end).toISOString()
      )
      .subscribe({
        next: () => {
          this.toast.success('Shift assigned');
          this.load();
        },
        error: (err) => this.toast.error('Failed', parseApiError(err))
      });
  }

  clearShift(): void {
    this.api.clearShift(this.driverId).subscribe({
      next: () => {
        this.toast.info('Shift cleared');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  suspend(): void {
    this.api.suspend(this.driverId, this.suspensionReason).subscribe({
      next: () => {
        this.showSuspend.set(false);
        this.toast.warning('Driver suspended');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  reactivate(): void {
    this.api.reactivate(this.driverId).subscribe({
      next: () => {
        this.toast.success('Driver reactivated');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  terminate(): void {
    if (!confirm('Terminate this driver permanently?')) return;
    this.api.terminate(this.driverId).subscribe({
      next: () => {
        this.toast.info('Driver terminated');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }
}
