import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { PagedResult, VehicleListItemDto } from '../../core/models/api.models';
import { VehiclesService } from '../../core/services/api/vehicles.service';
import { ToastService } from '../../core/services/toast.service';
import { VehiclesComponent } from './vehicles.component';

function vehiclePage(
  items: VehicleListItemDto[],
  pageNumber = 1
): PagedResult<VehicleListItemDto> {
  return {
    items,
    pageNumber,
    pageSize: 20,
    totalCount: 2,
    totalPages: 2,
    hasPreviousPage: pageNumber > 1,
    hasNextPage: pageNumber < 2
  };
}

const volvo: VehicleListItemDto = {
  id: 'vehicle-1',
  plateNumber: 'ABC-123',
  status: 'Available',
  model: 'Volvo FH16',
  year: 2024,
  engineType: 'Diesel'
};

describe('VehiclesComponent', () => {
  const getPage = vi.fn();
  const register = vi.fn();
  const toastSuccess = vi.fn();

  beforeEach(async () => {
    getPage.mockReset();
    register.mockReset();
    toastSuccess.mockReset();

    // Echo the requested page back like the API does, so the component keeps
    // the page the pager asked for.
    getPage.mockImplementation((pageNumber: number) => of(vehiclePage([volvo], pageNumber)));
    register.mockReturnValue(of('vehicle-2'));

    await TestBed.configureTestingModule({
      imports: [VehiclesComponent],
      providers: [
        provideRouter([]),
        { provide: VehiclesService, useValue: { getPage, register } },
        {
          provide: ToastService,
          useValue: { success: toastSuccess, error: vi.fn(), info: vi.fn() }
        }
      ]
    }).compileComponents();
  });

  it('loads the first page of the fleet from the API', () => {
    const fixture = TestBed.createComponent(VehiclesComponent);
    fixture.detectChanges();

    expect(getPage).toHaveBeenCalledWith(1, 20, 'All');

    const rows = fixture.nativeElement.querySelectorAll('tbody tr');
    expect(rows.length).toBe(1);
    expect(rows[0].textContent).toContain('ABC-123');
    expect(rows[0].textContent).toContain('Volvo FH16');
    expect(fixture.nativeElement.querySelector('.pagination-summary').textContent).toContain(
      'of 2'
    );
  });

  it('re-queries page 1 when the status filter changes', () => {
    const fixture = TestBed.createComponent(VehiclesComponent);
    fixture.detectChanges();

    fixture.componentInstance.setStatus('Available');

    expect(getPage).toHaveBeenLastCalledWith(1, 20, 'Available');
    expect(fixture.componentInstance.page()).toBe(1);
  });

  it('ignores a pick on the already active status filter', () => {
    const fixture = TestBed.createComponent(VehiclesComponent);
    fixture.detectChanges();

    fixture.componentInstance.setStatus('All');

    expect(getPage).toHaveBeenCalledTimes(1);
  });

  it('re-queries the API when the pager requests another page', () => {
    const fixture = TestBed.createComponent(VehiclesComponent);
    fixture.detectChanges();

    fixture.componentInstance.goToPage(2);

    expect(getPage).toHaveBeenLastCalledWith(2, 20, 'All');
    expect(fixture.componentInstance.page()).toBe(2);
  });

  it('registers a vehicle, closes the modal and reloads the first page', () => {
    const fixture = TestBed.createComponent(VehiclesComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    component.showRegister.set(true);
    component.form = {
      plateNumber: 'XYZ-9',
      model: 'Scania R450',
      year: 2025,
      engineType: 'Diesel'
    };
    component.registerVehicle();

    expect(register).toHaveBeenCalledWith({
      plateNumber: 'XYZ-9',
      model: 'Scania R450',
      year: 2025,
      engineType: 'Diesel'
    });
    expect(component.showRegister()).toBe(false);
    expect(toastSuccess).toHaveBeenCalledWith('Vehicle registered', 'Plate XYZ-9');
    expect(getPage).toHaveBeenLastCalledWith(1, 20, 'All');
  });
});
