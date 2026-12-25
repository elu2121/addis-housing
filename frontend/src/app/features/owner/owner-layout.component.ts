import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-owner-layout',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, TranslatePipe],
  template: `
    <div class="owner-shell">
      <div class="mobile-bar">
        <button type="button" class="ah-btn ah-btn-outline" (click)="open.set(!open())">
          {{ open() ? '✕' : '☰' }} {{ 'OWNER_NAV.MENU' | translate }}
        </button>
      </div>

      <aside class="owner-sidebar ah-card" [class.open]="open()">
        <div class="sidebar-title">{{ 'OWNER_NAV.TITLE' | translate }}</div>
        <nav class="sidebar-nav" aria-label="Owner navigation">
          <a routerLink="/owner/dashboard" routerLinkActive="active" (click)="open.set(false)">{{ 'OWNER_NAV.DASHBOARD' | translate }}</a>
          <a routerLink="/owner/listings" [routerLinkActiveOptions]="{ exact: true }" routerLinkActive="active" (click)="open.set(false)">{{ 'OWNER_NAV.MY_LISTINGS' | translate }}</a>
          <a routerLink="/owner/listings/new" routerLinkActive="active" (click)="open.set(false)">{{ 'OWNER_NAV.POST_NEW' | translate }}</a>
          <a routerLink="/owner/payments" routerLinkActive="active" (click)="open.set(false)">{{ 'OWNER_NAV.PAYMENTS' | translate }}</a>
          <a routerLink="/owner/stay-requests" routerLinkActive="active" (click)="open.set(false)">{{ 'OWNER_NAV.STAY_REQUESTS' | translate }}</a>
          <a routerLink="/owner/history" routerLinkActive="active" (click)="open.set(false)">{{ 'OWNER_NAV.HISTORY' | translate }}</a>
          <a routerLink="/owner/notifications" routerLinkActive="active" (click)="open.set(false)">{{ 'OWNER_NAV.NOTIFICATIONS' | translate }}</a>
          <a routerLink="/owner/settings" routerLinkActive="active" (click)="open.set(false)">{{ 'OWNER_NAV.SETTINGS' | translate }}</a>
        </nav>
      </aside>

      <main class="owner-content">
        <router-outlet />
      </main>
    </div>
  `,
  styles: [`
    .owner-shell { display: grid; grid-template-columns: 230px minmax(0, 1fr); gap: var(--ah-space-4); padding: var(--ah-space-4) 0; align-items: start; }
    .mobile-bar { display: none; }
    .owner-sidebar { position: sticky; top: 80px; padding: var(--ah-space-3); }
    .sidebar-title { font-weight: 700; font-size: 0.95rem; margin-bottom: var(--ah-space-3); color: var(--ah-primary); }
    .sidebar-nav { display: flex; flex-direction: column; gap: 4px; }
    .sidebar-nav a { padding: 8px 12px; border-radius: var(--ah-radius-sm); text-decoration: none; color: var(--ah-text); font-weight: 500; font-size: 0.92rem; }
    .sidebar-nav a:hover { background: var(--ah-surface-2, rgba(0,0,0,0.04)); }
    .sidebar-nav a.active { background: var(--ah-primary); color: #fff; }
    .owner-content { min-width: 0; }
    @media (max-width: 820px) {
      .owner-shell { grid-template-columns: 1fr; }
      .mobile-bar { display: block; }
      .owner-sidebar { display: none; position: static; }
      .owner-sidebar.open { display: block; }
    }
  `]
})
export class OwnerLayoutComponent {
  readonly open = signal(false);
}
