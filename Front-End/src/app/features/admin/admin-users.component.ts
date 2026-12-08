import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AdminUserDto, UserRole } from '../../core/models/api.models';
import { AdminService } from '../../core/services/api/admin.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { TableSkeletonComponent } from '../../shared/components/table-skeleton.component';
import { ModalDirective } from '../../shared/directives/modal.directive';

@Component({
  selector: 'app-admin-users',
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
        <h1>Admin User Management</h1>
        <p>Search the user directory, change roles, and manage activation, lockouts and soft deletion.</p>
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="load()" [disabled]="loading()">
          <app-icon name="refresh" [size]="15" /> Refresh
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

        <div class="toolbar-right">
          <select
            name="roleFilter"
            [ngModel]="roleFilter()"
            (ngModelChange)="setRoleFilter($event)"
            aria-label="Filter by role"
          >
            @for (role of roles; track role) {
              <option [value]="role">{{ role === 'All' ? 'All roles' : role }}</option>
            }
          </select>

          <div class="search-box">
            <span class="search-icon"><app-icon name="search" [size]="15" /></span>
            <input
              type="text"
              name="search"
              placeholder="Search name, email or username..."
              [(ngModel)]="searchTerm"
              (keyup.enter)="applyFilters()"
            />
          </div>

          <button type="button" class="btn btn-primary btn-sm" (click)="applyFilters()">Search</button>
        </div>
      </div>

      @if (loading()) {
        <app-table-skeleton [rows]="6" [columns]="7" />
      } @else if (users().length === 0) {
        <div class="empty-state">
          <div class="empty-icon"><app-icon name="users" [size]="22" /></div>
          <h3>No users match your filters</h3>
          <p>Try a different search term, role or status.</p>
        </div>
      } @else {
        <div class="table-wrap">
          <table class="data-table">
            <thead>
              <tr>
                <th>User</th>
                <th>Username</th>
                <th>Role</th>
                <th>Status</th>
                <th>Email</th>
                <th>Last Login</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (user of users(); track user.id) {
                <tr>
                  <td>
                    <strong>{{ user.fullName }}</strong>
                    <div class="mono muted">{{ user.email }}</div>
                  </td>
                  <td class="mono">{{ user.username }}</td>
                  <td><span class="role-pill">{{ user.role }}</span></td>
                  <td><app-status-badge [status]="displayStatus(user)" /></td>
                  <td>
                    @if (user.isEmailConfirmed) {
                      <span class="text-success">Confirmed</span>
                    } @else {
                      <span class="text-warning">Unverified</span>
                    }
                  </td>
                  <td class="tabular">{{ user.lastLoginAt ? (user.lastLoginAt | date: 'short') : '—' }}</td>
                  <td style="text-align:right">
                    <button type="button" class="btn btn-sm btn-secondary" (click)="openManage(user)">
                      Manage
                    </button>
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

    @if (selectedUser(); as user) {
      <div class="modal-backdrop" (click)="closeManage()">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Manage User"
          (closed)="closeManage()"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <div>
              <h3>{{ user.fullName }}</h3>
              <p class="modal-subtitle mono">{{ user.email }}</p>
            </div>
            <button type="button" class="btn btn-ghost btn-sm" (click)="closeManage()">
              <app-icon name="x" [size]="16" />
            </button>
          </div>

          <div class="modal-body manage-body">
            <div class="manage-summary">
              <div><span class="kv-label">Username</span><span class="mono">{{ user.username }}</span></div>
              <div><span class="kv-label">Role</span><span class="role-pill">{{ user.role }}</span></div>
              <div><span class="kv-label">Status</span><app-status-badge [status]="displayStatus(user)" /></div>
              <div><span class="kv-label">Registered</span><span class="tabular">{{ user.registeredAt | date: 'mediumDate' }}</span></div>
            </div>

            @if (user.role === 'SuperAdmin') {
              <div class="alert alert-info">
                <app-icon name="alert" [size]="17" />
                <div>System owner account. Its role cannot be changed from the admin API.</div>
              </div>
            } @else {
              <section class="manage-section">
                <label class="kv-label">Change role</label>
                <div class="inline-row">
                  <select name="newRole" [(ngModel)]="selectedRole">
                    @for (role of assignableRoles; track role) {
                      <option [value]="role">{{ role }}</option>
                    }
                  </select>
                  <button
                    type="button"
                    class="btn btn-primary"
                    [disabled]="submitting() || selectedRole === user.role"
                    (click)="applyRole()"
                  >
                    Update Role
                  </button>
                </div>
              </section>
            }

            <section class="manage-section">
              <label class="kv-label">Account recovery</label>
              <div class="inline-row">
                <button type="button" class="btn btn-success" [disabled]="submitting() || user.isActive" (click)="reactivate()">
                  Reactivate
                </button>
                <button type="button" class="btn btn-secondary" [disabled]="submitting()" (click)="unlock()">
                  Unlock Account
                </button>
              </div>
            </section>

            @if (!user.isDeleted) {
              <section class="manage-section">
                <label class="kv-label">Deactivate</label>
                <div class="inline-row">
                  <input name="deactivateReason" [(ngModel)]="deactivateReason" placeholder="Reason (required)" />
                  <button
                    type="button"
                    class="btn btn-warning"
                    [disabled]="submitting() || !deactivateReason.trim() || !user.isActive"
                    (click)="deactivate()"
                  >
                    Deactivate
                  </button>
                </div>
              </section>

              <section class="manage-section">
                <label class="kv-label">Soft delete</label>
                <div class="inline-row">
                  <input name="deleteReason" [(ngModel)]="deleteReason" placeholder="Reason (required)" />
                  <button
                    type="button"
                    class="btn btn-danger"
                    [disabled]="submitting() || !deleteReason.trim()"
                    (click)="deleteUser()"
                  >
                    Delete
                  </button>
                </div>
              </section>
            }
          </div>
        </div>
      </div>
    }
  `,
  styles: [`
    .toolbar-right {
      display: flex;
      align-items: center;
      gap: 8px;
      flex-wrap: wrap;
    }

    .toolbar-right select {
      height: 34px;
      padding: 0 10px;
      border: 1px solid var(--border-color);
      border-radius: var(--radius-sm);
      background: var(--bg-surface);
      color: var(--text-primary);
      font-family: inherit;
      font-size: 13px;
    }

    .muted {
      color: var(--text-muted);
      font-size: 12px;
    }

    .text-success { color: var(--success, #2e7d32); font-weight: 600; }
    .text-warning { color: var(--warning, #b26a00); font-weight: 600; }

    .modal-subtitle {
      margin: 2px 0 0;
      font-size: 12.5px;
      color: var(--text-muted);
    }

    .manage-body {
      display: flex;
      flex-direction: column;
      gap: 18px;
    }

    .manage-summary {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 12px 20px;
      padding-bottom: 16px;
      border-bottom: 1px solid var(--border-color);

      > div {
        display: flex;
        flex-direction: column;
        gap: 4px;
      }
    }

    .manage-section {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }

    .inline-row {
      display: flex;
      gap: 8px;
      flex-wrap: wrap;

      input,
      select {
        flex: 1;
        min-width: 180px;
        height: 34px;
        padding: 0 10px;
        border: 1px solid var(--border-color);
        border-radius: var(--radius-sm);
        background: var(--bg-surface);
        color: var(--text-primary);
        font-family: inherit;
        font-size: 13px;
      }
    }
  `]
})
export class AdminUsersComponent implements OnInit {
  private readonly api = inject(AdminService);
  private readonly toast = inject(ToastService);

  readonly roles = ['All', 'Customer', 'Dispatcher', 'Admin', 'SuperAdmin'];
  readonly assignableRoles = ['Customer', 'Dispatcher', 'Admin'];
  readonly statuses = ['All', 'Active', 'Inactive', 'Deleted'];
  readonly pageSize = 20;

  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly errorMsg = signal('');
  readonly users = signal<AdminUserDto[]>([]);
  readonly page = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);
  readonly roleFilter = signal('All');
  readonly statusFilter = signal('All');
  readonly selectedUser = signal<AdminUserDto | null>(null);

  searchTerm = '';
  selectedRole = 'Customer';
  deactivateReason = '';
  deleteReason = '';

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.errorMsg.set('');
    this.api
      .getPage(this.page(), this.pageSize, this.searchTerm, this.roleFilter(), this.statusFilter())
      .subscribe({
        next: (result) => {
          this.users.set(result.items);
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

  applyFilters(): void {
    this.page.set(1);
    this.load();
  }

  setStatus(status: string): void {
    if (this.statusFilter() === status) return;
    this.statusFilter.set(status);
    this.applyFilters();
  }

  setRoleFilter(role: string): void {
    this.roleFilter.set(role);
    this.applyFilters();
  }

  goToPage(page: number): void {
    this.page.set(page);
    this.load();
  }

  displayStatus(user: AdminUserDto): string {
    if (user.isDeleted) return 'Deleted';
    return user.isActive ? 'Active' : 'Inactive';
  }

  openManage(user: AdminUserDto): void {
    this.selectedUser.set(user);
    this.selectedRole = user.role === 'SuperAdmin' ? 'Customer' : user.role;
    this.deactivateReason = '';
    this.deleteReason = '';
  }

  closeManage(): void {
    this.selectedUser.set(null);
  }

  applyRole(): void {
    const user = this.selectedUser();
    if (!user) return;

    this.submitting.set(true);
    this.api.changeRole(user.id, this.toRole(this.selectedRole)).subscribe({
      next: () => this.afterAction(`Role changed to ${this.selectedRole}`),
      error: (err) => {
        this.submitting.set(false);
        this.toast.error('Role update failed', parseApiError(err));
      }
    });
  }

  reactivate(): void {
    const user = this.selectedUser();
    if (!user) return;

    this.submitting.set(true);
    this.api.reactivateUser(user.id).subscribe({
      next: () => this.afterAction('Account reactivated'),
      error: (err) => {
        this.submitting.set(false);
        this.toast.error('Reactivate failed', parseApiError(err));
      }
    });
  }

  unlock(): void {
    const user = this.selectedUser();
    if (!user) return;

    this.submitting.set(true);
    this.api.unlockAccount(user.id).subscribe({
      next: () => this.afterAction('Account unlocked'),
      error: (err) => {
        this.submitting.set(false);
        this.toast.error('Unlock failed', parseApiError(err));
      }
    });
  }

  deactivate(): void {
    const user = this.selectedUser();
    if (!user || !this.deactivateReason.trim()) return;

    this.submitting.set(true);
    this.api.deactivateUser(user.id, this.deactivateReason.trim()).subscribe({
      next: () => this.afterAction('Account deactivated'),
      error: (err) => {
        this.submitting.set(false);
        this.toast.error('Deactivate failed', parseApiError(err));
      }
    });
  }

  deleteUser(): void {
    const user = this.selectedUser();
    if (!user || !this.deleteReason.trim()) return;
    if (!confirm(`Soft-delete ${user.email}?`)) return;

    this.submitting.set(true);
    this.api.deleteUser(user.id, this.deleteReason.trim()).subscribe({
      next: () => this.afterAction('User soft-deleted'),
      error: (err) => {
        this.submitting.set(false);
        this.toast.error('Delete failed', parseApiError(err));
      }
    });
  }

  private afterAction(message: string): void {
    this.submitting.set(false);
    this.closeManage();
    this.toast.success('Admin action executed', message);
    this.load();
  }

  private toRole(role: string): UserRole {
    return UserRole[role as keyof typeof UserRole] as UserRole;
  }
}
