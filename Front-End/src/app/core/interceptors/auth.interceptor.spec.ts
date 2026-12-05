import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ACCESS_TOKEN_KEY, makeTestToken, REFRESH_TOKEN_KEY } from '../testing/token.fixture';
import { authInterceptor } from './auth.interceptor';

const API_URL = '/api/shipments';
const REFRESH_URL = '/api/authentication/refresh-token';

function seedSession(): string {
  const token = makeTestToken();
  localStorage.setItem(ACCESS_TOKEN_KEY, token);
  localStorage.setItem(REFRESH_TOKEN_KEY, 'refresh-1');
  return token;
}

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting()
      ]
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('attaches the bearer token to authenticated requests', () => {
    const token = seedSession();

    http.get(API_URL).subscribe();

    const req = httpMock.expectOne(API_URL);
    expect(req.request.headers.get('Authorization')).toBe(`Bearer ${token}`);
    req.flush([]);
  });

  it('does not attach a token to anonymous auth requests', () => {
    seedSession();

    http.post('/api/authentication/login', {}).subscribe();

    const req = httpMock.expectOne('/api/authentication/login');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({ isSuccess: true, value: {} });
  });

  it('refreshes once and replays the original request on 401', () => {
    seedSession();
    const rotated = makeTestToken({ username: 'rotated' });
    const next = vi.fn();

    http.get(API_URL).subscribe(next);

    httpMock
      .expectOne(API_URL)
      .flush({}, { status: 401, statusText: 'Unauthorized' });

    const refresh = httpMock.expectOne(REFRESH_URL);
    expect(refresh.request.body).toEqual({ refreshToken: 'refresh-1' });
    refresh.flush({
      isSuccess: true,
      isFailure: false,
      error: { code: '', message: '' },
      value: { token: rotated, refreshToken: 'refresh-2', userId: 'user-1' }
    });

    const retry = httpMock.expectOne(API_URL);
    expect(retry.request.headers.get('Authorization')).toBe(`Bearer ${rotated}`);
    retry.flush([]);

    expect(next).toHaveBeenCalled();
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe('refresh-2');
  });

  it('clears the session and redirects when the refresh is rejected', () => {
    seedSession();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const error = vi.fn();

    http.get(API_URL).subscribe({ error });

    httpMock
      .expectOne(API_URL)
      .flush({}, { status: 401, statusText: 'Unauthorized' });
    httpMock
      .expectOne(REFRESH_URL)
      .flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(error).toHaveBeenCalled();
    expect(localStorage.getItem(ACCESS_TOKEN_KEY)).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/auth/login']);
  });

  it('does not try to refresh an anonymous endpoint 401', () => {
    seedSession();
    const error = vi.fn();

    http.post('/api/authentication/login', {}).subscribe({ error });

    httpMock
      .expectOne('/api/authentication/login')
      .flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(error).toHaveBeenCalled();
    httpMock.expectNone(REFRESH_URL);
  });
});
