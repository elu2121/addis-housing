import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface RecommendedItem {
  id: string;
  title: string;
  purpose: string;
  neighborhoodEn: string;
  neighborhoodAm: string;
  priceEtb: number;
  bedrooms: number;
  reasons: string[];
}

@Component({
  selector: 'app-seeker-recommendations',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section>
      <h1>{{ 'REC.TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'REC.PRIVACY' | translate }}</p>

      <form class="ah-card filters" (ngSubmit)="load()">
        <label class="field">
          <span>{{ 'REC.INCOME' | translate }}</span>
          <input class="ah-input" type="number" min="0" name="monthlyIncome" [(ngModel)]="monthlyIncome" placeholder="Optional" />
        </label>
        <label class="field">
          <span>{{ 'REC.PERCENT' | translate }}</span>
          <input class="ah-input" type="number" min="1" max="100" name="incomePercent" [(ngModel)]="incomePercent" />
        </label>
        <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SEARCH' | translate }}</button>
      </form>

      @if (!hasHousingNeed()) {
        <div class="ah-card empty">
          {{ 'REC.NO_NEED' | translate }}
          <a class="ah-btn ah-btn-primary" routerLink="/seeker/needs" style="margin-left: 8px;">{{ 'NAV.HOUSING_NEEDS' | translate }}</a>
        </div>
      }

      @if (suggestedMaxRent() != null) {
        <p class="meta" style="margin-bottom: 12px;">
          {{ 'REC.SUGGESTED_MAX' | translate }}: <strong>{{ suggestedMaxRent()!.toLocaleString() }} ETB</strong>
        </p>
      }

      <div class="list">
        @for (item of items(); track item.id) {
          <a class="ah-card card" [routerLink]="['/listings', item.id]">
            <div>
              <strong>{{ item.title }}</strong>
              <p class="meta">
                {{ auth.currentLang() === 'am' ? item.neighborhoodAm : item.neighborhoodEn }}
                · {{ item.priceEtb.toLocaleString() }} ETB · {{ item.bedrooms }} BR
              </p>
              <div class="reasons">
                @for (r of item.reasons; track r) {
                  <span class="ah-badge">{{ r }}</span>
                }
              </div>
            </div>
          </a>
        }
      </div>
    </section>
  `,
  styles: [`
    .subtitle { color: var(--ah-text-muted); margin-bottom: var(--ah-space-3); }
    .filters { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: var(--ah-space-3); align-items: end; margin-bottom: var(--ah-space-4); }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .card { display: block; text-decoration: none; color: inherit; }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .reasons { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 8px; }
    .empty { color: var(--ah-text-muted); margin-bottom: var(--ah-space-3); }
  `]
})
export class SeekerRecommendationsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  monthlyIncome: number | null = null;
  incomePercent = 30;
  readonly hasHousingNeed = signal(true);
  readonly suggestedMaxRent = signal<number | null>(null);
  readonly items = signal<RecommendedItem[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.post<{ hasHousingNeed: boolean; suggestedMaxRentEtb: number | null; items: RecommendedItem[] }>(
      `${API_CONFIG.baseUrl}/api/seeker/recommendations`,
      { monthlyIncome: this.monthlyIncome || null, incomePercent: this.incomePercent || 30 }
    ).subscribe({
      next: (res) => {
        this.hasHousingNeed.set(res.hasHousingNeed);
        this.suggestedMaxRent.set(res.suggestedMaxRentEtb);
        this.items.set(res.items);
      }
    });
  }
}
