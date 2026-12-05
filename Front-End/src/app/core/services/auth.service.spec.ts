import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import {
  ACCESS_TOKEN_KEY,
  makeTestToken,
  REFRESH_TOKEN_KEY
} from '../testing/token.fixture';

const REFRESH_URL = '/api/authentication/refresh-token';

function successBody(token: string, refreshToken: string) {
  return {
    isSuccess: true,
    isFailure: false,
    error: { code: '', message: '' },
    value: { token, refreshToken, userId: 'user-1' }
  };
}

describe('AuthService', () => {
  let httpMock: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
    vi.useRealTimers();
  });

  it('decodes the stored access token into a session', () => {
    const token = makeTestToken({ username: 'dispatcher', role: 'Dispatcher' });
    localStorage.setItem(ACCESS_TOKEN_KEY, token);

    const auth = TestBed.inject(AuthService);

    expect(auth.session()).toMatchObject({
      userId: 'user-1',
      identityId: 'identity-1',
      email: 'admin@slfms.test',
      username: 'dispatcher',
      role: 'Dispatcher'
    });
    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.userRole()).toBe('Dispatcher');
  });

  it('rejects an already-expired stored token on startup', () => {
    localStorage.setItem(
      ACCESS_TOKEN_KEY,
      makeTestToken({ exp: Math.floor(Date.now() / 1000) - 60 })
    );

    const auth = TestBed.inject(AuthService);

    expect(auth.session()).toBeNull();
    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(ACCESS_TOKEN_KEY)).toBeNull();
  });

  it('reacts when the clock passes the token expiry', () => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-12-05T12:00:00Z'));
    localStorage.setItem(
      ACCESS_TOKEN_KEY,
      makeTestToken({ exp: Math.floor(Date.now() / 1000) + 10 })
    );

    const auth = TestBed.inject(AuthService);
    expect(auth.isAuthenticated()).toBe(true);

    vi.advanceTimersByTime(30_000);

    expect(auth.isAuthenticated()).toBe(false);
  });

  it('withholds isAdmin for a non-admin role', () => {
    localStorage.setItem(ACCESS_TOKEN_KEY, makeTestToken({ role: 'Customer' }));

    const auth = TestBed.inject(AuthService);

    expect(auth.isAdmin()).toBe(false);
    expect(auth.isDispatcherOrAdmin()).toBe(false);
  });

  it('returns false without calling the API when no refresh token is stored', () => {
    const auth = TestBed.inject(AuthService);
    let result: boolean | undefined;

    auth.refreshSession().subscribe((value) => (result = value));

    expect(result).toBe(false);
    httpMock.expectNone(REFRESH_URL);
  });

  it('rotates tokens and stores the new pair', () => {
    localStorage.setItem(ACCESS_TOKEN_KEY, makeTestToken());
    localStorage.setItem(REFRESH_TOKEN_KEY, 'refresh-1');
    const auth = TestBed.inject(AuthService);
    const rotated = makeTestToken({ username: 'rotated' });

    let result: boolean | undefined;
    auth.refreshSession().subscribe((value) => (result = value));

    const req = httpMock.expectOne(REFRESH_URL);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ refreshToken: 'refresh-1' });
    req.flush(successBody(rotated, 'refresh-2'));

    expect(result).toBe(true);
    expect(localStorage.getItem(ACCESS_TOKEN_KEY)).toBe(rotated);
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe('refresh-2');
    expect(auth.session()?.username).toBe('rotated');
  });

  it('shares a single refresh request between concurrent callers', () => {
    localStorage.setItem(REFRESH_TOKEN_KEY, 'refresh-1');
    const auth = TestBed.inject(AuthService);
    const rotated = makeTestToken();
    const results: boolean[] = [];

    auth.refreshSession().subscribe((value) => results.push(value));
    auth.refreshSession().subscribe((value) => results.push(value));

    const req = httpMock.expectOne(REFRESH_URL);
    req.flush(successBody(rotated, 'refresh-2'));

    expect(results).toEqual([true, true]);
  });

  it('clears the session when the refresh token is rejected', () => {
    localStorage.setItem(ACCESS_TOKEN_KEY, makeTestToken());
    localStorage.setItem(REFRESH_TOKEN_KEY, 'stale');
    const auth = TestBed.inject(AuthService);
    let result: boolean | undefined;

    auth.refreshSession().subscribe((value) => (result = value));

    httpMock
      .expectOne(REFRESH_URL)
      .flush({ detail: 'expired' }, { status: 401, statusText: 'Unauthorized' });

    expect(result).toBe(false);
    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(ACCESS_TOKEN_KEY)).toBeNull();
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBeNull();
  });
});
