import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { InvoiceDto, PagedResult } from '../../core/models/api.models';
import { InvoicesService } from '../../core/services/api/invoices.service';
import { ToastService } from '../../core/services/toast.service';
import { InvoicesComponent } from './invoices.component';

function invoicePage(items: InvoiceDto[], pageNumber = 1): PagedResult<InvoiceDto> {
  return {
    items,
    pageNumber,
    pageSize: 20,
    totalCount: 42,
    totalPages: 3,
    hasPreviousPage: pageNumber > 1,
    hasNextPage: pageNumber < 3
  };
}

describe('InvoicesComponent', () => {
  const getPage = vi.fn();
  const create = vi.fn();

  beforeEach(async () => {
    getPage.mockReset();
    create.mockReset();
    getPage.mockReturnValue(
      of(invoicePage([{ id: 'inv-1', totalPrice: 120, itemCount: 2, status: 'Draft' }]))
    );

    await TestBed.configureTestingModule({
      imports: [InvoicesComponent],
      providers: [
        provideRouter([]),
        { provide: InvoicesService, useValue: { getPage, create } },
        {
          provide: ToastService,
          useValue: { success: vi.fn(), error: vi.fn(), info: vi.fn() }
        }
      ]
    }).compileComponents();
  });

  it('loads the first page and renders the invoice rows', () => {
    const fixture = TestBed.createComponent(InvoicesComponent);
    fixture.detectChanges();

    expect(getPage).toHaveBeenCalledWith(1, 20);

    const links = fixture.nativeElement.querySelectorAll('tbody a.mono');
    expect(links.length).toBe(1);
    expect(links[0].textContent.trim()).toBe('inv-1');
    expect(fixture.nativeElement.querySelector('.pagination-summary').textContent).toContain(
      'of 42'
    );
  });

  it('renders the invoice total and line item count from the summary endpoint', () => {
    const fixture = TestBed.createComponent(InvoicesComponent);
    fixture.detectChanges();

    const cells = fixture.nativeElement.querySelectorAll('tbody tr:first-child td');
    expect(cells[1].textContent).toContain('120');
    expect(cells[2].textContent.trim()).toBe('2');
  });

  it('re-queries the API when the pager requests another page', () => {
    const fixture = TestBed.createComponent(InvoicesComponent);
    fixture.detectChanges();

    getPage.mockReturnValue(
      of(invoicePage([{ id: 'inv-21', totalPrice: 80, itemCount: 1, status: 'Issued' }], 2))
    );
    fixture.componentInstance.goToPage(2);
    fixture.detectChanges();

    expect(getPage).toHaveBeenLastCalledWith(2, 20);
    expect(fixture.componentInstance.page()).toBe(2);
    expect(fixture.componentInstance.totalPages()).toBe(3);
  });
});
