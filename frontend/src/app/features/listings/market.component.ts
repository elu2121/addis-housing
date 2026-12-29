import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface MarketRow {
  neighborhoodEn: string;
  neighborhoodAm: string;
  purpose: string;
  bedrooms: number;
  count: number;
  status: string;
  averagePriceEtb: number | null;
  medianPriceEtb: number | null;
}

@Component({
  selector: 'app-market',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="market-page">
      <h1>{{ 'MARKET.TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'MARKET.DESC' | translate }}</p>

      <div class="ah-card filters">
        <select class="ah-input" [(ngModel)]="purpose" (ngModelChange)="load()">
          <option value="">{{ 'LISTINGS.ALL' | translate }}</option>
          <option value="ForRent">{{ 'LISTINGS.FOR_RENT' | translate }}</option>
          <option value="ForSale">{{ 'LISTINGS.FOR_SALE' | translate }}</option>
          <option value="ShortTerm">{{ 'LISTINGS.SHORT_TERM' | translate }}</option>
        </select>
      </div>

      @if (rows().length === 0) {
        <div class="ah-card empty">{{ 'ANALYTICS.NOT_ENOUGH' | translate }}</div>
      } @else {
        <div class="ah-card table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ 'LISTINGS.NEIGHBORHOOD' | translate }}</th>
                <th>{{ 'LISTINGS.PURPOSE' | translate }}</th>
                <th>{{ 'LISTINGS.BEDS' | translate }}</th>
                <th>{{ 'ANALYTICS.TOTAL' | translate }}</th>
                <th>{{ 'ANALYTICS.MEDIAN_PRICE' | translate }}</th>
                <th>{{ 'ANALYTICS.AVG_PRICE' | translate }}</th>
              </tr>
            </thead>
            <tbody>
              @for (r of rows(); track $index) {
                <tr>
                  <td>{{ auth.currentLang() === 'am' ? r.neighborhoodAm : r.neighborhoodEn }}</td>
                  <td>{{ r.purpose }}</td>
                  <td>{{ r.bedrooms }}</td>
                  <td>{{ r.count }}</td>
                  <td>{{ r.medianPriceEtb != null ? (r.medianPriceEtb.toLocaleString() + ' ETB') : ('ANALYTICS.NOT_ENOUGH' | translate) }}</td>
                  <td>{{ r.averagePriceEtb != null ? (r.averagePriceEtb.toLocaleString() + ' ETB') : ('ANALYTICS.NOT_ENOUGH' | translate) }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>
  `,
  styles: [`
    .market-page { max-width: 960px; margin: var(--ah-space-4) auto; }
    .subtitle { color: var(--ah-text-muted); margin-bottom: var(--ah-space-3); }
    .filters { margin-bottom: var(--ah-space-4); max-width: 240px; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    th, td { text-align: left; padding: 10px 8px; border-bottom: 1px solid var(--ah-border); }
    .empty { color: var(--ah-text-muted); text-align: center; }
  `]
})
export class MarketComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);
  purpose = '';
  readonly rows = signal<MarketRow[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    let params = new HttpParams();
    if (this.purpose) params = params.set('purpose', this.purpose);
    this.http.get<MarketRow[]>(`${API_CONFIG.baseUrl}/api/market`, { params }).subscribe({
      next: (d) => this.rows.set(d)
    });
  }
}
