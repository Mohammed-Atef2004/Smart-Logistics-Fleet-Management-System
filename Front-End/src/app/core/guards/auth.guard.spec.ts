import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  Router,
  RouterStateSnapshot,
  provideRouter,
  UrlTree
} from '@angular/router';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';
import { authGuard, guestGuard, roleGuard } from './auth.guard';

const snapshot = {} as ActivatedRouteSnapshot;
const state = {} as RouterStateSnapshot;

describe('auth guards', () => {
  let authenticated: boolean;
  let role: string;

  beforeEach(() => {
    authenticated = true;
    role = 'Admin';
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            isAuthenticated: () => authenticated,
            userRole: () => role
          }
        }
      ]
    });
  });

  function run(guard: CanActivateFn): boolean | UrlTree {
    return TestBed.runInInjectionContext(() => guard(snapshot, state)) as boolean | UrlTree;
  }

  it('authGuard allows an authenticated user', () => {
    expect(run(authGuard)).toBe(true);
  });

  it('authGuard sends an anonymous user to the login page', () => {
    authenticated = false;

    const result = run(authGuard);

    expect(result).toBeInstanceOf(UrlTree);
    expect(String(result)).toBe('/auth/login');
  });

  it('guestGuard keeps an authenticated user out of the auth pages', () => {
    const result = run(guestGuard);

    expect(result).toBeInstanceOf(UrlTree);
    expect(String(result)).toBe('/dashboard');
  });

  it('guestGuard allows an anonymous user', () => {
    authenticated = false;

    expect(run(guestGuard)).toBe(true);
  });

  it('roleGuard allows a permitted role', () => {
    expect(run(roleGuard(['Admin', 'SuperAdmin']))).toBe(true);
  });

  it('roleGuard redirects a disallowed role to the dashboard and warns', () => {
    role = 'Customer';
    const toast = TestBed.inject(ToastService);
    const error = vi.spyOn(toast, 'error');

    const result = run(roleGuard(['Admin']));

    expect(result).toBeInstanceOf(UrlTree);
    expect(String(result)).toBe('/dashboard');
    expect(error).toHaveBeenCalled();
  });

  it('roleGuard redirects an anonymous user to the login page', () => {
    authenticated = false;

    const result = run(roleGuard(['Admin']));

    expect(result).toBeInstanceOf(UrlTree);
    expect(String(result)).toBe('/auth/login');
  });
});
