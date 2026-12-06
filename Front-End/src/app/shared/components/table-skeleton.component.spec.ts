import { TestBed } from '@angular/core/testing';
import { TableSkeletonComponent } from './table-skeleton.component';

describe('TableSkeletonComponent', () => {
  function create(rows: number, columns: number) {
    const fixture = TestBed.createComponent(TableSkeletonComponent);
    fixture.componentRef.setInput('rows', rows);
    fixture.componentRef.setInput('columns', columns);
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TableSkeletonComponent]
    }).compileComponents();
  });

  it('renders the requested number of rows and cells', () => {
    const fixture = create(4, 3);

    expect(fixture.nativeElement.querySelectorAll('.skeleton-row').length).toBe(4);
    expect(fixture.nativeElement.querySelectorAll('.skeleton-cell').length).toBe(12);
  });

  it('marks the first cell of each row as wide', () => {
    const fixture = create(2, 3);

    expect(
      fixture.nativeElement.querySelectorAll('.skeleton-cell--wide').length
    ).toBe(2);
  });

  it('exposes a status message for assistive technology', () => {
    const fixture = create(2, 2);

    const status = fixture.nativeElement.querySelector('[role="status"]');
    expect(status.getAttribute('aria-live')).toBe('polite');
    expect(status.textContent).toContain('Loading');
  });
});
