import { Component, Input } from '@angular/core';

/**
 * Placeholder rows shown while a paginated list is loading. Mirrors the
 * padding and density of `.data-table` so the card does not jump when the real
 * rows arrive.
 */
@Component({
  selector: 'app-table-skeleton',
  standalone: true,
  template: `
    <div class="table-skeleton" role="status" aria-live="polite">
      <span class="sr-only">Loading…</span>
      @for (row of rowsArray; track $index) {
        <div class="skeleton-row">
          @for (cell of cellsArray; track $index) {
            <span class="skeleton skeleton-cell" [class.skeleton-cell--wide]="$first"></span>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .table-skeleton {
      padding: 4px 18px 10px;
    }

    .skeleton-row {
      display: flex;
      gap: 24px;
      padding: 15px 0;
      border-bottom: 1px solid var(--border-color);

      &:last-child {
        border-bottom: none;
      }
    }

    .skeleton-cell {
      flex: 1;
      min-width: 36px;
      height: 12px;
    }

    .skeleton-cell--wide {
      flex: 1.8;
    }
  `]
})
export class TableSkeletonComponent {
  /** Number of placeholder rows. */
  @Input() rows = 5;

  /** Number of placeholder cells per row. */
  @Input() columns = 5;

  get rowsArray(): number[] {
    return Array.from({ length: Math.max(this.rows, 0) }, (_, index) => index);
  }

  get cellsArray(): number[] {
    return Array.from({ length: Math.max(this.columns, 0) }, (_, index) => index);
  }
}
