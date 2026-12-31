import { Component, OnDestroy, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { filter } from 'rxjs';
import { AuthService } from './core/services/auth.service';
import { NotificationService } from './core/services/notification.service';
import { SidebarStateService } from './core/services/sidebar-state.service';
import { ThemePreference, ThemeService } from './core/services/theme.service';
import { PortalNavItem } from './shared/components/portal-layout.component';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TranslatePipe],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnDestroy {
  protected readonly auth = inject(AuthService);
  protected readonly notif = inject(NotificationService);
  protected readonly theme = inject(ThemeService);
  protected readonly sidebar = inject(SidebarStateService);
  private readonly router = inject(Router);

  protected readonly menuOpen = signal(false);
  protected readonly notifPanelOpen = signal(false);
  protected readonly currentUrl = signal(this.router.url);
  private pollTimer: ReturnType<typeof setInterval> | null = null;

  protected readonly isPortalRoute = computed(() => {
    const url = this.currentUrl().split('?')[0];
    return url.startsWith('/owner') || url.startsWith('/seeker') || url.startsWith('/checker') || url.startsWith('/admin');
  });

  protected readonly showGlobalSidebar = computed(() =>
    this.auth.isAuthenticated() && !this.isPortalRoute() && this.sidebar.open()
  );

  protected readonly roleTitleKey = computed(() => {
    if (this.auth.isAdmin()) return 'NAV.ADMIN';
    if (this.auth.isChecker()) return 'NAV.CHECKER';
    if (this.auth.isOwner()) return 'OWNER_NAV.TITLE';
    return 'NAV.DASHBOARD';
  });

  protected readonly roleItems = computed<PortalNavItem[]>(() => {
    if (this.auth.isAdmin()) {
      return [
        { labelKey: 'NAV.ADMIN', route: '/admin', exact: true },
        { labelKey: 'REGISTRY.TITLE', route: '/admin/registry', group: 'House approval' },
        { labelKey: 'ADMIN_NAV.ASSIGN_CHECKER', route: '/admin/assign-checker', group: 'House approval' },
        { labelKey: 'ADMIN_NAV.LISTINGS', route: '/admin/listings', group: 'House approval' },
        { labelKey: 'ADMIN_NAV.USERS', route: '/admin/users', group: 'People' },
        { labelKey: 'ADMIN_NAV.CHECKERS', route: '/admin/checkers', group: 'People' },
        { labelKey: 'ADMIN_NAV.VERIFICATIONS', route: '/admin/verifications', group: 'People' },
        { labelKey: 'ADMIN_NAV.ORGANIZATIONS', route: '/admin/organizations', group: 'People' },
        { labelKey: 'ADMIN_NAV.FEES', route: '/admin/fees', group: 'Money' },
        { labelKey: 'ADMIN_NAV.PAYMENTS', route: '/admin/payments', group: 'Money' },
        { labelKey: 'ADMIN_NAV.FLAGGED_PRICES', route: '/admin/flagged-prices', group: 'Money' },
        { labelKey: 'ADMIN_NAV.REPORTS', route: '/admin/reports', group: 'Problems' },
        { labelKey: 'ANALYTICS.TITLE', route: '/admin/analytics' },
        { labelKey: 'ADMIN_NAV.SYSTEM_LOG', route: '/admin/system-log', group: 'System' },
        { labelKey: 'OWNER_NAV.SETTINGS', route: '/admin/settings', group: 'System' }
      ];
    }
    if (this.auth.isChecker()) {
      return [
        { labelKey: 'NAV.CHECKER', route: '/checker', exact: true },
        { labelKey: 'NOTIF.TITLE', route: '/notifications' },
        { labelKey: 'NAV.PROFILE', route: '/profile' }
      ];
    }
    if (this.auth.isOwner()) {
      return [
        { labelKey: 'OWNER_NAV.DASHBOARD', route: '/owner/dashboard' },
        { labelKey: 'OWNER_NAV.MY_LISTINGS', route: '/owner/listings', exact: true },
        { labelKey: 'OWNER_NAV.POST_NEW', route: '/owner/listings/new' },
        { labelKey: 'OWNER_NAV.PAYMENTS', route: '/owner/payments' },
        { labelKey: 'OWNER_NAV.STAY_REQUESTS', route: '/owner/stay-requests' },
        { labelKey: 'ORG.APPLY_TITLE', route: '/owner/organization' },
        { labelKey: 'ORG.GROUP_TITLE', route: '/owner/group-requests' },
        { labelKey: 'OWNER_NAV.NOTIFICATIONS', route: '/owner/notifications' },
        { labelKey: 'OWNER_NAV.SETTINGS', route: '/owner/settings' }
      ];
    }
    return [
      { labelKey: 'SEEKER.FAVORITES', route: '/seeker/favorites' },
      { labelKey: 'REC.TITLE', route: '/seeker/recommendations' },
      { labelKey: 'NAV.HOUSING_NEEDS', route: '/seeker/needs' },
      { labelKey: 'SEEKER.MATCH_ALERTS_TITLE', route: '/seeker/matches' },
      { labelKey: 'SEEKER.MY_INQUIRIES', route: '/seeker/inquiries' },
      { labelKey: 'STAY.MY_REQUESTS', route: '/seeker/stay-requests' },
      { labelKey: 'NOTIF.TITLE', route: '/notifications' },
      { labelKey: 'NAV.PROFILE', route: '/profile' }
    ];
  });

  constructor() {
    this.router.events
      .pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe((e) => this.currentUrl.set(e.urlAfterRedirects));

    if (this.auth.isAuthenticated()) {
      this.notif.load().subscribe({ error: () => {} });
      this.pollTimer = setInterval(() => {
        if (this.auth.isAuthenticated()) {
          this.notif.load().subscribe({ error: () => {} });
        }
      }, 30_000);
    }
  }

  ngOnDestroy(): void {
    if (this.pollTimer) clearInterval(this.pollTimer);
  }

  toggleNotifPanel(): void {
    const next = !this.notifPanelOpen();
    this.notifPanelOpen.set(next);
    if (next && this.auth.isAuthenticated()) {
      this.notif.load().subscribe({ error: () => {} });
    }
  }

  openNotif(id: string, linkUrl?: string | null): void {
    this.notif.markRead(id).subscribe({ error: () => {} });
    this.notifPanelOpen.set(false);
    if (linkUrl) this.router.navigateByUrl(linkUrl);
  }

  markAllNotifRead(): void {
    this.notif.markAllRead().subscribe({ error: () => {} });
  }

  toggleMenu(): void {
    this.menuOpen.update((v) => !v);
  }

  closeMenu(): void {
    this.menuOpen.set(false);
  }

  onSidebarLinkClick(): void {
    if (typeof window !== 'undefined' && window.innerWidth <= 900) {
      this.sidebar.setOpen(false);
    }
  }

  isNotifRoute(route: string): boolean {
    return route === '/notifications' || route === '/owner/notifications';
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

  postHouse(): void {
    this.closeMenu();
    if (!this.auth.isAuthenticated()) {
      this.router.navigate(['/login'], { queryParams: { returnUrl: '/owner/listings/new' } });
      return;
    }
    if (this.auth.isOwner()) {
      this.router.navigate(['/owner/listings/new']);
      return;
    }
    const user = this.auth.currentUser();
    if (!user) return;
    const msg = this.auth.currentLang() === 'am'
      ? 'የባለቤት ሚና ወደ መለያዎ ይጨመር እና የቤት መለጠፊያ ገጽ ይከፈት?'
      : 'Add the Owner role to your account so you can post a house?';
    if (!confirm(msg)) return;
    this.auth.updateProfile({
      fullName: user.fullName,
      preferredLanguage: user.preferredLanguage || this.auth.currentLang(),
      isSeeker: user.isSeeker,
      isOwner: true
    }).subscribe({
      next: () => this.router.navigate(['/owner/listings/new']),
      error: () => {
        const errMsg = this.auth.currentLang() === 'am'
          ? 'የባለቤት ሚና መጨመር አልተቻለም። እባክዎ ከመገለጫዎ ይሞክሩ።'
          : 'Could not enable the Owner role. Please try from your Profile.';
        alert(errMsg);
      }
    });
  }
}
