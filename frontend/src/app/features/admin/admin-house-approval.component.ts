import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { AdminDashboard } from '../../core/models/verification-admin.models';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-admin-house-approval',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <section class="hub">
      <header class="hub-head">
        <h1>{{ 'ADMIN_NAV.HOUSE_APPROVAL' | translate }}</h1>
        <p class="muted">{{ auth.currentLang() === 'am' ? 'ቤቶችን ከመዝገብ ምርመራ እስከ ማተም ድረስ ያለውን ሂደት ያስተዳድሩ።' : 'Manage the listing workflow from registry check to publication.' }}</p>
      </header>

      @if (loading()) {
        <div class="ah-card state-box" role="status">{{ 'COMMON.LOADING' | translate }}</div>
      } @else if (err()) {
        <div class="err-msg" role="alert">
          {{ err() }}
          <button class="ah-btn ah-btn-outline" type="button" style="margin-left: 12px;" (click)="load()">Retry</button>
        </div>
      } @else if (dashboard(); as d) {
        <div class="cards-grid">
          <a class="ah-card stage-card" routerLink="/admin/registry">
            <span class="stage-step">1</span>
            <strong class="stage-count">{{ d.pendingRegistryChecksCount ?? 0 }}</strong>
            <h2>{{ 'REGISTRY.TITLE' | translate }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'የመዝገብ ምርመራ የሚጠብቁ የተከፈሉ ቤቶች።' : 'Paid listings waiting for simulated registry check.' }}</p>
          </a>

          <a class="ah-card stage-card" routerLink="/admin/assign-checker">
            <span class="stage-step">2</span>
            <strong class="stage-count">{{ d.waitingForCheckerAssignmentCount ?? 0 }}</strong>
            <h2>{{ 'ADMIN_NAV.ASSIGN_CHECKER' | translate }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ተቆጣጣሪ ምደባ የሚጠብቁ የተረጋገጡ ቤቶች።' : 'Matched or exempt listings waiting for checker assignment.' }}</p>
          </a>

          <a class="ah-card stage-card" routerLink="/admin/listings">
            <span class="stage-step">3</span>
            <strong class="stage-count">{{ d.inspectionsAwaitingApprovalCount ?? 0 }}</strong>
            <h2>{{ 'ADMIN_NAV.LISTINGS' | translate }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'የተፈተሹ እና የመጨረሻ ማጽደቅ የሚጠብቁ ቤቶች።' : 'Inspected listings waiting for final Admin approval and publish.' }}</p>
          </a>
        </div>
      }
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .hub-head h1 { margin: 0 0 4px; }
    .muted { color: var(--ah-text-muted); margin: 0; font-size: 0.92rem; }
    .cards-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-4); }
    .stage-card { display: flex; flex-direction: column; gap: 8px; padding: var(--ah-space-5); text-decoration: none; color: inherit; cursor: pointer; border: 1px solid var(--ah-border); transition: border-color 0.15s ease, transform 0.15s ease; }
    .stage-card:hover, .stage-card:focus-visible { border-color: var(--ah-accent, #C5A46D); transform: translateY(-2px); outline: none; }
    .stage-step { display: inline-flex; align-items: center; justify-content: center; width: 28px; height: 28px; border-radius: 999px; background: var(--ah-accent, #C5A46D); color: var(--ah-primary-dark, #2E1D14); font-weight: 700; font-size: 0.85rem; }
    .stage-count { font-size: 2.2rem; line-height: 1.1; color: var(--ah-primary); }
    .stage-card h2 { margin: 0; font-size: 1.15rem; }
    .state-box { text-align: center; padding: var(--ah-space-5); color: var(--ah-text-muted); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminHouseApprovalComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  readonly loading = signal(true);
  readonly err = signal('');
  readonly dashboard = signal<AdminDashboard | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.err.set('');
    this.http.get<AdminDashboard>(`${API_CONFIG.baseUrl}/api/admin/dashboard`).subscribe({
      next: (d) => {
        this.dashboard.set(d);
        this.loading.set(false);
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || 'Could not load House Approval counts.');
      }
    });
  }
}
