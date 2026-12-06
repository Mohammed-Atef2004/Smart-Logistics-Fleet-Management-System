import { Component, EventEmitter, Input, Output } from '@angular/core';
import { AppIconComponent } from './app-icon.component';

/**
 * Presentational pager for the paginated list endpoints.
 *
 * The parent owns the page state and re-queries on `pageChange`; this
 * component only renders the summary and the numbered controls. It shows a
 * windowed page list (first, last and the pages around the current one) so a
 * large result set cannot overflow the toolbar.
 */
@Component({
  selector: 'app-pagination',
  standalone: true,
  imports: [AppIconComponent],
  template: `
    <nav class="pagination" aria-label="Pagination">
      <p class="pagination-summary">{{ summary }}</p>
      <div class="pagination-controls">
        <button
          type="button"
          class="page-btn"
          [disabled]="disabled || page <= 1"
          (click)="go(page - 1)"
          aria-label="Previous page"
        >
          <app-icon name="chevron-left" [size]="15" />
        </button>

        @for (entry of pages; track $index) {
          @if (entry === gap) {
            <span class="page-gap" aria-hidden="true">…</span>
          } @else {
            <button
              type="button"
              class="page-btn"
              [class.active]="entry === page"
              [disabled]="disabled"
              [attr.aria-current]="entry === page ? 'page' : null"
              (click)="go(entry)"
            >
              {{ entry }}
            </button>
          }
        }

        <button
          type="button"
          class="page-btn"
          [disabled]="disabled || page >= totalPages"
          (click)="go(page + 1)"
          aria-label="Next page"
        >
          <app-icon name="chevron-right" [size]="15" />
        </button>
      </div>
    </nav>
  `,
  styles: [`
    .pagination {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 16px;
      flex-wrap: wrap;
      padding: 14px 18px;
      border-top: 1px solid var(--border-color);
    }

    .pagination-summary {
      margin: 0;
      font-size: 12.5px;
      color: var(--text-muted);
    }

    .pagination-controls {
      display: flex;
      align-items: center;
      gap: 4px;
    }

    .page-btn {
      min-width: 32px;
      height: 32px;
      padding: 0 8px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      border: 1px solid var(--border-color);
      border-radius: 7px;
      background: var(--bg-surface);
      color: var(--text-secondary);
      font-family: inherit;
      font-size: 12.5px;
      font-weight: 600;
      cursor: pointer;
      transition: background 0.14s ease, border-color 0.14s ease, color 0.14s ease;

      &:hover:not(:disabled) {
        background: var(--bg-subtle);
        border-color: var(--border-strong);
      }

      &.active {
        background: var(--primary);
        border-color: var(--primary);
        color: #fff;
      }

      &:disabled {
        opacity: 0.45;
        cursor: not-allowed;
      }
    }

    .page-gap {
      min-width: 24px;
      text-align: center;
      color: var(--text-faint);
      font-size: 12.5px;
    }
  `]
})
export class PaginationComponent {
  /** Marker used for an ellipsis entry in the page window. */
  readonly gap = -1;

  @Input() page = 1;
  @Input() pageSize = 20;
  @Input() totalCount = 0;
  @Input() totalPages = 0;
  @Input() disabled = false;

  @Output() pageChange = new EventEmitter<number>();

  get summary(): string {
    if (this.totalCount <= 0) return 'No results';
    const start = (Math.max(this.page, 1) - 1) * this.pageSize + 1;
    const end = Math.min(this.page * this.pageSize, this.totalCount);
    return `Showing ${start}-${end} of ${this.totalCount}`;
  }

  get pages(): number[] {
    const total = this.totalPages;
    if (total <= 0) return [];
    if (total <= 7) {
      return Array.from({ length: total }, (_, index) => index + 1);
    }

    const current = Math.min(Math.max(this.page, 1), total);
    const start = Math.max(2, current - 1);
    const end = Math.min(total - 1, current + 1);

    const pages: number[] = [1];
    if (start > 2) pages.push(this.gap);
    for (let page = start; page <= end; page++) pages.push(page);
    if (end < total - 1) pages.push(this.gap);
    pages.push(total);

    return pages;
  }

  go(target: number): void {
    if (this.disabled || this.totalPages <= 0) return;
    const next = Math.min(Math.max(target, 1), this.totalPages);
    if (next === this.page) return;
    this.pageChange.emit(next);
  }
}
