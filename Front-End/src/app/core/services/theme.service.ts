import { Injectable, computed, effect, signal } from '@angular/core';

export type Theme = 'light' | 'dark';

const STORAGE_KEY = 'slfms_theme';

/**
 * Owns the active color theme.
 *
 * The initial value mirrors the inline boot script in `index.html` (stored
 * preference first, then the OS preference) so the first paint already has the
 * right colors. Changing the theme updates `<html data-theme>` and
 * `color-scheme`, which is what the CSS variable overrides key off.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly theme = signal<Theme>(this.initialTheme());
  readonly isDark = computed(() => this.theme() === 'dark');

  constructor() {
    effect(() => {
      const theme = this.theme();
      const root = document.documentElement;
      root.dataset['theme'] = theme;
      root.style.colorScheme = theme;
    });
  }

  toggle(): void {
    this.theme.update((theme) => (theme === 'dark' ? 'light' : 'dark'));
    this.persist(this.theme());
  }

  set(theme: Theme): void {
    this.theme.set(theme);
    this.persist(theme);
  }

  private initialTheme(): Theme {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      if (stored === 'light' || stored === 'dark') return stored;
    } catch {
      // storage unavailable (private mode) — fall back to the OS preference
    }

    if (
      typeof window !== 'undefined' &&
      typeof window.matchMedia === 'function' &&
      window.matchMedia('(prefers-color-scheme: dark)').matches
    ) {
      return 'dark';
    }

    return 'light';
  }

  private persist(theme: Theme): void {
    try {
      localStorage.setItem(STORAGE_KEY, theme);
    } catch {
      // ignore storage quota/privacy errors
    }
  }
}
