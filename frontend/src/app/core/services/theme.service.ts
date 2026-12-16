import { Injectable, signal } from '@angular/core';

export type ThemePreference = 'light' | 'dark' | 'system';

const THEME_KEY = 'addis_housing_theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly mediaQuery =
    typeof window !== 'undefined' && typeof window.matchMedia === 'function'
      ? window.matchMedia('(prefers-color-scheme: dark)')
      : null;

  private readonly preferenceSignal = signal<ThemePreference>(this.loadStoredPreference());
  readonly preference = this.preferenceSignal.asReadonly();

  constructor() {
    this.applyTheme(this.preferenceSignal());
    this.mediaQuery?.addEventListener('change', () => {
      if (this.preferenceSignal() === 'system') {
        this.applyTheme('system');
      }
    });
  }

  setPreference(pref: ThemePreference): void {
    this.preferenceSignal.set(pref);
    localStorage.setItem(THEME_KEY, pref);
    this.applyTheme(pref);
  }

  private applyTheme(pref: ThemePreference): void {
    const resolved: 'light' | 'dark' =
      pref === 'system'
        ? this.mediaQuery?.matches
          ? 'dark'
          : 'light'
        : pref;

    document.documentElement.setAttribute('data-theme', resolved);
  }

  private loadStoredPreference(): ThemePreference {
    const stored = localStorage.getItem(THEME_KEY);
    return stored === 'light' || stored === 'dark' || stored === 'system' ? stored : 'system';
  }
}
