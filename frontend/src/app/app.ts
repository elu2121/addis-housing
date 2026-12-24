import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from './core/services/auth.service';
import { NotificationService } from './core/services/notification.service';
import { ThemePreference, ThemeService } from './core/services/theme.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TranslatePipe],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  protected readonly auth = inject(AuthService);
  protected readonly notif = inject(NotificationService);
  protected readonly theme = inject(ThemeService);
  protected readonly menuOpen = signal(false);
  protected readonly dashboardOpen = signal(false);

  constructor() {
    if (this.auth.isAuthenticated()) {
      this.notif.load().subscribe({ error: () => {} });
    }
  }

  toggleMenu(): void {
    this.menuOpen.update((v) => !v);
    if (!this.menuOpen()) {
      this.dashboardOpen.set(false);
    }
  }

  toggleDashboard(): void {
    this.dashboardOpen.update((v) => !v);
  }

  closeMenu(): void {
    this.menuOpen.set(false);
    this.dashboardOpen.set(false);
  }

  switchLanguage(lang: 'en' | 'am'): void {
    this.auth.setLanguage(lang);
  }

  switchTheme(pref: ThemePreference): void {
    this.theme.setPreference(pref);
  }

  logout(): void {
    this.auth.logout();
    this.closeMenu();
  }
}
