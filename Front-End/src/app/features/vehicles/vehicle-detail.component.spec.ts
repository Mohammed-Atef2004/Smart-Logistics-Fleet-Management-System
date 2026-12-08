import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { MaintenanceScheduleDto, VehicleDetailsDto } from '../../core/models/api.models';
import { VehiclesService } from '../../core/services/api/vehicles.service';
import { ToastService } from '../../core/services/toast.service';
import { VehicleDetailComponent } from './vehicle-detail.component';

function details(): VehicleDetailsDto {
  return {
    id: 'veh-1',
    plateNumber: 'ABC-123',
    status: 'Available',
    model: 'Volvo FH',
    year: 2024,
    lastMaintenanceDate: null,
    maintenanceSchedules: [
      {
        id: 'sch-1',
        description: 'Oil Change',
        scheduledDate: '2026-01-10T09:00:00Z',
        isCompleted: false,
        completedAt: null,
        remarks: null
      },
      {
        id: 'sch-2',
        description: 'Brake Service',
        scheduledDate: '2026-01-05T09:00:00Z',
        isCompleted: true,
        completedAt: '2026-01-05T10:00:00Z',
        remarks: 'Replaced pads'
      }
    ]
  };
}

function scheduleRows(fixture: ReturnType<typeof TestBed.createComponent>): Element[] {
  const cards = Array.from<HTMLElement>(fixture.nativeElement.querySelectorAll('.card'));
  const schedulesCard = cards.find((card) => card.textContent?.includes('Maintenance Schedules'));
  if (!schedulesCard) return [];
  return Array.from(schedulesCard.querySelectorAll('tbody tr'));
}

describe('VehicleDetailComponent', () => {
  const getById = vi.fn();
  const rescheduleMaintenance = vi.fn();
  const completeMaintenance = vi.fn();

  beforeEach(async () => {
    getById.mockReset();
    rescheduleMaintenance.mockReset();
    completeMaintenance.mockReset();

    getById.mockReturnValue(of(details()));
    rescheduleMaintenance.mockReturnValue(of(undefined));
    completeMaintenance.mockReturnValue(of(undefined));

    await TestBed.configureTestingModule({
      imports: [VehicleDetailComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { paramMap: of(convertToParamMap({ id: 'veh-1' })) }
        },
        {
          provide: VehiclesService,
          useValue: { getById, rescheduleMaintenance, completeMaintenance }
        },
        {
          provide: ToastService,
          useValue: { success: vi.fn(), error: vi.fn(), info: vi.fn(), warning: vi.fn() }
        }
      ]
    }).compileComponents();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('renders one row per maintenance schedule with completed rows showing remarks', () => {
    const fixture = TestBed.createComponent(VehicleDetailComponent);
    fixture.detectChanges();
    fixture.detectChanges();

    expect(getById).toHaveBeenCalledWith('veh-1');

    const rows = scheduleRows(fixture);
    expect(rows.length).toBe(2);

    expect(rows[0].textContent).toContain('Oil Change');
    expect(rows[0].querySelectorAll('button').length).toBe(2);

    expect(rows[1].textContent).toContain('Brake Service');
    expect(rows[1].textContent).toContain('Replaced pads');
    expect(rows[1].querySelectorAll('button').length).toBe(0);
  });

  it('completes the selected schedule and reloads the vehicle', () => {
    const fixture = TestBed.createComponent(VehicleDetailComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    const schedule = component.vehicle()!.maintenanceSchedules[0] as MaintenanceScheduleDto;

    component.selectForComplete(schedule);
    expect(component.selectedSchedule()?.id).toBe('sch-1');
    expect(component.scheduleActionForm.scheduleId).toBe('sch-1');

    component.scheduleActionForm.remarks = 'Serviced';
    component.completeMaintenance();

    expect(completeMaintenance).toHaveBeenCalledWith('veh-1', 'sch-1', 'Serviced');
    expect(component.selectedSchedule()).toBeNull();
    expect(getById).toHaveBeenCalledTimes(2);
  });

  it('reschedules the selected schedule with an ISO date', () => {
    const fixture = TestBed.createComponent(VehicleDetailComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    component.selectForReschedule(component.vehicle()!.maintenanceSchedules[0]);
    component.scheduleActionForm.newDate = '2026-02-01T08:30';

    component.rescheduleMaintenance();

    expect(rescheduleMaintenance).toHaveBeenCalledWith(
      'veh-1',
      'sch-1',
      new Date('2026-02-01T08:30').toISOString()
    );
    expect(getById).toHaveBeenCalledTimes(2);
  });

  it('shows an empty state when the vehicle has no maintenance schedules', () => {
    getById.mockReturnValue(of({ ...details(), maintenanceSchedules: [] }));

    const fixture = TestBed.createComponent(VehicleDetailComponent);
    fixture.detectChanges();
    fixture.detectChanges();

    expect(scheduleRows(fixture).length).toBe(0);
    expect(fixture.nativeElement.textContent).toContain('No maintenance scheduled for this vehicle yet');
  });
});
