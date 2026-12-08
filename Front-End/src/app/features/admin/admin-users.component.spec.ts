import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AdminUserDto, PagedResult, UserRole } from '../../core/models/api.models';
import { AdminService } from '../../core/services/api/admin.service';
import { ToastService } from '../../core/services/toast.service';
import { AdminUsersComponent } from './admin-users.component';

function adminPage(items: AdminUserDto[], pageNumber = 1): PagedResult<AdminUserDto> {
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

const alice: AdminUserDto = {
  id: 'user-1',
  email: 'alice@example.com',
  username: 'alice',
  fullName: 'Alice Anderson',
  role: 'Dispatcher',
  isActive: true,
  isEmailConfirmed: true,
  isDeleted: false,
  registeredAt: '2026-01-02T10:00:00Z',
  lastLoginAt: null
};

describe('AdminUsersComponent', () => {
  const getPage = vi.fn();
  const changeRole = vi.fn();
  const deactivateUser = vi.fn();
  const reactivateUser = vi.fn();
  const unlockAccount = vi.fn();
  const deleteUser = vi.fn();
  const toastSuccess = vi.fn();

  beforeEach(async () => {
    getPage.mockReset();
    changeRole.mockReset();
    deactivateUser.mockReset();
    reactivateUser.mockReset();
    unlockAccount.mockReset();
    deleteUser.mockReset();
    toastSuccess.mockReset();

    // Echo the requested page back like the API does, so the component keeps
    // the page the pager asked for.
    getPage.mockImplementation((pageNumber: number) => of(adminPage([alice], pageNumber)));
    changeRole.mockReturnValue(of(undefined));
    deactivateUser.mockReturnValue(of(undefined));
    reactivateUser.mockReturnValue(of(undefined));
    unlockAccount.mockReturnValue(of(undefined));
    deleteUser.mockReturnValue(of(undefined));

    await TestBed.configureTestingModule({
      imports: [AdminUsersComponent],
      providers: [
        provideRouter([]),
        {
          provide: AdminService,
          useValue: { getPage, changeRole, deactivateUser, reactivateUser, unlockAccount, deleteUser }
        },
        {
          provide: ToastService,
          useValue: { success: toastSuccess, error: vi.fn(), info: vi.fn() }
        }
      ]
    }).compileComponents();
  });

  it('loads the first page with defaults and renders the user rows', () => {
    const fixture = TestBed.createComponent(AdminUsersComponent);
    fixture.detectChanges();

    expect(getPage).toHaveBeenCalledWith(1, 20, '', 'All', 'All');

    const rows = fixture.nativeElement.querySelectorAll('tbody tr');
    expect(rows.length).toBe(1);
    expect(rows[0].textContent).toContain('Alice Anderson');
    expect(rows[0].textContent).toContain('alice@example.com');
    expect(rows[0].textContent).toContain('Dispatcher');
    expect(fixture.nativeElement.querySelector('.pagination-summary').textContent).toContain(
      'of 42'
    );
  });

  it('re-queries page 1 when the search term, role or status changes', () => {
    const fixture = TestBed.createComponent(AdminUsersComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    component.searchTerm = 'alice';
    component.setRoleFilter('Admin');
    component.setStatus('Active');

    expect(getPage).toHaveBeenLastCalledWith(1, 20, 'alice', 'Admin', 'Active');
  });

  it('re-queries the API when the pager requests another page', () => {
    const fixture = TestBed.createComponent(AdminUsersComponent);
    fixture.detectChanges();

    fixture.componentInstance.goToPage(2);

    expect(getPage).toHaveBeenLastCalledWith(2, 20, '', 'All', 'All');
    expect(fixture.componentInstance.page()).toBe(2);
  });

  it('opens the manage modal and updates the selected role through the API', () => {
    const fixture = TestBed.createComponent(AdminUsersComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    component.openManage(alice);
    fixture.detectChanges();

    expect(component.selectedUser()).toEqual(alice);
    expect(fixture.nativeElement.querySelector('.modal-panel')).toBeTruthy();

    component.selectedRole = 'Admin';
    component.applyRole();

    expect(changeRole).toHaveBeenCalledWith('user-1', UserRole.Admin);
    expect(component.selectedUser()).toBeNull();
    expect(toastSuccess).toHaveBeenCalled();
    expect(getPage).toHaveBeenCalledTimes(2);
  });

  it('soft-deletes a user after the reason and confirmation', () => {
    const confirmSpy = vi.fn(() => true);
    vi.stubGlobal('confirm', confirmSpy);

    const fixture = TestBed.createComponent(AdminUsersComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    component.openManage(alice);
    component.deleteReason = 'spam account';
    component.deleteUser();

    expect(confirmSpy).toHaveBeenCalled();
    expect(deleteUser).toHaveBeenCalledWith('user-1', 'spam account');
    expect(component.selectedUser()).toBeNull();
    expect(toastSuccess).toHaveBeenCalled();

    vi.unstubAllGlobals();
  });

  it('does not deactivate without a reason', () => {
    const fixture = TestBed.createComponent(AdminUsersComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    component.openManage(alice);
    component.deactivateReason = '   ';
    component.deactivate();

    expect(deactivateUser).not.toHaveBeenCalled();
  });
});
