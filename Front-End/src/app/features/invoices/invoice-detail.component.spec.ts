import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { InvoiceDetailsDto } from '../../core/models/api.models';
import { InvoicesService } from '../../core/services/api/invoices.service';
import { ToastService } from '../../core/services/toast.service';
import { InvoiceDetailComponent } from './invoice-detail.component';

function details(): InvoiceDetailsDto {
  return {
    id: 'inv-1',
    status: 'Draft',
    totalPrice: 250,
    items: [
      { description: 'Freight fee', price: 100, quantity: 2, lineTotal: 200 },
      { description: 'Handling', price: 50, quantity: 1, lineTotal: 50 }
    ]
  };
}

describe('InvoiceDetailComponent', () => {
  const getById = vi.fn();
  const addItem = vi.fn();
  const issue = vi.fn();
  const cancel = vi.fn();

  beforeEach(async () => {
    getById.mockReset();
    addItem.mockReset();
    issue.mockReset();
    cancel.mockReset();

    getById.mockReturnValue(of(details()));
    addItem.mockReturnValue(of(undefined));

    await TestBed.configureTestingModule({
      imports: [InvoiceDetailComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { paramMap: of(convertToParamMap({ id: 'inv-1' })) }
        },
        { provide: InvoicesService, useValue: { getById, addItem, issue, cancel } },
        {
          provide: ToastService,
          useValue: { success: vi.fn(), error: vi.fn(), info: vi.fn() }
        }
      ]
    }).compileComponents();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('loads the invoice and renders every line item', () => {
    const fixture = TestBed.createComponent(InvoiceDetailComponent);
    fixture.detectChanges();

    expect(getById).toHaveBeenCalledWith('inv-1');

    const rows = fixture.nativeElement.querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);

    const firstRow = rows[0].querySelectorAll('td');
    expect(firstRow[0].textContent.trim()).toBe('Freight fee');
    expect(firstRow[2].textContent.trim()).toBe('2');
    expect(firstRow[3].textContent).toContain('200');

    expect(fixture.nativeElement.textContent).toContain('250');
    expect(fixture.nativeElement.textContent).not.toContain('Invoice endpoint notice');
  });

  it('adds a line item and reloads the invoice', () => {
    const fixture = TestBed.createComponent(InvoiceDetailComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    component.itemForm = { description: 'Insurance', price: 25, quantity: 3 };
    component.addItem();

    expect(addItem).toHaveBeenCalledWith('inv-1', {
      description: 'Insurance',
      price: 25,
      quantity: 3
    });
    expect(getById).toHaveBeenCalledTimes(2);
  });

  it('shows an empty state when the invoice has no line items', () => {
    getById.mockReturnValue(of({ ...details(), items: [], totalPrice: 0 }));

    const fixture = TestBed.createComponent(InvoiceDetailComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelectorAll('tbody tr').length).toBe(0);
    expect(fixture.nativeElement.textContent).toContain('No line items yet');
  });
});
