import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface PeriodRow {
  period: string;
  rentPosted: number;
  rentRejected: number;
  rentIncomeEtb: number;
  salePosted: number;
  saleRejected: number;
  saleIncomeEtb: number;
  shortTermPosted: number;
  shortTermRejected: number;
  shortTermIncomeEtb: number;
  totalPosted: number;
  totalRejected: number;
  totalIncomeEtb: number;
}

interface AnalyticsResponse {
  totalListings: number;
  postingFeeIncomeEtb: number;
  paymentLabel: string;
  averagePriceEtb: number | null;
  medianPriceEtb: number | null;
  byStatus: { status: string; count: number }[];
  byNeighborhood: { nameEn: string; nameAm: string; count: number }[];
}

@Component({
  selector: 'app-admin-analytics',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="analytics">
      <div class="header">
        <h1>{{ 'ANALYTICS.TITLE' | translate }}</h1>
        <button class="ah-btn ah-btn-outline" type="button" (click)="exportCsv()" [disabled]="!data()">
          {{ 'ANALYTICS.EXPORT_CSV' | translate }}
        </button>
      </div>

      <form class="ah-card filters" (ngSubmit)="load()">
        <label class="field">
          <span>{{ 'ANALYTICS.FROM' | translate }}</span>
          <input class="ah-input" type="date" name="from" [(ngModel)]="from" />
        </label>
        <label class="field">
          <span>{{ 'ANALYTICS.TO' | translate }}</span>
          <input class="ah-input" type="date" name="to" [(ngModel)]="to" />
        </label>
        <label class="field">
          <span>{{ 'LISTINGS.PURPOSE' | translate }}</span>
          <select class="ah-input" name="purpose" [(ngModel)]="purpose">
            <option value="">{{ 'LISTINGS.ALL' | translate }}</option>
            <option value="ForRent">{{ 'LISTINGS.FOR_RENT' | translate }}</option>
            <option value="ForSale">{{ 'LISTINGS.FOR_SALE' | translate }}</option>
            <option value="ShortTerm">{{ 'LISTINGS.SHORT_TERM' | translate }}</option>
          </select>
        </label>
        <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SEARCH' | translate }}</button>
      </form>

      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (data(); as d) {
        <div class="kpis">
          <div class="ah-card kpi">
            <span class="num">{{ d.totalListings.toLocaleString() }}</span>
            <span class="lbl">{{ 'ANALYTICS.TOTAL' | translate }}</span>
          </div>
          <div class="ah-card kpi">
            <span class="num">{{ d.postingFeeIncomeEtb.toLocaleString() }} ETB</span>
            <span class="lbl">{{ 'ANALYTICS.INCOME' | translate }} ({{ d.paymentLabel }})</span>
          </div>
          <div class="ah-card kpi">
            <span class="num">{{ d.averagePriceEtb != null ? (d.averagePriceEtb.toLocaleString() + ' ETB') : ('ANALYTICS.NOT_ENOUGH' | translate) }}</span>
            <span class="lbl">{{ 'ANALYTICS.AVG_PRICE' | translate }}</span>
          </div>
          <div class="ah-card kpi">
            <span class="num">{{ d.medianPriceEtb != null ? (d.medianPriceEtb.toLocaleString() + ' ETB') : ('ANALYTICS.NOT_ENOUGH' | translate) }}</span>
            <span class="lbl">{{ 'ANALYTICS.MEDIAN_PRICE' | translate }}</span>
          </div>
        </div>

        <div class="tables">
          <div class="ah-card">
            <h3>{{ 'ANALYTICS.BY_STATUS' | translate }}</h3>
            @for (row of d.byStatus; track row.status) {
              <div class="bar-row">
                <span>{{ row.status }}</span>
                <div class="bar-track"><div class="bar-fill" [style.width.%]="d.totalListings ? (row.count / d.totalListings) * 100 : 0"></div></div>
                <strong>{{ row.count }}</strong>
              </div>
            }
          </div>
          <div class="ah-card">
            <h3>{{ 'ANALYTICS.BY_NEIGHBORHOOD' | translate }}</h3>
            @for (row of d.byNeighborhood; track row.nameEn) {
              <div class="bar-row">
                <span>{{ auth.currentLang() === 'am' ? row.nameAm : row.nameEn }}</span>
                <div class="bar-track"><div class="bar-fill" [style.width.%]="d.totalListings ? (row.count / d.totalListings) * 100 : 0"></div></div>
                <strong>{{ row.count }}</strong>
              </div>
            }
          </div>
        </div>

        <div class="ah-card" style="margin-top: var(--ah-space-4);">
          <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;margin-bottom:12px;">
            <h3 style="margin:0;">{{ auth.currentLang() === 'am' ? 'ሳምንታዊ / ወርሃዊ ስታቲስቲክስ (የሙከራ ገቢ)' : 'Weekly / Monthly Statistics (Demo income)' }}</h3>
            <div style="display:flex;gap:8px;flex-wrap:wrap;">
              <button type="button" class="ah-btn" [class.ah-btn-primary]="groupBy() === 'weekly'" [class.ah-btn-outline]="groupBy() !== 'weekly'" (click)="setGroupBy('weekly')">{{ auth.currentLang() === 'am' ? 'ሳምንታዊ' : 'Weekly' }}</button>
              <button type="button" class="ah-btn" [class.ah-btn-primary]="groupBy() === 'monthly'" [class.ah-btn-outline]="groupBy() !== 'monthly'" (click)="setGroupBy('monthly')">{{ auth.currentLang() === 'am' ? 'ወርሃዊ' : 'Monthly' }}</button>
              <button type="button" class="ah-btn ah-btn-outline" (click)="exportPeriodsCsv()" [disabled]="periodRows().length === 0">{{ 'ANALYTICS.EXPORT_CSV' | translate }}</button>
            </div>
          </div>
          @if (periodRows().length === 0) {
            <p style="color: var(--ah-text-muted); margin: 0;">{{ auth.currentLang() === 'am' ? 'ምንም መረጃ የለም።' : 'No data available.' }}</p>
          } @else {
            <div style="overflow-x:auto;">
              <table style="width:100%;border-collapse:collapse;font-size:0.88rem;">
                <thead>
                  <tr>
                    <th style="text-align:left;padding:6px;border-bottom:1px solid var(--ah-border);">{{ auth.currentLang() === 'am' ? 'ጊዜ' : 'Period' }}</th>
                    <th style="text-align:right;padding:6px;border-bottom:1px solid var(--ah-border);">{{ auth.currentLang() === 'am' ? 'ኪራይ (ተለጠፈ/ተመለሰ/ገቢ)' : 'Rent (Posted / Rej / ETB)' }}</th>
                    <th style="text-align:right;padding:6px;border-bottom:1px solid var(--ah-border);">{{ auth.currentLang() === 'am' ? 'ሽያጭ (ተለጠፈ/ተመለሰ/ገቢ)' : 'Sale (Posted / Rej / ETB)' }}</th>
                    <th style="text-align:right;padding:6px;border-bottom:1px solid var(--ah-border);">{{ auth.currentLang() === 'am' ? 'አጭር ቆይታ (ተለጠፈ/ተመለሰ/ገቢ)' : 'Short-term (Posted / Rej / ETB)' }}</th>
                    <th style="text-align:right;padding:6px;border-bottom:1px solid var(--ah-border);">{{ auth.currentLang() === 'am' ? 'ጠቅላላ (ተለጠፈ/ተመለሰ/ገቢ)' : 'Total (Posted / Rej / ETB)' }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (r of periodRows(); track r.period) {
                    <tr>
                      <td style="padding:6px;border-bottom:1px solid var(--ah-border);"><strong>{{ r.period }}</strong></td>
                      <td style="text-align:right;padding:6px;border-bottom:1px solid var(--ah-border);">{{ r.rentPosted }} / {{ r.rentRejected }} / {{ r.rentIncomeEtb.toLocaleString() }}</td>
                      <td style="text-align:right;padding:6px;border-bottom:1px solid var(--ah-border);">{{ r.salePosted }} / {{ r.saleRejected }} / {{ r.saleIncomeEtb.toLocaleString() }}</td>
                      <td style="text-align:right;padding:6px;border-bottom:1px solid var(--ah-border);">{{ r.shortTermPosted }} / {{ r.shortTermRejected }} / {{ r.shortTermIncomeEtb.toLocaleString() }}</td>
                      <td style="text-align:right;padding:6px;border-bottom:1px solid var(--ah-border);"><strong>{{ r.totalPosted }} / {{ r.totalRejected }} / {{ r.totalIncomeEtb.toLocaleString() }}</strong></td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: var(--ah-space-3); margin-bottom: var(--ah-space-3); }
    .filters { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); align-items: end; margin-bottom: var(--ah-space-4); }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .kpis { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: var(--ah-space-3); margin-bottom: var(--ah-space-4); }
    .kpi { display: flex; flex-direction: column; gap: 4px; text-align: center; padding: var(--ah-space-4); }
    .num { font-size: 1.4rem; font-weight: 700; color: var(--ah-primary); }
    .lbl { font-size: 0.82rem; color: var(--ah-text-muted); }
    .tables { display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: var(--ah-space-4); }
    .bar-row { display: grid; grid-template-columns: 120px 1fr 36px; gap: 8px; align-items: center; margin: 8px 0; font-size: 0.88rem; }
    .bar-track { background: rgba(0,0,0,0.08); border-radius: 4px; height: 10px; overflow: hidden; }
    .bar-fill { background: var(--ah-primary); height: 100%; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class AdminAnalyticsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  from = '';
  to = '';
  purpose = '';
  readonly data = signal<AnalyticsResponse | null>(null);
  readonly groupBy = signal<'weekly' | 'monthly'>('monthly');
  readonly periodRows = signal<PeriodRow[]>([]);
  readonly err = signal('');

  ngOnInit(): void {
    this.load();
    this.loadPeriods();
  }

  setGroupBy(mode: 'weekly' | 'monthly'): void {
    this.groupBy.set(mode);
    this.loadPeriods();
  }

  loadPeriods(): void {
    this.http.get<{ rows: PeriodRow[] }>(`${API_CONFIG.baseUrl}/api/admin/analytics/periods?groupBy=${this.groupBy()}`).subscribe({
      next: (res) => this.periodRows.set(res.rows ?? []),
      error: () => this.periodRows.set([])
    });
  }

  exportPeriodsCsv(): void {
    const header = 'Period,RentPosted,RentRejected,RentDemoIncomeETB,SalePosted,SaleRejected,SaleDemoIncomeETB,ShortTermPosted,ShortTermRejected,ShortTermDemoIncomeETB,TotalPosted,TotalRejected,TotalDemoIncomeETB';
    const lines = this.periodRows().map((r) =>
      [r.period, r.rentPosted, r.rentRejected, r.rentIncomeEtb, r.salePosted, r.saleRejected, r.saleIncomeEtb, r.shortTermPosted, r.shortTermRejected, r.shortTermIncomeEtb, r.totalPosted, r.totalRejected, r.totalIncomeEtb].join(',')
    );
    const blob = new Blob(['\uFEFF' + [header, ...lines].join('\n')], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `statistics-${this.groupBy()}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }

  load(): void {
    let params = new HttpParams();
    if (this.from) params = params.set('from', this.from);
    if (this.to) params = params.set('to', this.to);
    if (this.purpose) params = params.set('purpose', this.purpose);
    this.err.set('');
    this.http.get<AnalyticsResponse>(`${API_CONFIG.baseUrl}/api/admin/analytics`, { params }).subscribe({
      next: (res) => this.data.set(res),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load analytics.')
    });
  }

  exportCsv(): void {
    const d = this.data();
    if (!d) return;
    const rows = [
      ['Neighborhood (EN)', 'Neighborhood (AM)', 'Listings'],
      ...d.byNeighborhood.map((r) => [r.nameEn, r.nameAm, String(r.count)])
    ];
    const csv = '\uFEFF' + rows.map((r) => r.map((v) => `"${v.replace(/"/g, '""')}"`).join(',')).join('\r\n');
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'addis-housing-analytics.csv';
    a.click();
    URL.revokeObjectURL(url);
  }
}
