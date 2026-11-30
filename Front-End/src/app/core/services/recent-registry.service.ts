import { Injectable, signal } from '@angular/core';
import { TrackedVehicle } from '../models/api.models';

const VEHICLES_KEY = 'slfms_tracked_vehicles';
const USERS_KEY = 'slfms_tracked_users';

export interface TrackedUser {
  id: string;
  label?: string;
  role?: string;
  addedAt: string;
}

@Injectable({ providedIn: 'root' })
export class RecentRegistryService {
  readonly vehicles = signal<TrackedVehicle[]>(this.load<TrackedVehicle[]>(VEHICLES_KEY, []));
  readonly users = signal<TrackedUser[]>(this.load<TrackedUser[]>(USERS_KEY, []));

  upsertVehicle(vehicle: TrackedVehicle): void {
    if (!vehicle.id) return;
    this.vehicles.update((list) => {
      const existing = list.find((v) => v.id.toLowerCase() === vehicle.id.toLowerCase());
      const merged: TrackedVehicle = {
        ...existing,
        ...vehicle,
        maintenanceScheduleIds: Array.from(
          new Set([...(existing?.maintenanceScheduleIds ?? []), ...(vehicle.maintenanceScheduleIds ?? [])])
        )
      };
      const next = [merged, ...list.filter((v) => v.id.toLowerCase() !== vehicle.id.toLowerCase())].slice(0, 50);
      this.save(VEHICLES_KEY, next);
      return next;
    });
  }

  removeVehicle(id: string): void {
    this.vehicles.update((list) => {
      const next = list.filter((v) => v.id.toLowerCase() !== id.toLowerCase());
      this.save(VEHICLES_KEY, next);
      return next;
    });
  }

  upsertUser(user: TrackedUser): void {
    if (!user.id) return;
    this.users.update((list) => {
      const existing = list.find((u) => u.id.toLowerCase() === user.id.toLowerCase());
      const merged = { ...existing, ...user };
      const next = [merged, ...list.filter((u) => u.id.toLowerCase() !== user.id.toLowerCase())].slice(0, 50);
      this.save(USERS_KEY, next);
      return next;
    });
  }

  private load<T>(key: string, fallback: T): T {
    try {
      const raw = localStorage.getItem(key);
      return raw ? (JSON.parse(raw) as T) : fallback;
    } catch {
      return fallback;
    }
  }

  private save(key: string, value: unknown): void {
    try {
      localStorage.setItem(key, JSON.stringify(value));
    } catch {
      // ignore storage quota errors
    }
  }
}
