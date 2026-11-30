import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { UserRole } from '../../core/models/api.models';
import { AdminService } from '../../core/services/api/admin.service';
import { RecentRegistryService } from '../../core/services/recent-registry.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';

@Component({
  selector: 'app-admin-users',
  standalone: true,
  imports: [FormsModule, DatePipe, AppIconComponent],
  template: `
    <div class="page-header">
      <div>
        <h1>Admin User Management</h1>
        <p>Manage user roles, account lockouts, activation state, and soft deletion.</p>
      </div>
    </div>

    <div class="alert alert-info">
      <app-icon name="alert" [size]="17" />
      <div>
        <strong>Admin Endpoints Scope:</strong> <code>AdminController</code> provides action endpoints
        keyed by <code>userId</code> (<code>role</code>, <code>deactivate</code>, <code>reactivate</code>,
        <code>unlock</code>, <code>delete</code>). Enter any User UUID below or pick a recently seen account.
      </div>
    </div>

    <div class="card" style="margin-bottom: 20px;">
      <div class="card-header"><h2>Target User Selection</h2></div>
      <div class="card-body">
        <div class="form-field">
          <label>Target User ID (UUID)</label>
          <input
            name="targetUserId"
            [(ngModel)]="targetUserId"
            placeholder="Paste User GUID..."
            class="mono"
          />
        </div>
        @if (registry.users().length > 0) {
          <div style="margin-top:12px">
            <span class="kv-label" style="display:block;margin-bottom:6px">Known Session Accounts</span>
            <div style="display:flex;gap:8px;flex-wrap:wrap">
              @for (u of registry.users(); track u.id) {
                <button
                  type="button"
                  class="filter-pill"
                  [class.active]="targetUserId === u.id"
                  (click)="targetUserId = u.id"
                >
                  {{ u.label || u.id }} · {{ u.role }}
                </button>
              }
            </div>
          </div>
        }
      </div>
    </div>

    <div class="admin-grid">
      <div class="card">
        <div class="card-header"><h3>Change User Role</h3></div>
        <form class="card-body" (ngSubmit)="changeRole()">
          <div class="form-field">
            <label>New Role</label>
            <select name="role" [(ngModel)]="newRole">
              <option [ngValue]="0">Customer (0)</option>
              <option [ngValue]="1">Dispatcher (1)</option>
              <option [ngValue]="2">Admin (2)</option>
            </select>
          </div>
          <button type="submit" class="btn btn-primary" style="margin-top:12px" [disabled]="!targetUserId.trim()">
            Update Role
          </button>
        </form>
      </div>

      <div class="card">
        <div class="card-header"><h3>Account Recovery &amp; Reactivation</h3></div>
        <div class="card-body" style="display:flex;gap:10px;flex-wrap:wrap">
          <button type="button" class="btn btn-success" (click)="reactivate()" [disabled]="!targetUserId.trim()">
            Reactivate User
          </button>
          <button type="button" class="btn btn-secondary" (click)="unlock()" [disabled]="!targetUserId.trim()">
            Unlock Account
          </button>
        </div>
      </div>

      <div class="card">
        <div class="card-header"><h3>Deactivate User</h3></div>
        <form class="card-body" (ngSubmit)="deactivate()">
          <div class="form-field">
            <label>Deactivation Reason</label>
            <input name="deactReason" required [(ngModel)]="deactivateReason" placeholder="Policy violation / Leave" />
          </div>
          <button type="submit" class="btn btn-warning" style="margin-top:12px" [disabled]="!targetUserId.trim()">
            Deactivate User
          </button>
        </form>
      </div>

      <div class="card">
        <div class="card-header"><h3>Soft Delete User</h3></div>
        <form class="card-body" (ngSubmit)="deleteUser()">
          <div class="form-field">
            <label>Deletion Reason</label>
            <input name="delReason" required [(ngModel)]="deleteReason" placeholder="Account closure request" />
          </div>
          <button type="submit" class="btn btn-danger" style="margin-top:12px" [disabled]="!targetUserId.trim()">
            Delete User
          </button>
        </form>
      </div>
    </div>

    @if (actionLog().length > 0) {
      <div class="card" style="margin-top:20px">
        <div class="card-header"><h3>Recent Admin Actions</h3></div>
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>Time</th>
                <th>User ID</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              @for (entry of actionLog(); track entry.time) {
                <tr>
                  <td class="tabular">{{ entry.time | date: 'mediumTime' }}</td>
                  <td class="mono">{{ entry.userId }}</td>
                  <td>{{ entry.action }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </div>
    }
  `,
  styles: [`
    .admin-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 20px;

      @media (max-width: 900px) {
        grid-template-columns: 1fr;
      }
    }
  `]
})
export class AdminUsersComponent {
  private readonly api = inject(AdminService);
  readonly registry = inject(RecentRegistryService);
  private readonly toast = inject(ToastService);

  targetUserId = '';
  newRole = UserRole.Dispatcher;
  deactivateReason = '';
  deleteReason = '';
  readonly actionLog = signal<{ time: string; userId: string; action: string }[]>([]);

  changeRole(): void {
    const id = this.targetUserId.trim();
    this.api.changeRole(id, this.newRole).subscribe({
      next: () => this.record(id, `Role changed to ${UserRole[this.newRole]}`),
      error: (err) => this.toast.error('Role update failed', parseApiError(err))
    });
  }

  reactivate(): void {
    const id = this.targetUserId.trim();
    this.api.reactivateUser(id).subscribe({
      next: () => this.record(id, 'Account reactivated'),
      error: (err) => this.toast.error('Reactivate failed', parseApiError(err))
    });
  }

  unlock(): void {
    const id = this.targetUserId.trim();
    this.api.unlockAccount(id).subscribe({
      next: () => this.record(id, 'Account unlocked'),
      error: (err) => this.toast.error('Unlock failed', parseApiError(err))
    });
  }

  deactivate(): void {
    const id = this.targetUserId.trim();
    this.api.deactivateUser(id, this.deactivateReason).subscribe({
      next: () => {
        this.record(id, `Deactivated (${this.deactivateReason})`);
        this.deactivateReason = '';
      },
      error: (err) => this.toast.error('Deactivate failed', parseApiError(err))
    });
  }

  deleteUser(): void {
    const id = this.targetUserId.trim();
    if (!confirm(`Soft-delete user ${id}?`)) return;
    this.api.deleteUser(id, this.deleteReason).subscribe({
      next: () => {
        this.record(id, `Soft deleted (${this.deleteReason})`);
        this.deleteReason = '';
      },
      error: (err) => this.toast.error('Delete failed', parseApiError(err))
    });
  }

  private record(userId: string, action: string): void {
    this.toast.success('Admin Action Executed', action);
    this.registry.upsertUser({ id: userId, addedAt: new Date().toISOString() });
    this.actionLog.update((l) => [{ time: new Date().toISOString(), userId, action }, ...l]);
  }
}
