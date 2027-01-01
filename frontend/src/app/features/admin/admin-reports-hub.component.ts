import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface ComplaintRow {
  id: string;
  listingId: string;
  listingTitle: string;
  listingPurpose: string;
  listingLocation: string;
  listingStatus: string;
  posterName: string;
  reporterName: string;
  reporterEmail?: string | null;
  reporterPhone?: string | null;
  reason: string;
  note?: string | null;
  status: string;
  createdAtUtc: string;
}

@Component({
  selector: 'app-admin-reports-hub',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink],
  template: `
    <section class="hub">
      <div class="top-nav">
        @if (selected()) {
          <button type="button" class="ah-btn ah-btn-outline" (click)="selected.set(null)">
            ← {{ auth.currentLang() === 'am' ? 'ወደ ቅሬታዎች ተመለስ' : 'Back to User Complaints' }}
          </button>
        } @else {
          <a class="ah-btn ah-btn-outline" routerLink="/admin/problems">
            ← {{ auth.currentLang() === 'am' ? 'ወደ ችግሮች ተመለስ' : 'Back to Problems' }}
          </a>
        }
      </div>

      <header class="hub-head">
        <div>
          <h1>{{ auth.currentLang() === 'am' ? 'የተጠቃሚ ቅሬታዎች' : 'User Complaints' }}</h1>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'በአዲስ ሃውሲንግ ተጠቃሚዎች የቀረቡ ቅሬታዎችን ይገምግሙ እና ያስተዳድሩ።' : 'Review and manage complaints submitted by Addis Housing users.' }}</p>
        </div>
      </header>

      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (!selected()) {
        <div class="stats-grid">
          <div class="ah-card stat-card"><span class="stat-label">{{ auth.currentLang() === 'am' ? 'ጠቅላላ' : 'Total Complaints' }}</span><strong class="stat-val">{{ items().length }}</strong></div>
          <div class="ah-card stat-card"><span class="stat-label">{{ auth.currentLang() === 'am' ? 'ክፍት' : 'Open' }}</span><strong class="stat-val">{{ countBy('Open') }}</strong></div>
          <div class="ah-card stat-card"><span class="stat-label">{{ auth.currentLang() === 'am' ? 'የተገመገሙ' : 'Reviewed' }}</span><strong class="stat-val">{{ countBy('Reviewed') }}</strong></div>
          <div class="ah-card stat-card"><span class="stat-label">{{ auth.currentLang() === 'am' ? 'የተፈቱ' : 'Resolved' }}</span><strong class="stat-val">{{ countBy('Resolved') }}</strong></div>
          <div class="ah-card stat-card"><span class="stat-label">{{ auth.currentLang() === 'am' ? 'ውድቅ የተደረጉ' : 'Rejected' }}</span><strong class="stat-val">{{ countBy('Rejected') }}</strong></div>
        </div>

        <div class="ah-card filters">
          <input class="ah-input" style="max-width:250px;" type="text" [(ngModel)]="searchTerm" [placeholder]="auth.currentLang() === 'am' ? 'መለያ ወይም ስም ፈልግ...' : 'Search ID or complainant...'" />
          <select class="ah-input" style="max-width:170px;" [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event)">
            <option value="">{{ auth.currentLang() === 'am' ? 'ሁሉም ሁኔታ' : 'All statuses' }}</option>
            <option value="Open">Open</option>
            <option value="Reviewed">Reviewed</option>
            <option value="Resolved">Resolved</option>
            <option value="Rejected">Rejected</option>
            <option value="Closed">Closed</option>
          </select>
          <button type="button" class="ah-btn ah-btn-outline" (click)="reset()">{{ auth.currentLang() === 'am' ? 'ዳግም አስጀምር' : 'Reset' }}</button>
        </div>

        @if (loading()) {
          <div class="ah-card muted">{{ auth.currentLang() === 'am' ? 'በመጫን ላይ...' : 'Loading complaints...' }}</div>
        } @else if (filtered().length === 0) {
          <div class="ah-card muted">{{ auth.currentLang() === 'am' ? 'ምንም ቅሬታ አልተገኘም።' : 'No complaints found.' }}</div>
        } @else {
          <div class="ah-card table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ auth.currentLang() === 'am' ? 'መለያ' : 'ID' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'አቅራቢ' : 'Complainant' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ምክንያት' : 'Reason' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ቤት' : 'Related Listing' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ቀን' : 'Date' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (r of filtered(); track r.id) {
                  <tr>
                    <td class="mono" [title]="r.id">{{ r.id.slice(0, 8) }}</td>
                    <td>{{ r.reporterName }}</td>
                    <td>{{ r.reason }}</td>
                    <td>{{ r.listingTitle }}</td>
                    <td>{{ r.createdAtUtc | date:'mediumDate' }}</td>
                    <td><span class="ah-badge">{{ r.status }}</span></td>
                    <td><button type="button" class="ah-btn ah-btn-outline" (click)="openDetail(r)">{{ auth.currentLang() === 'am' ? 'ዝርዝር' : 'View Details' }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      } @else if (selected(); as r) {
        <div class="detail-grid">
          <section class="ah-card">
            <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'የቅሬታ መረጃ' : 'Complaint Information' }}</h2>
            <p><strong>ID:</strong> <span class="mono">{{ r.id }}</span></p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ምክንያት' : 'Reason' }}:</strong> {{ r.reason }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'መግለጫ' : 'Description' }}:</strong> {{ r.note || '—' }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ቀን' : 'Date' }}:</strong> {{ r.createdAtUtc | date:'medium' }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}:</strong> <span class="ah-badge">{{ r.status }}</span></p>
          </section>

          <section class="ah-card">
            <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'የአቅራቢ መረጃ' : 'Complainant Information' }}</h2>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ስም' : 'Name' }}:</strong> {{ r.reporterName }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ኢሜይል' : 'Email' }}:</strong> {{ r.reporterEmail || '—' }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ስልክ' : 'Phone' }}:</strong> {{ r.reporterPhone || '—' }}</p>
          </section>

          <section class="ah-card">
            <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'ተዛማጅ ቤት' : 'Related Property' }}</h2>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ርዕስ' : 'Title' }}:</strong> {{ r.listingTitle }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ዓይነት' : 'Type' }}:</strong> {{ r.listingPurpose }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ቦታ' : 'Location' }}:</strong> {{ r.listingLocation }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}:</strong> {{ r.listingStatus }}</p>
            <p><strong>{{ auth.currentLang() === 'am' ? 'ባለቤት' : 'Poster' }}:</strong> {{ r.posterName }}</p>
          </section>
        </div>

        <section class="ah-card">
          <label class="muted" style="display:block;margin-bottom:6px;">
            {{ auth.currentLang() === 'am' ? 'ማስታወሻ / የውድቀት ምክንያት (ውድቅ ለማድረግ ያስፈልጋል)' : 'Note / Rejection reason (required when rejecting)' }}
          </label>
          <textarea class="ah-input" rows="2" [(ngModel)]="actionReason" [placeholder]="auth.currentLang() === 'am' ? 'ምክንያት ይጻፉ...' : 'Enter note or rejection reason...'"></textarea>
          <div style="display:flex;gap:8px;flex-wrap:wrap;margin-top:12px;">
            <button type="button" class="ah-btn ah-btn-outline" (click)="updateStatus(r, 'Reviewed')">{{ auth.currentLang() === 'am' ? 'ተገምግሟል' : 'Mark Reviewed' }}</button>
            <button type="button" class="ah-btn" (click)="updateStatus(r, 'Resolved')">{{ auth.currentLang() === 'am' ? 'ተፈቷል' : 'Resolve' }}</button>
            <button type="button" class="ah-btn ah-btn-outline" (click)="updateStatus(r, 'Rejected')">{{ auth.currentLang() === 'am' ? 'ውድቅ አድርግ' : 'Reject' }}</button>
            <button type="button" class="ah-btn ah-btn-outline" (click)="updateStatus(r, 'Closed')">{{ auth.currentLang() === 'am' ? 'ዝጋ' : 'Close' }}</button>
          </div>
        </section>
      }
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .top-nav { display: flex; justify-content: flex-start; }
    .hub-head h1 { margin: 0 0 4px; }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: var(--ah-space-3); }
    .stat-card { display: flex; flex-direction: column; gap: 4px; border: 1px solid var(--ah-border); }
    .stat-label { font-size: 0.82rem; color: var(--ah-text-muted); }
    .stat-val { font-size: 1.45rem; color: var(--ah-primary); }
    .filters { display: flex; gap: 10px; flex-wrap: wrap; align-items: center; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    th, td { text-align: left; padding: 8px; border-bottom: 1px solid var(--ah-border); }
    .mono { font-family: monospace; font-size: 0.85rem; }
    .detail-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: var(--ah-space-3); }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminReportsHubComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  readonly items = signal<ComplaintRow[]>([]);
  readonly selected = signal<ComplaintRow | null>(null);
  readonly statusFilter = signal('');
  readonly loading = signal(false);
  readonly msg = signal('');
  readonly err = signal('');
  searchTerm = '';
  actionReason = '';

  readonly filtered = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    const sf = this.statusFilter();
    return this.items().filter((r) => {
      if (sf && r.status !== sf) return false;
      if (!q) return true;
      return r.id.toLowerCase().includes(q) || r.reporterName.toLowerCase().includes(q);
    });
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.err.set('');
    this.http.get<ComplaintRow[]>(`${API_CONFIG.baseUrl}/api/admin/reports/all`).subscribe({
      next: (d) => {
        this.items.set(d);
        this.loading.set(false);
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || 'Could not load complaints.');
      }
    });
  }

  countBy(status: string): number {
    return this.items().filter((r) => r.status === status).length;
  }

  openDetail(r: ComplaintRow): void {
    this.msg.set('');
    this.err.set('');
    this.actionReason = '';
    this.selected.set(r);
  }

  updateStatus(r: ComplaintRow, status: string): void {
    const am = this.auth.currentLang() === 'am';
    if (status === 'Rejected' && !this.actionReason.trim()) {
      this.err.set(am ? 'ውድቅ ለማድረግ ምክንያት ያስፈልጋል።' : 'A rejection reason is required.');
      return;
    }
    if (!confirm(`Are you sure you want to mark this complaint as ${status}?`)) return;

    this.msg.set('');
    this.err.set('');
    this.http.post(`${API_CONFIG.baseUrl}/api/admin/reports/${r.id}/status`, {
      status,
      reason: this.actionReason.trim() || null
    }).subscribe({
      next: () => {
        this.msg.set(am ? 'የቅሬታ ሁኔታ ተዘምኗል።' : 'Complaint status updated.');
        this.selected.set(null);
        this.actionReason = '';
        this.load();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not update complaint status.')
    });
  }

  reset(): void {
    this.searchTerm = '';
    this.statusFilter.set('');
  }
}
