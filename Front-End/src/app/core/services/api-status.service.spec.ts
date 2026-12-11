import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiStatusService } from './api-status.service';

const HEALTH_URL = '/health/live';

describe('ApiStatusService', () => {
  let service: ApiStatusService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(ApiStatusService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    service.stop();
    httpMock.verify();
  });

  it('starts in the checking state', () => {
    expect(service.status()).toBe('checking');
  });

  it('reports online when the health probe answers 200', () => {
    let online: boolean | undefined;
    service.check().subscribe((value) => (online = value));

    const request = httpMock.expectOne(HEALTH_URL);
    request.flush('Healthy', { headers: { 'Content-Type': 'text/plain' } });

    expect(request.request.responseType).toBe('text');
    expect(online).toBe(true);
    expect(service.status()).toBe('online');
  });

  it('reports offline when the health probe fails', () => {
    let online: boolean | undefined;
    service.check().subscribe((value) => (online = value));

    httpMock
      .expectOne(HEALTH_URL)
      .flush({}, { status: 503, statusText: 'Service Unavailable' });

    expect(online).toBe(false);
    expect(service.status()).toBe('offline');
  });

  it('reports offline on a network error without throwing', () => {
    let online: boolean | undefined;
    service.check().subscribe((value) => (online = value));

    httpMock
      .expectOne(HEALTH_URL)
      .error(new ProgressEvent('error'));

    expect(online).toBe(false);
    expect(service.status()).toBe('offline');
  });
});
