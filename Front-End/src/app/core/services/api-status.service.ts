import { HttpClient } from '@angular/common/http';
import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { catchError, map, Observable, of, tap } from 'rxjs';
import { environment } from '../../../environments/environment';

export type ApiStatus = 'checking' | 'online' | 'offline';

/**
 * Tracks whether the backend is reachable.
 *
 * The shell used to show a hard-coded "API Connected" pill, which stayed
 * green even when the API was down. This service polls the anonymous
 * `/health/live` probe and exposes the result as a signal so the indicator is
 * honest. Failed requests are reported as `false` instead of throwing, so the
 * poll can never surface an error toast.
 */
@Injectable({ providedIn: 'root' })
export class ApiStatusService {
  private readonly http = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);

  private readonly _status = signal<ApiStatus>('checking');
  readonly status = this._status.asReadonly();

  private timer: ReturnType<typeof setInterval> | null = null;
  private started = false;

  constructor() {
    this.destroyRef.onDestroy(() => this.stop());
  }

  /** Starts the background poll. Safe to call more than once. */
  start(intervalMs = 60_000): void {
    if (this.started) return;
    this.started = true;

    this.check().subscribe();
    this.timer = setInterval(() => this.check().subscribe(), intervalMs);
  }

  /** One health probe; emits `true` when the API answered successfully. */
  check(): Observable<boolean> {
    // The probe answers `text/plain` ("Healthy"), not JSON. Reading it as text
    // keeps Angular from failing to parse the body, which used to leave the
    // shell pill stuck on "API Offline" even while the API was healthy.
    return this.http
      .get(environment.healthUrl, { observe: 'response', responseType: 'text' })
      .pipe(
        map((response) => response.ok),
        catchError(() => of(false)),
        tap((online) => this._status.set(online ? 'online' : 'offline'))
      );
  }

  stop(): void {
    if (this.timer !== null) {
      clearInterval(this.timer);
      this.timer = null;
    }
    this.started = false;
  }
}
