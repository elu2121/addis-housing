import { Injectable, signal } from '@angular/core';

const STORAGE_KEY = 'ah_sidebar_open';

@Injectable({ providedIn: 'root' })
export class SidebarStateService {
  readonly open = signal<boolean>(this.readInitial());

  private readInitial(): boolean {
    if (typeof window === 'undefined') return false;
    try {
      const saved = window.localStorage.getItem(STORAGE_KEY);
      if (saved === 'true') return true;
      if (saved === 'false') return false;
    } catch {
      // ignore storage errors
    }
    return window.innerWidth > 900;
  }

  toggle(): void {
    this.setOpen(!this.open());
  }

  setOpen(value: boolean): void {
    this.open.set(value);
    if (typeof window === 'undefined') return;
    try {
      window.localStorage.setItem(STORAGE_KEY, String(value));
    } catch {
      // ignore storage errors
    }
  }
}
