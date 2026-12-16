import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { MatchAlert } from '../../core/models/seeker-owner.models';
import { AuthService } from '../../core/services/auth.service';
import { SeekerService } from '../../core/services/seeker.service';

@Component({
  selector: 'app-match-alerts',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <div class="hub-header">
      <h1>{{ 'SEEKER.MATCH_ALERTS_TITLE' | translate }}</h1>
    </div>

    @if (alerts().length === 0) {
      <div class="ah-card empty">{{ 'SEEKER.NO_MATCHES' | translate }}</div>
    } @else {
      <div class="alerts-list">
        @for (a of alerts(); track a.id) {
          <article class="ah-card alert-card">
            <div>
              <strong>{{ 'SEEKER.MATCH_FOUND' | translate }}</strong>
              <p class="params">{{ formatParams(a.parametersJson) }}</p>
            </div>
            <a class="ah-btn ah-btn-primary" [routerLink]="['/listings', a.listingId]">
              {{ 'SEEKER.VIEW_LISTING' | translate }}
            </a>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .hub-header { margin: var(--ah-space-4) 0; }
    .alerts-list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .alert-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .params { margin: var(--ah-space-1) 0 0; color: var(--ah-text-muted); font-size: 0.9rem; }
    .empty { color: var(--ah-text-muted); text-align: center; }
  `]
})
export class MatchAlertsComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly seekerService = inject(SeekerService);
  readonly alerts = signal<MatchAlert[]>([]);

  ngOnInit(): void {
    this.seekerService.getMatchAlerts().subscribe((d) => this.alerts.set(d));
  }

  formatParams(json: string): string {
    try {
      const p = JSON.parse(json) as {
        neighborhood?: string;
        maxBudgetEtb?: number;
        minBedrooms?: number;
        preferredFacilitiesMatched?: string[];
      };
      const parts: string[] = [];
      if (p.neighborhood) parts.push(p.neighborhood);
      if (p.maxBudgetEtb) parts.push(`≤ ${p.maxBudgetEtb.toLocaleString()} ETB`);
      if (p.minBedrooms) parts.push(`${p.minBedrooms}+ beds`);
      if (p.preferredFacilitiesMatched?.length) {
        parts.push(`+ ${p.preferredFacilitiesMatched.join(', ')}`);
      }
      return parts.join(' · ');
    } catch {
      return '';
    }
  }
}
