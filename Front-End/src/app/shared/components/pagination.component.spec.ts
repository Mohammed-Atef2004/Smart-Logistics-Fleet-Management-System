import { TestBed } from '@angular/core/testing';
import { PaginationComponent } from './pagination.component';

describe('PaginationComponent', () => {
  function create(page = 1, totalPages = 0, totalCount = 0, pageSize = 20) {
    const fixture = TestBed.createComponent(PaginationComponent);
    fixture.componentRef.setInput('page', page);
    fixture.componentRef.setInput('totalPages', totalPages);
    fixture.componentRef.setInput('totalCount', totalCount);
    fixture.componentRef.setInput('pageSize', pageSize);
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [PaginationComponent] }).compileComponents();
  });

  it('renders an empty summary when there are no results', () => {
    const fixture = create();

    expect(fixture.componentInstance.summary).toBe('No results');
    expect(fixture.nativeElement.querySelectorAll('.page-btn').length).toBe(2);
  });

  it('summarises the visible slice of the result set', () => {
    const fixture = create(2, 5, 95);

    expect(fixture.componentInstance.summary).toBe('Showing 21-40 of 95');
  });

  it('lists every page when there are seven or fewer', () => {
    const fixture = create(3, 5, 100);

    expect(fixture.componentInstance.pages).toEqual([1, 2, 3, 4, 5]);
  });

  it('windows large result sets around the current page', () => {
    const fixture = create(10, 20, 400);

    expect(fixture.componentInstance.pages).toEqual([1, -1, 9, 10, 11, -1, 20]);
  });

  it('clamps targets and emits a page change', () => {
    const fixture = create(5, 10, 200);
    const emitted: number[] = [];
    fixture.componentInstance.pageChange.subscribe((page) => emitted.push(page));

    fixture.componentInstance.go(7);
    fixture.componentInstance.go(99);
    fixture.componentInstance.go(-3);
    fixture.componentInstance.go(5);

    expect(emitted).toEqual([7, 10, 1]);
  });

  it('does not emit while disabled', () => {
    const fixture = create(2, 5, 100);
    fixture.componentRef.setInput('disabled', true);
    fixture.detectChanges();

    let emitted = 0;
    fixture.componentInstance.pageChange.subscribe(() => emitted++);
    fixture.componentInstance.go(3);

    expect(emitted).toBe(0);
    expect(fixture.nativeElement.querySelector('.page-btn').disabled).toBe(true);
  });

  it('marks the active page for assistive technology', () => {
    const fixture = create(3, 5, 100);
    const active = fixture.nativeElement.querySelector('[aria-current="page"]');

    expect(active).toBeTruthy();
    expect(active.textContent.trim()).toBe('3');
  });
});
