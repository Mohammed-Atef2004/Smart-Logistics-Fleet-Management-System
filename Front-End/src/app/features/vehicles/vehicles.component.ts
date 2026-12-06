import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { VehiclesService } from '../../core/services/api/vehicles.service';
import { RecentRegistryService } from '../../core/services/recent-registry.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { ModalDirective } from '../../shared/directives/modal.directive';

@Component({
  selector: 'app-vehicles',
  standalone: true,
  imports: [FormsModule, RouterLink, DatePipe, AppIconComponent, StatusBadgeComponent, ModalDirective],
  template: `
    <div class="page-header">
      <div>
        <h1>Fleet Vehicles</h1>
        <p>Register vehicles, look up vehicle telemetry by ID, and manage maintenance &amp; fuel logs.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-primary" (click)="showRegister.set(true)">
          <app-icon name="plus" [size]="15" /> Register Vehicle
        </button>
      </div>
    </div>

    <div class="alert alert-info">
      <app-icon name="alert" [size]="17" />
      <div>
        <strong>Workspace Fleet Registry:</strong> The backend exposes <code>GET /api/vehicles/&#123;id&#125;</code>
        and <code>POST /api/vehicles</code> (no bulk list endpoint yet). Every vehicle you register or look up
        below is automatically tracked in your local fleet directory.
      </div>
    </div>

    <div class="card" style="margin-bottom: 20px;">
      <div class="card-header"><h2>Lookup Vehicle by UUID</h2></div>
      <form class="card-body lookup-row" (ngSubmit)="lookupById()">
        <input
          name="lookupId"
          required
          [(ngModel)]="lookupId"
          placeholder="Enter Vehicle GUID (e.g. 3fa85f64-5717-4562-b3fc-2c963f66afa6)"
          class="mono"
        />
        <button type="submit" class="btn btn-primary" [disabled]="loading()">
          {{ loading() ? 'Searching...' : 'Fetch Vehicle' }}
        </button>
      </form>
    </div>

    <div class="card">
      <div class="card-header">
        <h2>Tracked Vehicles ({{ registry.vehicles().length }})</h2>
      </div>
      @if (registry.vehicles().length === 0) {
        <div class="empty-state">
          <h3>No tracked vehicles yet</h3>
          <p>Register a new vehicle or look up an existing vehicle UUID above.</p>
        </div>
      } @else {
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Plate Number</th>
                <th>Model</th>
                <th>Year</th>
                <th>Status</th>
                <th>Vehicle ID</th>
                <th>Last Viewed</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (v of registry.vehicles(); track v.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/vehicles', v.id]" class="mono">
                      <strong>{{ v.plateNumber || 'Lookup' }}</strong>
                    </a>
                  </td>
                  <td>{{ v.model || '—' }}</td>
                  <td class="tabular">{{ v.year || '—' }}</td>
                  <td><app-status-badge [status]="v.status || 'Unknown'" /></td>
                  <td class="mono">{{ v.id }}</td>
                  <td class="tabular">{{ v.addedAt | date: 'short' }}</td>
                  <td style="text-align:right">
                    <a [routerLink]="['/vehicles', v.id]" class="btn btn-sm btn-secondary">Manage</a>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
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
  `,
  styles: [`
    .lookup-row {
      display: flex;
      gap: 10px;
      flex-wrap: wrap;
      input {
        flex: 1;
        min-width: 240px;
        padding: 8px 12px;
        border: 1px solid var(--border-strong);
        border-radius: var(--radius-sm);
        font-size: 13.5px;
      }
    }
  `]
})
export class VehiclesComponent {
  private readonly api = inject(VehiclesService);
  readonly registry = inject(RecentRegistryService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly showRegister = signal(false);
  lookupId = '';

  form = {
    plateNumber: '',
    model: '',
    year: new Date().getFullYear(),
    engineType: 'Diesel'
  };

  lookupById(): void {
    const id = this.lookupId.trim();
    if (!id) return;
    this.loading.set(true);
    this.api.getById(id).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/vehicles', id]);
      },
      error: (err) => {
        this.loading.set(false);
        this.toast.error('Vehicle not found', parseApiError(err));
      }
    });
  }

  registerVehicle(): void {
    this.submitting.set(true);
    this.api.register(this.form).subscribe({
      next: (id) => {
        this.submitting.set(false);
        this.showRegister.set(false);
        this.toast.success('Vehicle registered', `Plate ${this.form.plateNumber}`);
        if (id) this.router.navigate(['/vehicles', id]);
      },
      error: (err) => {
        this.submitting.set(false);
        this.toast.error('Registration failed', parseApiError(err));
      }
    });
  }
}
