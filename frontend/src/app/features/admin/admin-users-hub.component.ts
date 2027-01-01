import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface AdminUserRow {
  id: string;
  fullName: string;
  email?: string | null;
  phone?: string | null;
  isActive: boolean;
  isAdmin: boolean;
  isChecker: boolean;
  isOwner: boolean;
  isSeeker: boolean;
  verificationStatus: string;
  createdAtUtc: string;
  listingsCount: number;
}

interface AdminUserDetail {
  user: AdminUserRow;
  listings: Array<{ id: string; title: string; neighborhood: string; status: string; purpose: string; priceEtb: number }>;
}

@Component({
  selector: 'app-admin-users-hub',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <section class="hub">
      <header class="hub-head">
        <div>
          @if (detail()) {
            <h1>{{ auth.currentLang() === 'am' ? 'የተጠቃሚ ዝርዝር' : 'User Details' }}</h1>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'የተጠቃሚ መረጃ፣ ቤቶች እና የመለያ ሁኔታ።' : 'View user information, houses, and account status.' }}</p>
          } @else if (mode() === 'manage') {
            <h1>{{ auth.currentLang() === 'am' ? 'ተጠቃሚዎችን አስተዳድር' : 'Manage Users' }}</h1>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ሁሉንም ተጠቃሚዎች ይፈልጉ፣ ያጣሩ እና ያስተዳድሩ።' : 'Search, filter, and manage all user accounts.' }}</p>
          } @else {
            <h1>{{ auth.currentLang() === 'am' ? 'ተጠቃሚ' : 'User' }}</h1>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ተጠቃሚዎችን፣ የመታወቂያ ማረጋገጫዎችን እና ድርጅቶችን ያስተዳድሩ።' : 'Manage users, identity verifications, and organizations.' }}</p>
          }
        </div>
        <div style="display:flex;gap:8px;flex-wrap:wrap;">
          @if (detail()) {
            <button type="button" class="ah-btn ah-btn-outline" (click)="detail.set(null)">{{ auth.currentLang() === 'am' ? 'ተመለስ' : 'Back' }}</button>
          } @else if (mode() === 'manage') {
            <button type="button" class="ah-btn ah-btn-outline" (click)="mode.set('hub')">{{ auth.currentLang() === 'am' ? 'ተመለስ' : 'Back' }}</button>
          }
        </div>
      </header>

      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (mode() === 'hub' && !detail()) {
        <div class="hub-grid">
          <button type="button" class="ah-card hub-card" (click)="mode.set('manage')">
            <h2>{{ auth.currentLang() === 'am' ? 'ተጠቃሚዎችን አስተዳድር' : 'Manage Users' }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ተጠቃሚዎችን ይመልከቱ፣ ይፈልጉ፣ ያብሩ ወይም ያጥፉ።' : 'View, search, filter, activate, or deactivate user accounts.' }}</p>
            <span class="hub-count">{{ users().length }} {{ auth.currentLang() === 'am' ? 'ተጠቃሚዎች' : 'users' }}</span>
          </button>

          <a class="ah-card hub-card" routerLink="/admin/verifications">
            <h2>{{ auth.currentLang() === 'am' ? 'የተጠቃሚ ማረጋገጫዎች' : 'User Verifications' }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'የመታወቂያ ማረጋገጫ ጥያቄዎችን ይገምግሙ፣ ያጽድቁ ወይም ይቃወሙ።' : 'Review, approve, or reject identity verification requests.' }}</p>
            <span class="hub-count">{{ pendingIdCount() }} {{ auth.currentLang() === 'am' ? 'በመጠባበቅ ላይ' : 'waiting' }}</span>
          </a>

          <a class="ah-card hub-card" routerLink="/admin/organizations">
            <h2>{{ auth.currentLang() === 'am' ? 'ድርጅቶች' : 'Organizations' }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'የታመኑ ድርጅቶችን እና ቤቶቻቸውን ያስተዳድሩ።' : 'Manage trusted organizations and their listings.' }}</p>
            <span class="hub-count">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }}</span>
          </a>
        </div>
      } @else if (!detail()) {
        <div class="stats-grid">
          <button type="button" class="ah-card stat-card" [class.active]="filter() === 'all'" (click)="filter.set('all')">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ሁሉም ተጠቃሚዎች' : 'All users' }}</span>
            <strong class="stat-val">{{ users().length }}</strong>
          </button>
          <button type="button" class="ah-card stat-card" [class.active]="filter() === 'active'" (click)="filter.set('active')">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ንቁ' : 'Active' }}</span>
            <strong class="stat-val">{{ activeCount() }}</strong>
          </button>
          <button type="button" class="ah-card stat-card" [class.active]="filter() === 'inactive'" (click)="filter.set('inactive')">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ንቁ ያልሆኑ' : 'Not active' }}</span>
            <strong class="stat-val">{{ inactiveCount() }}</strong>
          </button>
          <button type="button" class="ah-card stat-card" [class.active]="filter() === 'pendingId'" (click)="filter.set('pendingId')">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'የመታወቂያ ማረጋገጫ የሚጠብቁ' : 'Waiting for ID check' }}</span>
            <strong class="stat-val">{{ pendingIdCount() }}</strong>
          </button>
        </div>

        <div class="ah-card filter-row">
          <input class="ah-input" style="max-width:320px;" type="text" [(ngModel)]="searchTerm" [placeholder]="auth.currentLang() === 'am' ? 'ስም፣ ኢሜይል፣ ስልክ ወይም መለያ ፈልግ...' : 'Search name, email, phone, or ID...'" />
          <select class="ah-input" style="max-width:180px;" [ngModel]="typeFilter()" (ngModelChange)="typeFilter.set($event)">
            <option value="all">{{ auth.currentLang() === 'am' ? 'ሁሉም ዓይነት' : 'All types' }}</option>
            <option value="owner">{{ auth.currentLang() === 'am' ? 'ባለቤት' : 'Owner' }}</option>
            <option value="seeker">{{ auth.currentLang() === 'am' ? 'ፈላጊ' : 'Seeker' }}</option>
            <option value="both">{{ auth.currentLang() === 'am' ? 'ሁለቱም' : 'Both' }}</option>
          </select>
        </div>

        <div class="ah-card table-wrap">
          @if (filteredUsers().length === 0) {
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ምንም ተጠቃሚ አልተገኘም።' : 'No users found.' }}</p>
          } @else {
            <table>
              <thead>
                <tr>
                  <th>{{ auth.currentLang() === 'am' ? 'መለያ' : 'User ID' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ስም' : 'Name' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ኢሜይል' : 'Email' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ስልክ' : 'Phone' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ዓይነት' : 'Type' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'መታወቂያ' : 'ID Check' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ቀን' : 'Date' }}</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (u of filteredUsers(); track u.id) {
                  <tr>
                    <td [title]="u.id" class="mono">{{ u.id.slice(0, 8) }}</td>
                    <td><button type="button" class="name-link" (click)="openDetail(u.id)">{{ u.fullName }}</button></td>
                    <td>{{ u.email || '—' }}</td>
                    <td>{{ u.phone || '—' }}</td>
                    <td>{{ userTypeLabel(u) }}</td>
                    <td><span class="ah-badge">{{ u.verificationStatus }}</span></td>
                    <td><span class="ah-badge">{{ u.isActive ? (auth.currentLang() === 'am' ? 'ንቁ' : 'Active') : (auth.currentLang() === 'am' ? 'ንቁ ያልሆነ' : 'Inactive') }}</span></td>
                    <td>{{ formatDate(u.createdAtUtc) }}</td>
                    <td>
                      <button type="button" class="ah-btn ah-btn-outline" (click)="toggleActive(u)">
                        {{ u.isActive ? (auth.currentLang() === 'am' ? 'አጥፋ' : 'Deactivate') : (auth.currentLang() === 'am' ? 'አብራ' : 'Activate') }}
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </div>
      } @else if (detail(); as d) {
        <section class="ah-card">
          <div style="display:flex;justify-content:space-between;align-items:flex-start;gap:12px;flex-wrap:wrap;">
            <div>
              <h2 style="margin:0 0 6px;">{{ d.user.fullName }}</h2>
              <p class="muted" style="margin:0 0 6px;">
                {{ auth.currentLang() === 'am' ? 'መለያ' : 'User ID' }}: <span class="mono">{{ d.user.id }}</span>
              </p>
              <p class="muted">
                {{ d.user.email || '—' }} · {{ d.user.phone || '—' }}
                · {{ userTypeLabel(d.user) }}
                · <span class="ah-badge">{{ d.user.isActive ? (auth.currentLang() === 'am' ? 'ንቁ' : 'Active') : (auth.currentLang() === 'am' ? 'ንቁ ያልሆነ' : 'Inactive') }}</span>
                · {{ auth.currentLang() === 'am' ? 'መታወቂያ' : 'ID Check' }}: <span class="ah-badge">{{ d.user.verificationStatus }}</span>
                · {{ formatDate(d.user.createdAtUtc) }}
              </p>
            </div>
            <button type="button" class="ah-btn ah-btn-outline" (click)="toggleActive(d.user)">
              {{ d.user.isActive ? (auth.currentLang() === 'am' ? 'አጥፋ' : 'Deactivate') : (auth.currentLang() === 'am' ? 'አብራ' : 'Activate') }}
            </button>
          </div>
        </section>

        <section class="ah-card table-wrap">
          <h3 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'ቤቶች' : 'Houses' }}</h3>
          @if (d.listings.length === 0) {
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ምንም ቤት አልተለጠፈም።' : 'No houses posted yet.' }}</p>
          } @else {
            <table>
              <thead>
                <tr>
                  <th>{{ auth.currentLang() === 'am' ? 'ርዕስ' : 'Title' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ቦታ' : 'Location' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ዓይነት' : 'Type' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ዋጋ' : 'Price' }}</th>
                </tr>
              </thead>
              <tbody>
                @for (l of d.listings; track l.id) {
                  <tr>
                    <td>{{ l.title }}</td>
                    <td>{{ l.neighborhood }}</td>
                    <td>{{ l.purpose }}</td>
                    <td><span class="ah-badge">{{ l.status }}</span></td>
                    <td>{{ l.priceEtb.toLocaleString() }} ETB</td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </section>
      }
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .hub-head { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; }
    .hub-head h1 { margin: 0 0 4px; }
    .hub-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-3); }
    .hub-card { text-align: left; text-decoration: none; color: inherit; cursor: pointer; display: flex; flex-direction: column; gap: 8px; border: 1px solid var(--ah-border); }
    .hub-card:hover { border-color: var(--ah-accent, #C5A46D); }
    .hub-card h2 { margin: 0; font-size: 1.15rem; }
    .hub-count { font-weight: 700; color: var(--ah-primary); margin-top: auto; }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); }
    .stat-card { text-align: left; cursor: pointer; display: flex; flex-direction: column; gap: 4px; border: 1px solid var(--ah-border); }
    .stat-card:hover, .stat-card.active { border-color: var(--ah-accent, #C5A46D); }
    .stat-label { font-size: 0.85rem; color: var(--ah-text-muted); }
    .stat-val { font-size: 1.6rem; color: var(--ah-primary); }
    .filter-row { display: flex; gap: 10px; flex-wrap: wrap; align-items: center; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    th, td { text-align: left; padding: 8px; border-bottom: 1px solid var(--ah-border); }
    .mono { font-family: monospace; font-size: 0.85rem; }
    .name-link { background: none; border: none; padding: 0; font: inherit; font-weight: 700; color: var(--ah-primary); cursor: pointer; }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminUsersHubComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);
  private readonly base = API_CONFIG.baseUrl;

  readonly mode = signal<'hub' | 'manage'>('hub');
  readonly users = signal<AdminUserRow[]>([]);
  readonly detail = signal<AdminUserDetail | null>(null);
  readonly filter = signal<'all' | 'active' | 'inactive' | 'pendingId'>('all');
  readonly typeFilter = signal<'all' | 'owner' | 'seeker' | 'both'>('all');
  readonly msg = signal('');
  readonly err = signal('');
  searchTerm = '';

  readonly activeCount = computed(() => this.users().filter((u) => u.isActive).length);
  readonly inactiveCount = computed(() => this.users().filter((u) => !u.isActive).length);
  readonly pendingIdCount = computed(() => this.users().filter((u) => u.verificationStatus === 'Pending').length);

  readonly filteredUsers = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    const f = this.filter();
    const tf = this.typeFilter();
    return this.users().filter((u) => {
      if (f === 'active' && !u.isActive) return false;
      if (f === 'inactive' && u.isActive) return false;
      if (f === 'pendingId' && u.verificationStatus !== 'Pending') return false;
      if (tf === 'owner' && !(u.isOwner && !u.isSeeker)) return false;
      if (tf === 'seeker' && !(u.isSeeker && !u.isOwner)) return false;
      if (tf === 'both' && !(u.isOwner && u.isSeeker)) return false;
      if (!q) return true;
      return (
        u.id.toLowerCase().includes(q) ||
        u.fullName.toLowerCase().includes(q) ||
        (u.email || '').toLowerCase().includes(q) ||
        (u.phone || '').toLowerCase().includes(q)
      );
    });
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.err.set('');
    this.http.get<AdminUserRow[]>(`${this.base}/api/admin/users`).subscribe({
      next: (d) => this.users.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load users.')
    });
  }

  openDetail(id: string): void {
    this.msg.set('');
    this.err.set('');
    this.http.get<AdminUserDetail>(`${this.base}/api/admin/users/${id}`).subscribe({
      next: (d) => this.detail.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load user details.')
    });
  }

  toggleActive(u: AdminUserRow): void {
    const action = u.isActive ? 'deactivate' : 'activate';
    if (!confirm(`Are you sure you want to ${action} ${u.fullName}?`)) return;
    this.msg.set('');
    this.err.set('');
    this.http.post(`${this.base}/api/admin/users/${u.id}/toggle-active`, {}).subscribe({
      next: () => {
        this.msg.set(this.auth.currentLang() === 'am' ? 'የተጠቃሚ ሁኔታ ተዘምኗል።' : 'User status updated.');
        this.load();
        if (this.detail()?.user.id === u.id) {
          this.openDetail(u.id);
        }
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not update user status.')
    });
  }

  userTypeLabel(u: AdminUserRow): string {
    const am = this.auth.currentLang() === 'am';
    if (u.isOwner && u.isSeeker) return am ? 'ባለቤት እና ፈላጊ' : 'Both';
    if (u.isOwner) return am ? 'ባለቤት' : 'Owner';
    if (u.isSeeker) return am ? 'ፈላጊ' : 'Seeker';
    return '—';
  }

  formatDate(iso: string): string {
    if (!iso) return '—';
    return new Date(iso).toLocaleDateString();
  }
}
