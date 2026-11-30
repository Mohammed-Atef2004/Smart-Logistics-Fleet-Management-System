import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `<span class="badge" [class]="'badge-' + variant">{{ label }}</span>`
})
export class StatusBadgeComponent {
  @Input() status: string | number | null | undefined = '';

  get label(): string {
    if (this.status === null || this.status === undefined) return 'Unknown';
    return String(this.status);
  }

  get variant(): string {
    const s = this.label.toLowerCase();
    if (
      s === 'active' ||
      s === 'available' ||
      s === 'delivered' ||
      s === 'paid' ||
      s === 'processed' ||
      s === 'completed' ||
      s === 'approved' ||
      s === 'paymentprocessed' ||
      s === 'true'
    ) {
      return 'success';
    }
    if (
      s === 'intransit' ||
      s === 'outfordelivery' ||
      s === 'inuse' ||
      s === 'issued' ||
      s === 'underreview' ||
      s === 'readyforpickup'
    ) {
      return 'info';
    }
    if (
      s === 'pending' ||
      s === 'planned' ||
      s === 'submitted' ||
      s === 'inmaintenance' ||
      s === 'atcustoms' ||
      s === 'created' ||
      s === 'lowstock'
    ) {
      return 'warning';
    }
    if (
      s === 'failed' ||
      s === 'cancelled' ||
      s === 'aborted' ||
      s === 'rejected' ||
      s === 'suspended' ||
      s === 'terminated' ||
      s === 'retired' ||
      s === 'outofstock' ||
      s === 'false'
    ) {
      return 'danger';
    }
    return 'neutral';
  }
}
