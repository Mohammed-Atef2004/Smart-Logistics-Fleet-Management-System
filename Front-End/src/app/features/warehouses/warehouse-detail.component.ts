import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { InventoryItemListDto, WarehouseDetails, extractId } from '../../core/models/api.models';
import { InventoryService } from '../../core/services/api/inventory.service';
import { WarehousesService } from '../../core/services/api/warehouses.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { AppIconComponent } from '../../shared/components/app-icon.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { ModalDirective } from '../../shared/directives/modal.directive';

@Component({
  selector: 'app-warehouse-detail',
  standalone: true,
  imports: [FormsModule, RouterLink, AppIconComponent, StatusBadgeComponent, ModalDirective],
  template: `
    <div class="page-header">
      <div>
        <a routerLink="/warehouses" class="back-link">
          <app-icon name="arrow-left" [size]="15" /> Back to Warehouses
        </a>
        @if (warehouse(); as w) {
          <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">
            <h1>{{ w.name }}</h1>
            <app-status-badge [status]="w.isActive ? 'Active' : 'Inactive'" />
          </div>
          <p>{{ w.street }}, {{ w.city }}, {{ w.country }} {{ w.zipCode }}</p>
        } @else {
          <h1>Warehouse Facility</h1>
          <p class="mono">{{ warehouseId }}</p>
        }
      </div>
      <div class="header-actions">
        <button type="button" class="btn btn-secondary" (click)="showAddLoc.set(true)">
          <app-icon name="plus" [size]="15" /> Add Storage Location
        </button>
        <button type="button" class="btn btn-secondary" (click)="showAddress.set(true)">Update Address</button>
        <button type="button" class="btn btn-danger" (click)="deactivate()">Deactivate</button>
      </div>
    </div>

    @if (errorMsg()) {
      <div class="alert alert-warning">
        <app-icon name="alert" [size]="17" />
        <div>
          <strong>Could not load warehouse details:</strong> {{ errorMsg() }}
          <div style="font-size:12px;margin-top:4px">
            Note: In the backend <code>WarehousesController.GetById</code> accepts strongly-typed
            <code>WarehouseId</code> without a route TypeConverter, which can return 400 on GET.
            Mutations (Add Location, Update Address, Assign Item, Deactivate) bind <code>Guid</code> directly.
          </div>
        </div>
      </div>
    }

    @if (warehouse(); as w) {
      <div class="card">
        <div class="card-header">
          <h2>Storage Locations ({{ w.storageLocations.length }})</h2>
        </div>
        @if (w.storageLocations.length === 0) {
          <div class="empty-state">
            <p>No storage locations configured yet.</p>
          </div>
        } @else {
          <div class="loc-grid">
            @for (loc of w.storageLocations; track extractId(loc.id)) {
              <div class="loc-card">
                <div class="loc-top">
                  <div>
                    <strong>{{ loc.name }}</strong>
                    <div class="mono" style="font-size:11.5px;color:var(--text-muted)">
                      {{ extractId(loc.id) }}
                    </div>
                  </div>
                  <app-status-badge [status]="loc.isActive ? 'Active' : 'Inactive'" />
                </div>

                <div style="margin:12px 0">
                  <div style="display:flex;justify-content:space-between;font-size:12.5px;margin-bottom:4px">
                    <span>Capacity</span>
                    <span class="tabular">{{ loc.usedSlots }} / {{ loc.maxSlots }} slots</span>
                  </div>
                  <div class="progress-track">
                    <div
                      class="progress-fill"
                      [style.width.%]="loc.maxSlots > 0 ? (loc.usedSlots / loc.maxSlots) * 100 : 0"
                    ></div>
                  </div>
                </div>

                <div style="margin-bottom:12px">
                  <div style="font-size:12px;font-weight:600;color:var(--text-muted);margin-bottom:4px">
                    Assigned Items ({{ loc.assignedItemIds.length }})
                  </div>
                  @for (itemId of loc.assignedItemIds; track itemId) {
                    <div class="assigned-chip">
                      <span class="mono">{{ itemId.slice(0, 8) }}...</span>
                      <button
                        type="button"
                        class="btn btn-ghost btn-sm"
                        (click)="unassignItem(extractId(loc.id), itemId)"
                      >
                        Unassign
                      </button>
                    </div>
                  }
                </div>

                <div class="loc-actions">
                  <button
                    type="button"
                    class="btn btn-sm btn-primary"
                    (click)="openAssign(extractId(loc.id))"
                  >
                    Assign Item
                  </button>
                  <button
                    type="button"
                    class="btn btn-sm btn-danger"
                    (click)="removeLocation(extractId(loc.id))"
                  >
                    Remove
                  </button>
                </div>
              </div>
            }
          </div>
        }
      </div>
    }

    @if (showAddLoc()) {
      <div class="modal-backdrop" (click)="showAddLoc.set(false)">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Add Storage Location"
          (closed)="showAddLoc.set(false)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Add Storage Location</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="showAddLoc.set(false)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="addLocation()">
            <div class="modal-body form-grid">
              <div class="form-field">
                <label>Location Name / Code</label>
                <input name="locName" required [(ngModel)]="locForm.name" placeholder="Zone-A-Rack-1" />
              </div>
              <div class="form-field">
                <label>Max Slots</label>
                <input name="maxSlots" type="number" min="1" required [(ngModel)]="locForm.maxSlots" />
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="showAddLoc.set(false)">Cancel</button>
              <button type="submit" class="btn btn-primary">Add Location</button>
            </div>
          </form>
        </div>
      </div>
    }

    @if (showAddress()) {
      <div class="modal-backdrop" (click)="showAddress.set(false)">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Update Warehouse Address"
          (closed)="showAddress.set(false)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Update Warehouse Address</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="showAddress.set(false)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="updateAddress()">
            <div class="modal-body form-grid">
              <div class="form-field full"><label>Street</label><input name="st" required [(ngModel)]="addrForm.street" /></div>
              <div class="form-field"><label>City</label><input name="ct" required [(ngModel)]="addrForm.city" /></div>
              <div class="form-field"><label>Country</label><input name="cn" required [(ngModel)]="addrForm.country" /></div>
              <div class="form-field full"><label>Zip Code</label><input name="zp" required [(ngModel)]="addrForm.zipCode" /></div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="showAddress.set(false)">Cancel</button>
              <button type="submit" class="btn btn-primary">Save Address</button>
            </div>
          </form>
        </div>
      </div>
    }

    @if (assignLocationId()) {
      <div class="modal-backdrop" (click)="assignLocationId.set(null)">
        <div
          class="modal-panel"
          appModal
          appModalTitle="Assign Inventory Item to Location"
          (closed)="assignLocationId.set(null)"
          (click)="$event.stopPropagation()"
        >
          <div class="modal-header">
            <h3>Assign Inventory Item to Location</h3>
            <button type="button" class="btn btn-ghost btn-sm" (click)="assignLocationId.set(null)">
              <app-icon name="x" [size]="16" />
            </button>
          </div>
          <form (ngSubmit)="assignItem()">
            <div class="modal-body">
              <div class="form-field">
                <label>Inventory Item</label>
                <select name="itemId" required [(ngModel)]="selectedItemId">
                  <option value="" disabled>Select inventory item...</option>
                  @for (i of inventoryItems(); track i.id) {
                    <option [value]="i.id">{{ i.sku }} — {{ i.productName }} (Qty: {{ i.quantity }})</option>
                  }
                </select>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="assignLocationId.set(null)">Cancel</button>
              <button type="submit" class="btn btn-primary">Assign</button>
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
    .loc-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: 16px;
      padding: 20px;
    }
    .loc-card {
      border: 1px solid var(--border-color);
      border-radius: 12px;
      padding: 16px;
      background: var(--bg-subtle);
    }
    .loc-top {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 8px;
    }
    .assigned-chip {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 4px 8px;
      background: var(--bg-surface);
      border: 1px solid var(--border-color);
      border-radius: 6px;
      margin-bottom: 4px;
      font-size: 12.5px;
    }
    .loc-actions {
      display: flex;
      gap: 8px;
      justify-content: flex-end;
    }
  `]
})
export class WarehouseDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(WarehousesService);
  private readonly inventoryApi = inject(InventoryService);
  private readonly toast = inject(ToastService);

  readonly warehouse = signal<WarehouseDetails | null>(null);
  readonly inventoryItems = signal<InventoryItemListDto[]>([]);
  readonly errorMsg = signal('');
  readonly showAddLoc = signal(false);
  readonly showAddress = signal(false);
  readonly assignLocationId = signal<string | null>(null);

  readonly extractId = extractId;

  warehouseId = '';
  locForm = { name: '', maxSlots: 20 };
  addrForm = { street: '', city: '', country: '', zipCode: '' };
  selectedItemId = '';

  ngOnInit(): void {
    this.route.paramMap.subscribe((p) => {
      this.warehouseId = p.get('id') ?? '';
      if (this.warehouseId) this.load();
    });
    this.inventoryApi.getAll(true).subscribe({
      next: (items) => this.inventoryItems.set(items),
      error: () => {}
    });
  }

  load(): void {
    this.errorMsg.set('');
    this.api.getById(this.warehouseId).subscribe({
      next: (w) => {
        this.warehouse.set(w);
        this.addrForm = {
          street: w.street,
          city: w.city,
          country: w.country,
          zipCode: w.zipCode
        };
      },
      error: (err) => this.errorMsg.set(parseApiError(err))
    });
  }

  addLocation(): void {
    this.api.addStorageLocation(this.warehouseId, this.locForm).subscribe({
      next: () => {
        this.showAddLoc.set(false);
        this.locForm = { name: '', maxSlots: 20 };
        this.toast.success('Storage location added');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  removeLocation(locationId: string): void {
    this.api.removeStorageLocation(this.warehouseId, locationId).subscribe({
      next: () => {
        this.toast.info('Location removed');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  openAssign(locationId: string): void {
    this.selectedItemId = '';
    this.assignLocationId.set(locationId);
  }

  assignItem(): void {
    const locId = this.assignLocationId();
    if (!locId || !this.selectedItemId) return;
    this.api.assignItem(this.warehouseId, locId, this.selectedItemId).subscribe({
      next: () => {
        this.assignLocationId.set(null);
        this.toast.success('Item assigned to location');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  unassignItem(locationId: string, itemId: string): void {
    this.api.unassignItem(this.warehouseId, locationId, itemId).subscribe({
      next: () => {
        this.toast.info('Item unassigned');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  updateAddress(): void {
    this.api.updateAddress(this.warehouseId, this.addrForm).subscribe({
      next: () => {
        this.showAddress.set(false);
        this.toast.success('Address updated');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  deactivate(): void {
    if (!confirm('Deactivate this warehouse?')) return;
    this.api.deactivate(this.warehouseId).subscribe({
      next: () => {
        this.toast.info('Warehouse deactivated');
        this.load();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }
}
