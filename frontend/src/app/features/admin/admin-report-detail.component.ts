import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface StatCard { label: string; value: string | number; }
interface BarItem { label: string; count: number; pct: number; }

@Component({
  selector: 'app-admin-report-detail',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <section class="hub">
      <div class="top-nav no-print">
        <a class="ah-btn ah-btn-outline" routerLink="/admin/analytics">
          ← {{ auth.currentLang() === 'am' ? 'ወደ ሪፖርቶች ተመለስ' : 'Back to Reports & Analysis' }}
        </a>
        <div style="display:flex;gap:8px;flex-wrap:wrap;">
          <button type="button" class="ah-btn ah-btn-outline" [disabled]="filteredRows().length === 0" (click)="exportCsv()">{{ auth.currentLang() === 'am' ? 'CSV አውርድ' : 'Export CSV' }}</button>
          <button type="button" class="ah-btn ah-btn-primary" (click)="exportPdf()">{{ auth.currentLang() === 'am' ? 'PDF አትም' : 'Print / Save PDF' }}</button>
        </div>
      </div>

      <header class="hub-head">
        <div>
          <h1>{{ reportTitle() }}</h1>
          <p class="muted">{{ reportSubtitle() }}</p>
          @if (startDate || endDate) {
            <p class="muted print-range">{{ auth.currentLang() === 'am' ? 'የቀን ክልል' : 'Date range' }}: {{ startDate || '—' }} → {{ endDate || '—' }}</p>
          }
        </div>
        @if (notice()) {
          <span class="notice-badge">{{ notice() }}</span>
        }
      </header>

      <div class="ah-card filters no-print">
        <select class="ah-input" style="max-width:170px;" [ngModel]="rangeMode()" (ngModelChange)="setRange($event)">
          <option value="all">{{ auth.currentLang() === 'am' ? 'ሁሉም ጊዜ' : 'All Time' }}</option>
          <option value="week">{{ auth.currentLang() === 'am' ? 'ይህ ሳምንት' : 'This Week' }}</option>
          <option value="month">{{ auth.currentLang() === 'am' ? 'ይህ ወር' : 'This Month' }}</option>
          <option value="custom">{{ auth.currentLang() === 'am' ? 'የተመረጠ ቀን' : 'Custom Date Range' }}</option>
        </select>
        @if (rangeMode() === 'custom') {
          <input class="ah-input" style="max-width:160px;" type="date" [(ngModel)]="startDate" (change)="validateDates()" />
          <input class="ah-input" style="max-width:160px;" type="date" [(ngModel)]="endDate" (change)="validateDates()" />
        }
        <input class="ah-input" style="max-width:240px;" type="text" [(ngModel)]="searchTerm" [placeholder]="auth.currentLang() === 'am' ? 'ፈልግ...' : 'Search...'" />
      </div>

      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (!loading() && !err()) {
        <div class="stats-grid">
          @for (c of summaryCards(); track c.label) {
            <div class="ah-card stat-card">
              <span class="stat-label">{{ c.label }}</span>
              <strong class="stat-val">{{ c.value }}</strong>
            </div>
          }
        </div>

        @if (chartBars().length > 0) {
          <section class="ah-card">
            <h2 class="chart-title">{{ chartTitle() }}</h2>
            <div class="bar-list">
              @for (b of chartBars(); track b.label) {
                <div class="bar-row">
                  <span class="bar-label">{{ b.label }}</span>
                  <div class="bar-track">
                    <div class="bar-fill" [style.width.%]="b.pct"></div>
                  </div>
                  <strong class="bar-count">{{ b.count }}</strong>
                </div>
              }
            </div>
          </section>
        }
      }

      @if (loading()) {
        <div class="ah-card muted">{{ auth.currentLang() === 'am' ? 'በመጫን ላይ...' : 'Loading report data...' }}</div>
      } @else if (!err() && filteredRows().length === 0) {
        <div class="ah-card muted">{{ auth.currentLang() === 'am' ? 'ምንም መረጃ አልተገኘም።' : 'No records found for this report.' }}</div>
      } @else if (!err()) {
        <div class="ah-card table-wrap">
          <table>
            <thead>
              <tr>
                @for (col of columns(); track col) {
                  <th>{{ col }}</th>
                }
              </tr>
            </thead>
            <tbody>
              @for (r of filteredRows(); track $index) {
                <tr>
                  @for (col of columns(); track col) {
                    <td>{{ r[col] ?? '—' }}</td>
                  }
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .top-nav { display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap; }
    .hub-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; flex-wrap: wrap; }
    .hub-head h1 { margin: 0 0 4px; }
    .print-range { font-size: 0.85rem; margin-top: 4px; }
    .notice-badge { background: var(--ah-surface-2, rgba(166,124,55,0.14)); border: 1px solid var(--ah-accent, #C5A46D); padding: 6px 12px; border-radius: var(--ah-radius-sm); font-size: 0.85rem; font-weight: 600; }
    .filters { display: flex; gap: 10px; flex-wrap: wrap; align-items: center; }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); }
    .stat-card { display: flex; flex-direction: column; gap: 4px; border: 1px solid var(--ah-border); }
    .stat-label { font-size: 0.82rem; color: var(--ah-text-muted); }
    .stat-val { font-size: 1.35rem; color: var(--ah-primary); }
    .chart-title { margin: 0 0 12px; font-size: 1rem; color: var(--ah-primary); }
    .bar-list { display: flex; flex-direction: column; gap: 8px; }
    .bar-row { display: grid; grid-template-columns: 140px 1fr 48px; align-items: center; gap: 10px; font-size: 0.88rem; }
    .bar-label { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .bar-track { height: 14px; background: var(--ah-surface-2, rgba(166,124,55,0.12)); border-radius: 999px; overflow: hidden; }
    .bar-fill { height: 100%; background: var(--ah-primary, #A67C37); border-radius: 999px; }
    .bar-count { text-align: right; color: var(--ah-primary); }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.88rem; }
    th, td { text-align: left; padding: 8px; border-bottom: 1px solid var(--ah-border); }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    @media (max-width: 600px) { .bar-row { grid-template-columns: 100px 1fr 36px; } }
    @media print { .no-print { display: none !important; } .ah-card { box-shadow: none !important; border: 1px solid #ccc; break-inside: avoid; } }
  `]
})
export class AdminReportDetailComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly route = inject(ActivatedRoute);
  protected readonly auth = inject(AuthService);

  readonly reportType = signal('property');
  readonly rawRows = signal<Array<Record<string, any>>>([]);
  readonly columns = signal<string[]>([]);
  readonly loading = signal(false);
  readonly err = signal('');
  readonly rangeMode = signal<'all' | 'week' | 'month' | 'custom'>('all');
  startDate = '';
  endDate = '';
  searchTerm = '';

  readonly reportTitle = computed(() => {
    const am = this.auth.currentLang() === 'am';
    switch (this.reportType()) {
      case 'income': return am ? 'የገቢ ሪፖርቶች' : 'Income Reports';
      case 'users': return am ? 'የተጠቃሚ ሪፖርቶች' : 'User Reports';
      case 'checkers': return am ? 'የአረጋጋጭ አፈጻጸም' : 'Checker Performance';
      case 'posters': return am ? 'የአስመዝጋቢ ሪፖርቶች' : 'Listing Poster Reports';
      case 'registry': return am ? 'የምዝገባ ማረጋገጫ ሪፖርቶች' : 'Registry Verification Reports';
      case 'complaints': return am ? 'የቅሬታ ሪፖርቶች' : 'Complaints Reports';
      default: return am ? 'የቤት ሪፖርቶች' : 'Property Reports';
    }
  });

  readonly reportSubtitle = computed(() =>
    this.auth.currentLang() === 'am'
      ? 'ከእውነተኛ የውሂብ ጎታ መዝገቦች የተገኘ ሪፖርት።'
      : 'Live data from existing Addis Housing database records.'
  );

  readonly notice = computed(() => {
    const t = this.reportType();
    if (t === 'income') return 'Demo Income — Simulated payments, no real money collected.';
    if (t === 'registry') return 'Simulated Registry Report — This is a demonstration system, not an official government registry.';
    return '';
  });

  readonly filteredRows = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    return this.rawRows().filter((row) => {
      if (this.startDate && row['Date'] && row['Date'] < this.startDate) return false;
      if (this.endDate && row['Date'] && row['Date'] > this.endDate) return false;
      if (!q) return true;
      return Object.values(row).some((v) => String(v ?? '').toLowerCase().includes(q));
    });
  });

  readonly summaryCards = computed<StatCard[]>(() => {
    const rows = this.filteredRows();
    const t = this.reportType();
    if (t === 'income') {
      const paid = rows.filter((r) => r['Status'] === 'Paid');
      const totalIncome = paid.reduce((s, r) => s + Number(r['Amount'] || 0), 0);
      return [
        { label: 'Total Successful Payments', value: paid.length },
        { label: 'Total Demo Income (ETB)', value: `${totalIncome.toLocaleString()} ETB` },
        { label: 'Pending Payments', value: rows.filter((r) => r['Status'] === 'Pending').length },
        { label: 'Failed Payments', value: rows.filter((r) => r['Status'] === 'Failed').length }
      ];
    }
    if (t === 'users') {
      return [
        { label: 'Total Users', value: rows.length },
        { label: 'Active Users', value: rows.filter((r) => r['Status'] === 'Active').length },
        { label: 'Inactive Users', value: rows.filter((r) => r['Status'] === 'Inactive').length },
        { label: 'Both (Owner & Seeker)', value: rows.filter((r) => r['Type'] === 'Both').length }
      ];
    }
    if (t === 'checkers') {
      return [
        { label: 'Total Assignments', value: rows.length },
        { label: 'Pending Inspections', value: rows.filter((r) => r['Status'] === 'Assigned').length },
        { label: 'Completed Inspections', value: rows.filter((r) => r['Status'] !== 'Assigned').length }
      ];
    }
    if (t === 'posters') {
      return [
        { label: 'Total Listings', value: rows.length },
        { label: 'Owner Listings', value: rows.filter((r) => r['PosterType'] === 'Owner').length },
        { label: 'Agent Listings', value: rows.filter((r) => r['PosterType'] === 'Agent').length }
      ];
    }
    if (t === 'registry') {
      return [
        { label: 'Total Checks', value: rows.length },
        { label: 'Match', value: rows.filter((r) => r['Registry'] === 'Match').length },
        { label: 'Mismatch', value: rows.filter((r) => r['Registry'] === 'Mismatch').length },
        { label: 'Not Found', value: rows.filter((r) => r['Registry'] === 'NotFound').length },
        { label: 'Skipped Trusted Org', value: rows.filter((r) => r['Registry'] === 'SkippedTrustedOrg').length }
      ];
    }
    if (t === 'complaints') {
      return [
        { label: 'Total Complaints', value: rows.length },
        { label: 'Open', value: rows.filter((r) => r['Status'] === 'Open').length },
        { label: 'Reviewed', value: rows.filter((r) => r['Status'] === 'Reviewed').length },
        { label: 'Resolved', value: rows.filter((r) => r['Status'] === 'Resolved').length },
        { label: 'Rejected', value: rows.filter((r) => r['Status'] === 'Rejected').length },
        { label: 'Closed', value: rows.filter((r) => r['Status'] === 'Closed').length }
      ];
    }
    return [
      { label: 'Total Listings', value: rows.length },
      { label: 'Published', value: rows.filter((r) => r['Status'] === 'Approved').length },
      { label: 'Pending', value: rows.filter((r) => r['Status'] === 'Pending').length },
      { label: 'Rejected', value: rows.filter((r) => r['Status'] === 'Rejected').length },
      { label: 'Suspended', value: rows.filter((r) => r['Status'] === 'Suspended').length }
    ];
  });

  readonly chartTitle = computed(() => {
    switch (this.reportType()) {
      case 'income': return 'Payments by Status';
      case 'users': return 'Users by Account Type';
      case 'checkers': return 'Inspections by Status';
      case 'posters': return 'Listings by Poster Type';
      case 'registry': return 'Registry Results by Status';
      case 'complaints': return 'Complaints by Status';
      default: return 'Listings by Status';
    }
  });

  readonly chartBars = computed<BarItem[]>(() => {
    const t = this.reportType();
    const key = t === 'users' ? 'Type' : t === 'posters' ? 'PosterType' : t === 'registry' ? 'Registry' : 'Status';
    const counts = new Map<string, number>();
    for (const r of this.filteredRows()) {
      const k = String(r[key] || '—');
      counts.set(k, (counts.get(k) || 0) + 1);
    }
    const max = Math.max(1, ...counts.values());
    return Array.from(counts.entries())
      .sort((a, b) => b[1] - a[1])
      .map(([label, count]) => ({ label, count, pct: Math.round((count / max) * 100) }));
  });

  ngOnInit(): void {
    const type = this.route.snapshot.paramMap.get('type') || 'property';
    this.reportType.set(type);
    this.load(type);
  }

  setRange(mode: 'all' | 'week' | 'month' | 'custom'): void {
    this.rangeMode.set(mode);
    const now = new Date();
    if (mode === 'all') {
      this.startDate = '';
      this.endDate = '';
    } else if (mode === 'week') {
      const start = new Date(now);
      start.setDate(now.getDate() - 7);
      this.startDate = start.toISOString().slice(0, 10);
      this.endDate = now.toISOString().slice(0, 10);
    } else if (mode === 'month') {
      const start = new Date(now.getFullYear(), now.getMonth(), 1);
      this.startDate = start.toISOString().slice(0, 10);
      this.endDate = now.toISOString().slice(0, 10);
    }
    this.err.set('');
  }

  validateDates(): void {
    if (this.startDate && this.endDate && this.endDate < this.startDate) {
      this.err.set('End Date cannot be earlier than Start Date.');
    } else {
      this.err.set('');
    }
  }

  private load(type: string): void {
    this.loading.set(true);
    this.err.set('');
    const base = API_CONFIG.baseUrl;

    if (type === 'income') {
      this.columns.set(['TxRef', 'Payer', 'Listing', 'PropertyType', 'Amount', 'Status', 'Date']);
      this.http.get<any[]>(`${base}/api/admin/payments`).subscribe({
        next: (d) => this.finish(d.map((p) => ({
          TxRef: p.txRef, Payer: p.ownerName, Listing: p.listingTitle,
          PropertyType: p.propertyType || '—', Amount: p.amountEtb,
          Status: p.status, Date: (p.createdAtUtc || '').slice(0, 10)
        }))),
        error: (e) => this.fail(e)
      });
    } else if (type === 'users') {
      this.columns.set(['User', 'Email', 'Phone', 'Type', 'Status', 'Listings', 'Date']);
      this.http.get<any[]>(`${base}/api/admin/users`).subscribe({
        next: (d) => this.finish(d.map((u) => ({
          User: u.fullName, Email: u.email || '—', Phone: u.phone || '—',
          Type: u.isOwner && u.isSeeker ? 'Both' : (u.isOwner ? 'Owner' : (u.isSeeker ? 'Seeker' : '—')),
          Status: u.isActive ? 'Active' : 'Inactive', Listings: u.listingsCount,
          Date: (u.createdAtUtc || '').slice(0, 10)
        }))),
        error: (e) => this.fail(e)
      });
    } else if (type === 'checkers') {
      this.columns.set(['Checker', 'Area', 'Listing', 'Status', 'DaysPending', 'Date']);
      this.http.get<any[]>(`${base}/api/admin/checker-problems`).subscribe({
        next: (d) => this.finish(d.map((i) => ({
          Checker: i.checkerName, Area: i.checkerArea || '—', Listing: i.listingTitle,
          Status: i.status, DaysPending: i.daysPending, Date: (i.createdAtUtc || '').slice(0, 10)
        }))),
        error: (e) => this.fail(e)
      });
    } else if (type === 'complaints') {
      this.columns.set(['ID', 'Complainant', 'Reason', 'Listing', 'Status', 'Date']);
      this.http.get<any[]>(`${base}/api/admin/reports/all`).subscribe({
        next: (d) => this.finish(d.map((r) => ({
          ID: String(r.id).slice(0, 8), Complainant: r.reporterName, Reason: r.reason,
          Listing: r.listingTitle, Status: r.status, Date: (r.createdAtUtc || '').slice(0, 10)
        }))),
        error: (e) => this.fail(e)
      });
    } else {
      this.columns.set(['Title', 'Location', 'Purpose', 'PosterType', 'Status', 'Registry', 'Date']);
      this.http.get<any[]>(`${base}/api/admin/listings`).subscribe({
        next: (d) => this.finish(d.map((l) => ({
          Title: l.title, Location: l.neighborhood || '—', Purpose: l.purpose || '—',
          PosterType: l.posterType || 'Owner', Status: l.status || '—',
          Registry: l.registryStatus || '—', Date: (l.createdAtUtc || '').slice(0, 10)
        }))),
        error: (e) => this.fail(e)
      });
    }
  }

  private finish(rows: Array<Record<string, any>>): void {
    this.rawRows.set(rows);
    this.loading.set(false);
  }

  private fail(e: any): void {
    this.loading.set(false);
    this.err.set(e?.error?.detail || 'Could not load report data.');
  }

  exportCsv(): void {
    const cols = this.columns();
    const rows = this.filteredRows();
    if (rows.length === 0) return;
    const csv = [
      cols.join(','),
      ...rows.map((r) => cols.map((c) => `"${String(r[c] ?? '').replace(/"/g, '""')}"`).join(','))
    ].join('\n');
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `${this.reportType()}-report.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }

  exportPdf(): void {
    window.print();
  }
}
