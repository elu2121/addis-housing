import { Component, OnInit, inject, input, signal } from '@angular/core';
import { ActivatedRoute, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

export interface PortalNavItem {
  labelKey: string;
  route: string;
  exact?: boolean;
}

@Component({
  selector: 'app-portal-layout',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, TranslatePipe],
  template: `
    <div class="portal-shell">
      <div class="mobile-bar">
        <button type="button" class="ah-btn ah-btn-outline" (click)="open.set(!open())">
          {{ open() ? '✕' : '☰' }} {{ resolvedTitle() | translate }}
        </button>
      </div>

      <aside class="portal-sidebar ah-card" [class.open]="open()">
        <div class="sidebar-title">{{ resolvedTitle() | translate }}</div>
        <nav class="sidebar-nav">
          @for (item of resolvedItems(); track item.route) {
            <a [routerLink]="item.route"
               routerLinkActive="active"
               [routerLinkActiveOptions]="{ exact: !!item.exact }"
               (click)="open.set(false)">
              {{ item.labelKey | translate }}
            </a>
          }
        </nav>
      </aside>

      <main class="portal-content">
        <router-outlet />
      </main>
    </div>
  `,
  styles: [`
    .portal-shell { display: grid; grid-template-columns: 230px minmax(0, 1fr); gap: var(--ah-space-4); padding: var(--ah-space-4) 0; align-items: start; }
    .mobile-bar { display: none; }
    .portal-sidebar { position: sticky; top: 80px; padding: var(--ah-space-3); }
    .sidebar-title { font-weight: 700; font-size: 0.95rem; margin-bottom: var(--ah-space-3); color: var(--ah-primary); }
    .sidebar-nav { display: flex; flex-direction: column; gap: 4px; }
    .sidebar-nav a { padding: 8px 12px; border-radius: var(--ah-radius-sm); text-decoration: none; color: var(--ah-text); font-weight: 500; font-size: 0.92rem; }
    .sidebar-nav a:hover { background: var(--ah-surface-2, rgba(0,0,0,0.04)); }
    .sidebar-nav a.active { background: var(--ah-primary); color: #fff; }
    .portal-content { min-width: 0; }
    @media (max-width: 820px) {
      .portal-shell { grid-template-columns: 1fr; }
      .mobile-bar { display: block; }
      .portal-sidebar { display: none; position: static; }
      .portal-sidebar.open { display: block; }
    }
  `]
})
export class PortalLayoutComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  readonly titleKey = input<string>('NAV.DASHBOARD');
  readonly items = input<PortalNavItem[]>([]);
  readonly resolvedTitle = signal('NAV.DASHBOARD');
  readonly resolvedItems = signal<PortalNavItem[]>([]);
  readonly open = signal(false);

  ngOnInit(): void {
    const data = this.route.snapshot.data;
    this.resolvedTitle.set((data['titleKey'] as string) || this.titleKey());
    this.resolvedItems.set((data['items'] as PortalNavItem[]) || this.items());
  }
}
