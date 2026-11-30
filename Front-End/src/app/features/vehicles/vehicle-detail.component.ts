import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { VehicleDetailsDto, VehicleStatus } from '../../core/models/api.models';
import { VehiclesService } from '../../core/services/api/vehicles.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-vehicle-detail',
  standalone: true,
  imports: [FormsModule, RouterLink, DatePipe, AppIconComponent, StatusBadgeComponent],
  template: `
    <div class="page-header">
      <div>
        <a routerLink="/vehicles" class="back-link">
          <app-icon name="arrow-left" [size]="15" /> Back to Fleet
        </a>
        @if (vehicle(); as v) {
          <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">
            <h1 class="mono">{{ v.plateNumber }}</h1>
            <app-status-badge [status]="v.status" />
          </div>
          <p>{{ v.model }} ({{ v.year }}) · ID: <span class="mono">{{ v.id }}</span></p>
        } @else {
          <h1>Vehicle Details</h1>
        }
      </div>
      @if (vehicle(); as v) {
        <div class="header-actions">
          @if (v.status !== 'Retired') {
            <button type="button" class="btn btn-danger" (click)="retire()">Retire Vehicle</button>
          }
        </div>
      }
    </div>

    @if (errorMsg()) {
      <div class="alert alert-danger">{{ errorMsg() }}</div>
    }

    @if (vehicle(); as v) {
      <div class="stats-grid">
        <div class="stat-card">
          <div class="stat-top"><span>Plate Number</span></div>
          <div class="stat-value mono">{{ v.plateNumber }}</div>
          <div class="stat-sub">Model: {{ v.model }} ({{ v.year }})</div>
        </div>
        <div class="stat-card">
          <div class="stat-top"><span>Status</span></div>
          <div class="stat-value"><app-status-badge [status]="v.status" /></div>
          <div class="stat-sub">Enforced by Vehicle aggregate rules</div>
        </div>
        <div class="stat-card">
          <div class="stat-top"><span>Last Maintenance</span></div>
          <div class="stat-value" style="font-size:18px">
            {{ v.lastMaintenanceDate ? (v.lastMaintenanceDate | date: 'mediumDate') : 'Never' }}
          </div>
          <div class="stat-sub">Schedule or complete service below</div>
        </div>
      </div>

      <div class="detail-panels">
        <div class="card">
          <div class="card-header"><h3>Update Operational Status</h3></div>
          <form class="card-body" (ngSubmit)="updateStatus()">
            <div class="form-field">
              <label>New Status</label>
              <select name="newStatus" [(ngModel)]="newStatus">
                <option [ngValue]="1">Available (1)</option>
                <option [ngValue]="7">In Use (7)</option>
                <option [ngValue]="3">In Maintenance (3)</option>
                <option [ngValue]="6">Retired (6)</option>
              </select>
            </div>
            <button type="submit" class="btn btn-primary" style="margin-top:12px">Update Status</button>
          </form>
        </div>

        <div class="card">
          <div class="card-header"><h3>Record Fuel Consumption</h3></div>
          <form class="card-body form-grid" (ngSubmit)="recordFuel()">
            <div class="form-field">
              <label>Liters</label>
              <input name="liters" type="number" step="0.1" required [(ngModel)]="fuelForm.liters" />
            </div>
            <div class="form-field">
              <label>Odometer Reading (km)</label>
              <input name="odo" type="number" step="1" required [(ngModel)]="fuelForm.odometerReading" />
            </div>
            <div class="form-field full">
              <button type="submit" class="btn btn-primary">Log Fuel Entry</button>
            </div>
          </form>
        </div>

        <div class="card">
          <div class="card-header"><h3>Schedule Maintenance</h3></div>
          <form class="card-body form-grid" (ngSubmit)="scheduleMaintenance()">
            <div class="form-field full">
              <label>Scheduled Date</label>
              <input name="schedDate" type="datetime-local" required [(ngModel)]="maintForm.scheduledDate" />
            </div>
            <div class="form-field full">
              <label>Service Description</label>
              <input name="schedDesc" required [(ngModel)]="maintForm.description" placeholder="Oil & brake inspection" />
            </div>
            <div class="form-field full">
              <button type="submit" class="btn btn-primary">Schedule Maintenance</button>
            </div>
          </form>
        </div>

        <div class="card">
          <div class="card-header"><h3>Reschedule / Complete Maintenance</h3></div>
          <div class="card-body">
            <div class="form-field" style="margin-bottom:12px">
              <label>Maintenance Schedule ID (UUID)</label>
              <input name="scheduleId" [(ngModel)]="scheduleActionForm.scheduleId" class="mono" placeholder="Schedule UUID" />
            </div>
            <div class="form-grid">
              <form (ngSubmit)="rescheduleMaintenance()">
                <div class="form-field">
                  <label>New Date</label>
                  <input name="newDate" type="datetime-local" required [(ngModel)]="scheduleActionForm.newDate" />
                </div>
                <button type="submit" class="btn btn-secondary" style="margin-top:8px;width:100%">Reschedule</button>
              </form>
              <form (ngSubmit)="completeMaintenance()">
                <div class="form-field">
                  <label>Completion Remarks</label>
                  <input name="remarks" [(ngModel)]="scheduleActionForm.remarks" placeholder="Optional remarks" />
                </div>
                <button type="submit" class="btn btn-success" style="margin-top:8px;width:100%">Mark Complete</button>
              </form>
            </div>
          </div>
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
export class VehicleDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(VehiclesService);
  private readonly toast = inject(ToastService);

  readonly vehicle = signal<VehicleDetailsDto | null>(null);
  readonly errorMsg = signal('');

  vehicleId = '';
  newStatus = VehicleStatus.Available;
  fuelForm = { liters: 45, odometerReading: 12000 };
  maintForm = { scheduledDate: '', description: '' };
  scheduleActionForm = { scheduleId: '', newDate: '', remarks: '' };

  ngOnInit(): void {
    this.route.paramMap.subscribe((p) => {
      this.vehicleId = p.get('id') ?? '';
      if (this.vehicleId) this.load();
    });
  }

  load(): void {
    this.errorMsg.set('');
    this.api.getById(this.vehicleId).subscribe({
      next: (v) => this.vehicle.set(v),
      error: (err) => this.errorMsg.set(parseApiError(err))
    });
  }

  updateStatus(): void {
    this.api.updateStatus(this.vehicleId, this.newStatus).subscribe({
      next: () => {
        this.toast.success('Status updated');
        this.load();
      },
      error: (err) => this.toast.error('Failed to update status', parseApiError(err))
    });
  }

  recordFuel(): void {
    this.api
      .recordFuel(this.vehicleId, Number(this.fuelForm.liters), Number(this.fuelForm.odometerReading))
      .subscribe({
        next: () => {
          this.toast.success('Fuel logged');
          this.load();
        },
        error: (err) => this.toast.error('Failed to record fuel', parseApiError(err))
      });
  }

  scheduleMaintenance(): void {
    this.api
      .scheduleMaintenance(this.vehicleId, {
        scheduledDate: new Date(this.maintForm.scheduledDate).toISOString(),
        description: this.maintForm.description
      })
      .subscribe({
        next: () => {
          this.toast.success('Maintenance scheduled');
          this.maintForm = { scheduledDate: '', description: '' };
          this.load();
        },
        error: (err) => this.toast.error('Failed to schedule', parseApiError(err))
      });
  }

  rescheduleMaintenance(): void {
    if (!this.scheduleActionForm.scheduleId) return;
    this.api
      .rescheduleMaintenance(
        this.vehicleId,
        this.scheduleActionForm.scheduleId.trim(),
        new Date(this.scheduleActionForm.newDate).toISOString()
      )
      .subscribe({
        next: () => {
          this.toast.success('Maintenance rescheduled');
          this.load();
        },
        error: (err) => this.toast.error('Reschedule failed', parseApiError(err))
      });
  }

  completeMaintenance(): void {
    if (!this.scheduleActionForm.scheduleId) return;
    this.api
      .completeMaintenance(
        this.vehicleId,
        this.scheduleActionForm.scheduleId.trim(),
        this.scheduleActionForm.remarks
      )
      .subscribe({
        next: () => {
          this.toast.success('Maintenance completed');
          this.load();
        },
        error: (err) => this.toast.error('Completion failed', parseApiError(err))
      });
  }

  retire(): void {
    if (!confirm('Retire this vehicle permanently?')) return;
    this.api.retire(this.vehicleId).subscribe({
      next: () => {
        this.toast.info('Vehicle retired');
        this.load();
      },
      error: (err) => this.toast.error('Retire failed', parseApiError(err))
    });
  }
}
