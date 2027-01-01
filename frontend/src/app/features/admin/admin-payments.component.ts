import { DatePipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface AdminPaymentItem {
  id: string;
  txRef: string;
  ownerName: string;
  ownerEmail?: string | null;
  ownerPhone?: string | null;
  listingTitle: string;
  propertyType?: string | null;
  amountEtb: number;
  currency: string;
  status: string;
  periodDays: number;
  isRenewal: boolean;
  paymentLabel: string;
  createdAtUtc: string;
  verifiedAtUtc?: string | null;
}

@Component({
  selector: 'app-admin-payments',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink],
  template: `
    <section class="pay-page">
      <div class="top-nav">
        <a class="ah-btn ah-btn-outline" routerLink="/admin/money">
          ← {{ auth.currentLang() === 'am' ? 'ወደ ገንዘብ ተመለስ' : 'Back to Money' }}
        </a>
      </div>

      <header class="page-head">
        <div>
          <h1>{{ auth.currentLang() === 'am' ? 'ክፍያዎች' : 'Payments' }}</h1>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'የቤት ማስታወቂያ ክፍያዎችን እና የሙከራ ግብይቶችን ይመልከቱ።' : 'View and manage property posting payments and demo transactions.' }}</p>
        </div>
        <span class="demo-notice">
          {{ auth.currentLang() === 'am' ? 'የሙከራ ክፍያዎች — እውነተኛ ገንዘብ አይከፈልም።' : 'Demo Payments — No real money is collected.' }}
        </span>
      </header>

      <div class="stats-grid">
        <div class="ah-card stat-card">
          <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ጠቅላላ ክፍያዎች' : 'Total Payments' }}</span>
          <strong class="stat-val">{{ filteredItems().length }}</strong>
        </div>
        <div class="ah-card stat-card">
          <span class="stat-label">{{ auth.currentLang() === 'am' ? 'የተሳኩ ክፍያዎች' : 'Successful Payments' }}</span>
          <strong class="stat-val">{{ paidCount() }}</strong>
        </div>
        <div class="ah-card stat-card">
          <span class="stat-label">{{ auth.currentLang() === 'am' ? 'በመጠባበቅ ላይ' : 'Pending Payments' }}</span>
          <strong class="stat-val">{{ pendingCount() }}</strong>
        </div>
        <div class="ah-card stat-card">
          <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ያልተሳኩ ክፍያዎች' : 'Failed Payments' }}</span>
          <strong class="stat-val">{{ failedCount() }}</strong>
        </div>
        <div class="ah-card stat-card income-card">
          <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ጠቅላላ የሙከራ ገቢ (ETB)' : 'Total Demo Income (ETB)' }}</span>
          <strong class="stat-val">{{ totalDemoIncome().toLocaleString() }} ETB</strong>
        </div>
      </div>

      <form class="ah-card filters" (ngSubmit)="applySearch()">
        <label class="field">
          <span>{{ auth.currentLang() === 'am' ? 'ከቀን' : 'From Date' }}</span>
          <input class="ah-input" type="date" name="from" [(ngModel)]="from" />
        </label>
        <label class="field">
          <span>{{ auth.currentLang() === 'am' ? 'እስከ ቀን' : 'To Date' }}</span>
          <input class="ah-input" type="date" name="to" [(ngModel)]="to" />
        </label>
        <label class="field">
          <span>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Payment Status' }}</span>
          <select class="ah-input" name="status" [(ngModel)]="status">
            <option value="">{{ auth.currentLang() === 'am' ? 'ሁሉም' : 'All' }}</option>
            <option value="Paid">{{ auth.currentLang() === 'am' ? 'ተከፍሏል' : 'Paid' }}</option>
            <option value="Pending">{{ auth.currentLang() === 'am' ? 'በመጠባበቅ ላይ' : 'Pending' }}</option>
            <option value="Failed">{{ auth.currentLang() === 'am' ? 'አልተሳካም' : 'Failed' }}</option>
          </select>
        </label>
        <label class="field">
          <span>{{ auth.currentLang() === 'am' ? 'የቤት ዓይነት' : 'Property Type' }}</span>
          <select class="ah-input" name="propertyType" [(ngModel)]="propertyType">
            <option value="">{{ auth.currentLang() === 'am' ? 'ሁሉም' : 'All' }}</option>
            <option value="ForRent">{{ auth.currentLang() === 'am' ? 'ኪራይ' : 'Rent' }}</option>
            <option value="ForSale">{{ auth.currentLang() === 'am' ? 'ሽያጭ' : 'Sale' }}</option>
            <option value="ShortTerm">{{ auth.currentLang() === 'am' ? 'አጭር ጊዜ' : 'Short-term' }}</option>
          </select>
        </label>
        <label class="field search-field">
          <span>{{ auth.currentLang() === 'am' ? 'ፈልግ' : 'Search' }}</span>
          <input class="ah-input" type="text" name="search" [(ngModel)]="searchTerm" [placeholder]="auth.currentLang() === 'am' ? 'መለያ፣ ስም ወይም ቤት...' : 'TxRef, owner, or listing...'" />
        </label>
        <div class="filter-actions">
          <button class="ah-btn ah-btn-primary" type="submit">{{ auth.currentLang() === 'am' ? 'ፈልግ' : 'Search' }}</button>
          <button class="ah-btn ah-btn-outline" type="button" (click)="resetFilters()">{{ auth.currentLang() === 'am' ? 'ዳግም አስጀምር' : 'Reset Filters' }}</button>
        </div>
      </form>

      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (selected(); as p) {
        <section class="ah-card detail-card">
          <div class="detail-head">
            <h2>{{ auth.currentLang() === 'am' ? 'የክፍያ ዝርዝር' : 'Payment Details' }}</h2>
            <button type="button" class="ah-btn ah-btn-outline" (click)="selected.set(null)">{{ auth.currentLang() === 'am' ? 'ዝጋ' : 'Close' }}</button>
          </div>
          <div class="detail-grid">
            <p><strong>{{ auth.currentLang() === 'am' ? 'የግብይት መለያ' : 'Transaction Reference' }}:</strong> <span class="mono">{{ p.txRef }}</span></p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ተጠቃሚ' : 'User / Owner' }}:</strong> {{ p.ownerName }}</p>
            @if (p.ownerEmail) {
              <p><strong>{{ auth.currentLang() === 'am' ? 'ኢሜይል' : 'Email' }}:</strong> {{ p.ownerEmail }}</p>
            }
            @if (p.ownerPhone) {
              <p><strong>{{ auth.currentLang() === 'am' ? 'ስልክ' : 'Phone' }}:</strong> {{ p.ownerPhone }}</p>
            }
            <p><strong>{{ auth.currentLang() === 'am' ? 'ቤት' : 'Listing Title' }}:</strong> {{ p.listingTitle }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'የቤት ዓይነት' : 'Property Type' }}:</strong> {{ propertyTypeLabel(p.propertyType) }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ጠቅላላ መጠን' : 'Final Amount' }}:</strong> {{ p.amountEtb.toLocaleString() }} {{ p.currency }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Payment Status' }}:</strong> <span class="ah-badge" [class.paid]="p.status === 'Paid'" [class.failed]="p.status === 'Failed'">{{ p.status }}</span></p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'የክፍያ ቀን' : 'Payment Date' }}:</strong> {{ p.createdAtUtc | date:'medium' }}</p>
          </div>
        </section>
      }

      @if (loading()) {
        <div class="ah-card empty">{{ auth.currentLang() === 'am' ? 'በመጫን ላይ...' : 'Loading payments...' }}</div>
      } @else if (pagedItems().length === 0) {
        <div class="ah-card empty">{{ auth.currentLang() === 'am' ? 'ምንም ክፍያ አልተገኘም።' : 'No payments found.' }}</div>
      } @else {
        <div class="ah-card table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ auth.currentLang() === 'am' ? 'መለያ' : 'TxRef' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ተጠቃሚ' : 'User / Owner' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ቤት' : 'Listing Title' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ዓይነት' : 'Property Type' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'መጠን (ETB)' : 'Amount (ETB)' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ቀን' : 'Date' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'እርምጃ' : 'Action' }}</th>
              </tr>
            </thead>
            <tbody>
              @for (p of pagedItems(); track p.id) {
                <tr>
                  <td class="mono" [title]="p.txRef">{{ shortRef(p.txRef) }}</td>
                  <td>{{ p.ownerName }}</td>
                  <td>{{ p.listingTitle }}</td>
                  <td>{{ propertyTypeLabel(p.propertyType) }}</td>
                  <td>{{ p.amountEtb.toLocaleString() }} {{ p.currency }}</td>
                  <td><span class="ah-badge" [class.paid]="p.status === 'Paid'" [class.failed]="p.status === 'Failed'">{{ p.status }}</span></td>
                  <td>{{ p.createdAtUtc | date:'mediumDate' }}</td>
                  <td>
                    <button type="button" class="ah-btn ah-btn-outline" (click)="selected.set(p)">
                      {{ auth.currentLang() === 'am' ? 'ዝርዝር' : 'Details' }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        @if (totalPages() > 1) {
          <div class="pager">
            <button type="button" class="ah-btn ah-btn-outline" [disabled]="page() <= 1" (click)="page.set(page() - 1)">
              {{ auth.currentLang() === 'am' ? 'ቀዳሚ' : 'Previous' }}
            </button>
            <span class="muted">{{ page() }} / {{ totalPages() }}</span>
            <button type="button" class="ah-btn ah-btn-outline" [disabled]="page() >= totalPages()" (click)="page.set(page() + 1)">
              {{ auth.currentLang() === 'am' ? 'ቀጣይ' : 'Next' }}
            </button>
          </div>
        }
      }
    </section>
  `,
  styles: [`
    .pay-page { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .top-nav { display: flex; justify-content: flex-start; }
    .page-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; flex-wrap: wrap; }
    .page-head h1 { margin: 0 0 4px; }
    .demo-notice { background: var(--ah-surface-2, rgba(166, 124, 55, 0.14)); border: 1px solid var(--ah-accent, #C5A46D); color: var(--ah-text); padding: 6px 12px; border-radius: var(--ah-radius-sm); font-size: 0.85rem; font-weight: 600; }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); }
    .stat-card { display: flex; flex-direction: column; gap: 4px; border: 1px solid var(--ah-border); }
    .income-card { border-color: var(--ah-accent, #C5A46D); }
    .stat-label { font-size: 0.82rem; color: var(--ah-text-muted); }
    .stat-val { font-size: 1.35rem; color: var(--ah-primary); }
    .filters { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); align-items: end; }
    .search-field { grid-column: span 1; }
    .filter-actions { display: flex; gap: 8px; flex-wrap: wrap; }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    th, td { text-align: left; padding: 10px 8px; border-bottom: 1px solid var(--ah-border); }
    .mono { font-family: monospace; font-size: 0.85rem; }
    .ah-badge.paid { background: var(--ah-success-bg); color: var(--ah-success); }
    .ah-badge.failed { background: var(--ah-error-bg); color: var(--ah-error); }
    .detail-card { border: 1px solid var(--ah-accent, #C5A46D); }
    .detail-head { display: flex; justify-content: space-between; align-items: center; gap: 12px; margin-bottom: 10px; }
    .detail-head h2 { margin: 0; font-size: 1.15rem; }
    .detail-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 8px; }
    .detail-grid p { margin: 0; }
    .pager { display: flex; justify-content: center; align-items: center; gap: 12px; }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .empty { color: var(--ah-text-muted); text-align: center; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminPaymentsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  from = '';
  to = '';
  status = '';
  propertyType = '';
  searchTerm = '';

  readonly items = signal<AdminPaymentItem[]>([]);
  readonly selected = signal<AdminPaymentItem | null>(null);
  readonly loading = signal(false);
  readonly err = signal('');
  readonly page = signal(1);
  private readonly pageSize = 10;

  readonly filteredItems = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    const pt = this.propertyType;
    return this.items().filter((p) => {
      if (pt && p.propertyType !== pt) return false;
      if (!q) return true;
      return (
        p.txRef.toLowerCase().includes(q) ||
        p.ownerName.toLowerCase().includes(q) ||
        p.listingTitle.toLowerCase().includes(q)
      );
    });
  });

  readonly paidCount = computed(() => this.filteredItems().filter((p) => p.status === 'Paid').length);
  readonly pendingCount = computed(() => this.filteredItems().filter((p) => p.status === 'Pending').length);
  readonly failedCount = computed(() => this.filteredItems().filter((p) => p.status === 'Failed').length);
  readonly totalDemoIncome = computed(() =>
    this.filteredItems()
      .filter((p) => p.status === 'Paid')
      .reduce((sum, p) => sum + p.amountEtb, 0)
  );

  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.filteredItems().length / this.pageSize)));
  readonly pagedItems = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredItems().slice(start, start + this.pageSize);
  });

  ngOnInit(): void {
    this.load();
  }

  applySearch(): void {
    if (this.from && this.to && this.to < this.from) {
      this.err.set(this.auth.currentLang() === 'am'
        ? 'የመጨረሻው ቀን ከመጀመሪያው ቀን ቀድሞ መሆን አይችልም።'
        : 'To Date cannot be earlier than From Date.');
      return;
    }
    this.page.set(1);
    this.load();
  }

  resetFilters(): void {
    this.from = '';
    this.to = '';
    this.status = '';
    this.propertyType = '';
    this.searchTerm = '';
    this.page.set(1);
    this.err.set('');
    this.selected.set(null);
    this.load();
  }

  load(): void {
    let params = new HttpParams();
    if (this.from) params = params.set('from', this.from);
    if (this.to) params = params.set('to', this.to);
    if (this.status) params = params.set('status', this.status);

    this.loading.set(true);
    this.err.set('');
    this.http.get<AdminPaymentItem[]>(`${API_CONFIG.baseUrl}/api/admin/payments`, { params }).subscribe({
      next: (d) => {
        this.items.set(d);
        this.loading.set(false);
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || (this.auth.currentLang() === 'am' ? 'ክፍያዎችን መጫን አልተቻለም።' : 'Could not load payments.'));
      }
    });
  }

  shortRef(ref: string): string {
    return ref.length > 14 ? `${ref.slice(0, 12)}…` : ref;
  }

  propertyTypeLabel(pt?: string | null): string {
    const am = this.auth.currentLang() === 'am';
    if (pt === 'ForRent') return am ? 'ኪራይ' : 'Rent';
    if (pt === 'ForSale') return am ? 'ሽያጭ' : 'Sale';
    if (pt === 'ShortTerm') return am ? 'አጭር ጊዜ' : 'Short-term';
    return pt || '—';
  }
}
