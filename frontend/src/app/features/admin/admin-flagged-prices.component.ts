import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface PriceFlagItem {
  id: string;
  listingId: string;
  listingTitle: string;
  ownerName: string;
  oldPrice?: number | null;
  newPrice?: number | null;
  median?: number | null;
  reason: string;
  createdAtUtc: string;
}

@Component({
  selector: 'app-admin-flagged-prices',
  standalone: true,
  imports: [DatePipe, TranslatePipe],
  template: `
    <section>
      <h1>{{ 'ADMIN_NAV.FLAGGED_PRICES' | translate }}</h1>
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (items().length === 0) {
        <div class="ah-card empty">{{ 'PRICE_CHECK.NO_FLAGS' | translate }}</div>
      } @else {
        <div class="list">
          @for (item of items(); track item.id) {
            <article class="ah-card row">
              <div>
                <strong>{{ item.listingTitle }}</strong> · <span>{{ item.ownerName }}</span>
                <p class="meta">
                  Old: {{ item.oldPrice != null ? item.oldPrice.toLocaleString() + ' ETB' : '—' }}
                  · New: {{ item.newPrice != null ? item.newPrice.toLocaleString() + ' ETB' : '—' }}
                  · Median: {{ item.median != null ? item.median.toLocaleString() + ' ETB' : '—' }}
                </p>
                <p class="meta">{{ item.reason }} · {{ item.createdAtUtc | date:'mediumDate' }}</p>
              </div>
              <button class="ah-btn ah-btn-primary" type="button" (click)="review(item.listingId)">
                {{ 'PRICE_CHECK.MARK_REVIEWED' | translate }}
              </button>
            </article>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); margin-top: var(--ah-space-3); }
    .row { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .empty { color: var(--ah-text-muted); text-align: center; margin-top: var(--ah-space-3); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminFlaggedPricesComponent implements OnInit {
  private readonly http = inject(HttpClient);
  readonly items = signal<PriceFlagItem[]>([]);
  readonly err = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.get<PriceFlagItem[]>(`${API_CONFIG.baseUrl}/api/admin/price-flags`).subscribe({
      next: (d) => this.items.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load flagged prices.')
    });
  }

  review(listingId: string): void {
    this.http.post(`${API_CONFIG.baseUrl}/api/admin/price-flags/${listingId}/review`, {}).subscribe({
      next: () => this.load(),
      error: (e) => this.err.set(e?.error?.detail || 'Could not mark reviewed.')
    });
  }
}
