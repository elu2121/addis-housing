import { Component, OnInit, inject, input, signal } from '@angular/core';
import { ActivatedRoute, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { NotificationService } from '../../core/services/notification.service';
import { SidebarStateService } from '../../core/services/sidebar-state.service';

export interface PortalNavItem {
  labelKey: string;
  route: string;
  exact?: boolean;
  group?: string;
}

@Component({
  selector: 'app-portal-layout',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, TranslatePipe],
  template: `
    <div class="portal-shell" [class.collapsed]="!sidebar.open()">
      @if (sidebar.open()) {
        <aside class="portal-sidebar ah-card" aria-label="Role navigation">
          @if (resolvedTitle()) {
            <div class="sidebar-title">{{ resolvedTitle() | translate }}</div>
          }
          <nav class="sidebar-nav">
            @for (item of resolvedItems(); track item.route; let i = $index) {
              @if (item.group && (i === 0 || resolvedItems()[i - 1].group !== item.group)) {
                <div class="sidebar-group">{{ item.group }}</div>
              }
              <a [routerLink]="item.route"
                 routerLinkActive="active"
                 [routerLinkActiveOptions]="{ exact: !!item.exact }"
                 (click)="onLinkClick()">
                <span>{{ item.labelKey | translate }}</span>
                @if (isNotifRoute(item.route) && notif.unreadCount() > 0) {
                  <span class="ah-badge notif-badge">{{ notif.unreadCount() }}</span>
                }
              </a>
            }
          </nav>
        </aside>
      }

      <main class="portal-content">
        <router-outlet />
      </main>
    </div>
  `,
  styles: [`
    .portal-shell { display: grid; grid-template-columns: 230px minmax(0, 1fr); gap: var(--ah-space-4); padding: var(--ah-space-4) 0; align-items: start; }
    .portal-shell.collapsed { grid-template-columns: 1fr; }
    .portal-sidebar { position: sticky; top: 76px; padding: var(--ah-space-3); }
    .sidebar-title { font-weight: 700; font-size: 0.95rem; margin-bottom: var(--ah-space-3); color: var(--ah-primary); }
    .sidebar-group { font-size: 0.72rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.05em; color: var(--ah-text-muted); padding: 10px 12px 2px; }
    .sidebar-nav { display: flex; flex-direction: column; gap: 4px; }
    .sidebar-nav a { display: flex; align-items: center; justify-content: space-between; gap: var(--ah-space-2); padding: 8px 12px; border-radius: var(--ah-radius-sm); text-decoration: none; color: var(--ah-text); font-weight: 500; font-size: 0.92rem; }
    .sidebar-nav a:hover { background: var(--ah-surface-2, rgba(0,0,0,0.04)); }
    .sidebar-nav a.active { background: var(--ah-primary); color: var(--ah-on-primary, #fff); }
    .notif-badge { background: var(--ah-primary); color: var(--ah-on-primary, #fff); font-size: 0.7rem; padding: 1px 6px; }
    .sidebar-nav a.active .notif-badge { background: rgba(255,255,255,0.25); color: #fff; }
    .portal-content { min-width: 0; }
    @media (max-width: 820px) {
      .portal-shell { grid-template-columns: 1fr; }
      .portal-sidebar { position: static; }
    }
  `]
})
export class PortalLayoutComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  protected readonly sidebar = inject(SidebarStateService);
  protected readonly notif = inject(NotificationService);

  readonly titleKey = input<string>('NAV.DASHBOARD');
  readonly items = input<PortalNavItem[]>([]);
  readonly resolvedTitle = signal('NAV.DASHBOARD');
  readonly resolvedItems = signal<PortalNavItem[]>([]);

  ngOnInit(): void {
    const data = this.route.snapshot.data;
    this.resolvedTitle.set((data['titleKey'] as string) || this.titleKey());
    this.resolvedItems.set((data['items'] as PortalNavItem[]) || this.items());
  }

  isNotifRoute(route: string): boolean {
    return route === '/notifications' || route === '/owner/notifications';
  }

  onLinkClick(): void {
    if (typeof window !== 'undefined' && window.innerWidth <= 820) {
      this.sidebar.setOpen(false);
    }
  }
}
