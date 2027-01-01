import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface CheckerInspectionRow {
  id: string;
  checkerId: string;
  checkerName: string;
  checkerEmail?: string | null;
  checkerPhone?: string | null;
  checkerActive: boolean;
  checkerArea?: string | null;
  listingId: string;
  listingTitle: string;
  listingPurpose: string;
  listingLocation: string;
  houseNumber?: string | null;
  status: string;
  visitDate: string;
  notes?: string | null;
  createdAtUtc: string;
  daysPending: number;
}

@Component({
  selector: 'app-admin-checker-problems',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink],
  template: `
    <section class="hub">
      <div class="top-nav">
        @if (selected()) {
          <button type="button" class="ah-btn ah-btn-outline" (click)="selected.set(null)">
            ← {{ auth.currentLang() === 'am' ? 'ወደ ዝርዝር ተመለስ' : 'Back to Checker Problems' }}
          </button>
        } @else {
          <a class="ah-btn ah-btn-outline" routerLink="/admin/problems">
            ← {{ auth.currentLang() === 'am' ? 'ወደ ችግሮች ተመለስ' : 'Back to Problems' }}
          </a>
        }
      </div>

      <header class="hub-head">
        <div>
          <h1>{{ auth.currentLang() === 'am' ? 'የአረጋጋጭ ችግሮች' : 'Checker Problems' }}</h1>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'ከምርመራ እና ከአረጋጋጭ ምደባ ጋር የተያያዙ ሁኔታዎችን ከእውነተኛ መረጃ ይመልከቱ።' : 'Monitor inspection progress and checker assignments from live system data. No deadline column is stored in the database.' }}</p>
        </div>
        <div style="display:flex;gap:8px;flex-wrap:wrap;">
          <a class="ah-btn ah-btn-outline" routerLink="/admin/assign-checker">{{ auth.currentLang() === 'am' ? 'አረጋጋጭ መድብ' : 'Assign Checker' }}</a>
          <a class="ah-btn ah-btn-outline" routerLink="/admin/checkers">{{ auth.currentLang() === 'am' ? 'አረጋጋጮችን አስተዳድር' : 'Manage Checkers' }}</a>
        </div>
      </header>

      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (!selected()) {
        <div class="stats-grid">
          <div class="ah-card stat-card">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ጠቅላላ ንቁ ምደባዎች' : 'Total Active Assignments' }}</span>
            <strong class="stat-val">{{ activeCount() }}</strong>
          </div>
          <div class="ah-card stat-card">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'በመጠባበቅ ላይ ያሉ ምርመራዎች' : 'Pending Inspections' }}</span>
            <strong class="stat-val">{{ pendingCount() }}</strong>
          </div>
          <div class="ah-card stat-card">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ጊዜያቸው ያለፈባቸው' : 'Overdue Inspections' }}</span>
            <strong class="stat-val">0</strong>
            <small class="muted">{{ auth.currentLang() === 'am' ? 'የመጨረሻ ቀን አልተቀመጠም' : 'No deadline stored' }}</small>
          </div>
          <div class="ah-card stat-card">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'የተጠናቀቁ ምርመራዎች' : 'Completed Inspections' }}</span>
            <strong class="stat-val">{{ completedCount() }}</strong>
          </div>
        </div>

        <div class="ah-card filters">
          <input class="ah-input" style="max-width:260px;" type="text" [(ngModel)]="searchTerm" [placeholder]="auth.currentLang() === 'am' ? 'አረጋጋጭ ወይም ቤት ፈልግ...' : 'Search checker or listing...'" />
          <select class="ah-input" style="max-width:190px;" [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event)">
            <option value="">{{ auth.currentLang() === 'am' ? 'ሁሉም ሁኔታ' : 'All statuses' }}</option>
            <option value="Assigned">Assigned</option>
            <option value="Approved">Approved</option>
            <option value="Rejected">Rejected</option>
          </select>
          <button type="button" class="ah-btn ah-btn-outline" (click)="reset()">{{ auth.currentLang() === 'am' ? 'ዳግም አስጀምር' : 'Reset' }}</button>
        </div>

        @if (loading()) {
          <div class="ah-card muted">{{ auth.currentLang() === 'am' ? 'በመጫን ላይ...' : 'Loading inspection records...' }}</div>
        } @else if (filtered().length === 0) {
          <div class="ah-card muted">{{ auth.currentLang() === 'am' ? 'ምንም የምርመራ መዝገብ አልተገኘም።' : 'No inspection records found.' }}</div>
        } @else {
          <div class="ah-card table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ auth.currentLang() === 'am' ? 'አረጋጋጭ' : 'Checker' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ቤት' : 'Listing' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Inspection Status' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'የተመደበበት ቀን' : 'Assigned Date' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'የመጨረሻ ቀን' : 'Deadline' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'የቆየበት ቀን' : 'Days Pending' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ምልክት' : 'Indicator' }}</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (row of filtered(); track row.id) {
                  <tr>
                    <td>{{ row.checkerName }} @if (!row.checkerActive) { <span class="ah-badge warn">Inactive</span> }</td>
                    <td>{{ row.listingTitle }}</td>
                    <td><span class="ah-badge">{{ row.status }}</span></td>
                    <td>{{ row.createdAtUtc | date:'mediumDate' }}</td>
                    <td class="muted">{{ auth.currentLang() === 'am' ? 'አልተቀመጠም' : 'Not stored' }}</td>
                    <td>{{ isPending(row.status) ? row.daysPending : '—' }}</td>
                    <td><span class="ah-badge" [class.warn]="!row.checkerActive && isPending(row.status)">{{ indicator(row) }}</span></td>
                    <td><button type="button" class="ah-btn ah-btn-outline" (click)="selected.set(row)">{{ auth.currentLang() === 'am' ? 'ዝርዝር' : 'View Details' }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      } @else if (selected(); as row) {
        <div class="detail-grid">
          <section class="ah-card">
            <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'የአረጋጋጭ መረጃ' : 'Checker Information' }}</h2>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ስም' : 'Name' }}:</strong> {{ row.checkerName }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ኢሜይል' : 'Email' }}:</strong> {{ row.checkerEmail || '—' }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ስልክ' : 'Phone' }}:</strong> {{ row.checkerPhone || '—' }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'የስራ ቦታ' : 'Working Area' }}:</strong> {{ row.checkerArea || '—' }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Account Status' }}:</strong> {{ row.checkerActive ? 'Active' : 'Inactive' }}</p>
          </section>

          <section class="ah-card">
            <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'የቤት መረጃ' : 'Property Information' }}</h2>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ርዕስ' : 'Listing Title' }}:</strong> {{ row.listingTitle }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ዓይነት' : 'Property Type' }}:</strong> {{ row.listingPurpose }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ቦታ' : 'Location' }}:</strong> {{ row.listingLocation }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'የቤት ቁጥር' : 'House Number' }}:</strong> {{ row.houseNumber || '—' }}</p>
          </section>

          <section class="ah-card">
            <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'የምደባ መረጃ' : 'Assignment Information' }}</h2>
            <p><strong>{{ auth.currentLang() === 'am' ? 'የተመደበበት ቀን' : 'Assigned Date' }}:</strong> {{ row.createdAtUtc | date:'medium' }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'የጉብኝት ቀን' : 'Visit Date' }}:</strong> {{ row.visitDate }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'የመጨረሻ ቀን' : 'Deadline' }}:</strong> {{ auth.currentLang() === 'am' ? 'አልተቀመጠም' : 'Not stored' }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}:</strong> <span class="ah-badge">{{ row.status }}</span></p>
            @if (row.notes) {
              <p><strong>{{ auth.currentLang() === 'am' ? 'ማስታወሻ' : 'Notes' }}:</strong> {{ row.notes }}</p>
            }
          </section>
        </div>
      }
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .top-nav { display: flex; justify-content: flex-start; }
    .hub-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; flex-wrap: wrap; }
    .hub-head h1 { margin: 0 0 4px; }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: var(--ah-space-3); }
    .stat-card { display: flex; flex-direction: column; gap: 4px; border: 1px solid var(--ah-border); }
    .stat-label { font-size: 0.85rem; color: var(--ah-text-muted); }
    .stat-val { font-size: 1.5rem; color: var(--ah-primary); }
    .filters { display: flex; gap: 10px; flex-wrap: wrap; align-items: center; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    th, td { text-align: left; padding: 8px; border-bottom: 1px solid var(--ah-border); }
    .ah-badge.warn { background: var(--ah-error-bg); color: var(--ah-error); }
    .detail-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: var(--ah-space-3); }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminCheckerProblemsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  readonly items = signal<CheckerInspectionRow[]>([]);
  readonly selected = signal<CheckerInspectionRow | null>(null);
  readonly statusFilter = signal('');
  readonly loading = signal(false);
  readonly err = signal('');
  searchTerm = '';

  readonly activeCount = computed(() => this.items().filter((i) => this.isPending(i.status)).length);
  readonly pendingCount = computed(() => this.items().filter((i) => this.isPending(i.status)).length);
  readonly completedCount = computed(() => this.items().filter((i) => !this.isPending(i.status)).length);

  readonly filtered = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    const sf = this.statusFilter();
    return this.items().filter((i) => {
      if (sf && i.status !== sf) return false;
      if (!q) return true;
      return i.checkerName.toLowerCase().includes(q) || i.listingTitle.toLowerCase().includes(q);
    });
  });

  ngOnInit(): void {
    this.loading.set(true);
    this.http.get<CheckerInspectionRow[]>(`${API_CONFIG.baseUrl}/api/admin/checker-problems`).subscribe({
      next: (d) => {
        this.items.set(d);
        this.loading.set(false);
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || 'Could not load checker inspection records.');
      }
    });
  }

  isPending(status: string): boolean {
    return status === 'Assigned';
  }

  indicator(row: CheckerInspectionRow): string {
    if (!row.checkerActive && this.isPending(row.status)) return 'Needs Attention';
    if (this.isPending(row.status)) return 'Pending';
    return 'Completed';
  }

  reset(): void {
    this.searchTerm = '';
    this.statusFilter.set('');
  }
}
