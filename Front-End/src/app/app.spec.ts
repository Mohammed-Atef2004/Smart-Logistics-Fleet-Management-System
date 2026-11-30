import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { extractId } from './core/models/api.models';
import { parseApiError } from './core/utils/error-parser';

describe('App & Core Helpers', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([])]
    }).compileComponents();
  });

  it('should create the root app shell', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('extractId should normalize strings and strongly-typed ID objects', () => {
    expect(extractId('abc-123')).toBe('abc-123');
    expect(extractId({ id: 'inv-1' })).toBe('inv-1');
    expect(extractId({ value: 'veh-1' })).toBe('veh-1');
    expect(extractId(null)).toBe('');
  });

  it('parseApiError should extract ProblemDetails and Result.Error messages', () => {
    const pd = new HttpErrorResponse({
      status: 400,
      error: { detail: 'Driver is already suspended.' }
    });
    expect(parseApiError(pd)).toBe('Driver is already suspended.');

    const resErr = new HttpErrorResponse({
      status: 400,
      error: { code: 'Auth.Invalid', message: 'Invalid credentials.' }
    });
    expect(parseApiError(resErr)).toBe('Invalid credentials.');
  });
});
