import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface CheckerRow {
  id: string;
  fullName: string;
  email: string;
  phone?: string | null;
  isActive: boolean;
  neighborhoodId?: number | null;
  neighborhoodNameEn?: string | null;
  neighborhoodNameAm?: string | null;
  openCount: number;
  completedCount: number;
  rejectedCount: number;
}

interface CheckerDetail {
  id: string;
  fullName: string;
  email: string;
  phone?: string | null;
  isActive: boolean;
  neighborhoodId?: number | null;
  neighborhoodNameEn?: string | null;
  neighborhoodNameAm?: string | null;
  openCount: number;
  completedCount: number;
  rejectedCount: number;
  assignments: Array<{ listingId: string; title: string; neighborhood: string; status: string; visitDate: string }>;
}

@Component({
  selector: 'app-admin-checkers-hub',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="hub">
      <header class="hub-head">
        <div>
          <h1>{{ title() }}</h1>
          <p class="muted">{{ subtitle() }}</p>
        </div>
        @if (view() !== 'hub') {
          <button type="button" class="ah-btn ah-btn-outline" (click)="goBack()">
            {{ auth.currentLang() === 'am' ? 'ተመለስ' : 'Back' }}
          </button>
        }
      </header>

      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (view() === 'hub') {
        <div class="cards-2">
          <button type="button" class="ah-card big-card" (click)="view.set('create')">
            <h2>{{ auth.currentLang() === 'am' ? 'አረጋጋጭ ፍጠር' : 'Create Checker' }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'አዲስ የተቆጣጣሪ መለያ ይፍጠሩ።' : 'Add a new checker account to inspect properties.' }}</p>
          </button>
          <button type="button" class="ah-card big-card" (click)="openManage()">
            <h2>{{ auth.currentLang() === 'am' ? 'አረጋጋጮችን አስተዳድር' : 'Manage Checkers' }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'አረጋጋጮችን ይፈልጉ፣ ያርትዑ፣ ያብሩ/ያጥፉ እና ቤቶችን ያዛውሩ።' : 'Search, edit, turn on/off checkers, and reassign waiting houses.' }}</p>
          </button>
        </div>
      }

      @if (view() === 'create') {
        <section class="ah-card form-card">
          <form autocomplete="off" (ngSubmit)="createChecker()" class="form-stack">
            <input class="ah-input" type="text" name="newCheckerName" autocomplete="off" [(ngModel)]="newName" [placeholder]="'ADMIN_CHECKER.FULL_NAME' | translate" required />
            <input class="ah-input" type="email" name="newCheckerEmail" autocomplete="off" [(ngModel)]="newEmail" [placeholder]="'ADMIN_CHECKER.EMAIL' | translate" required />
            <input class="ah-input" type="text" name="newCheckerPhone" autocomplete="off" [(ngModel)]="newPhone" [placeholder]="'ADMIN_CHECKER.PHONE' | translate" />
            <input class="ah-input" type="password" name="newCheckerPassword" autocomplete="new-password" [(ngModel)]="newPassword" [placeholder]="'ADMIN_CHECKER.PASSWORD' | translate" required />
            <label class="field">
              <span>{{ auth.currentLang() === 'am' ? 'የአረጋጋጩ ቦታ' : "Checker's location" }}</span>
              <select class="ah-input" name="newCheckerLocation" [(ngModel)]="newLocationId" required>
                <option [ngValue]="null">{{ auth.currentLang() === 'am' ? 'ቦታ ይምረጡ' : 'Choose a location' }}</option>
                @for (loc of locations(); track loc.id) {
                  <option [ngValue]="loc.id">{{ auth.currentLang() === 'am' ? loc.nameAm : loc.nameEn }}</option>
                }
              </select>
            </label>
            <button class="ah-btn ah-btn-primary" type="submit" [disabled]="saving()">
              {{ saving() ? '...' : ('ADMIN_CHECKER.CREATE_BTN' | translate) }}
            </button>
          </form>
        </section>
      }

      @if (view() === 'manage') {
        <div class="stats-grid">
          <button type="button" class="ah-card stat-card" (click)="statusFilter.set('all')">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ሁሉም አረጋጋጮች' : 'All checkers' }}</span>
            <strong class="stat-val">{{ checkers().length }}</strong>
          </button>
          <button type="button" class="ah-card stat-card" (click)="statusFilter.set('active')">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ንቁ' : 'Active' }}</span>
            <strong class="stat-val">{{ activeCount() }}</strong>
          </button>
          <button type="button" class="ah-card stat-card" (click)="statusFilter.set('inactive')">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ንቁ ያልሆኑ' : 'Not active' }}</span>
            <strong class="stat-val">{{ inactiveCount() }}</strong>
          </button>
          <button type="button" class="ah-card stat-card" (click)="statusFilter.set('waiting')">
            <span class="stat-label">{{ auth.currentLang() === 'am' ? 'የሚጠብቁ ቤቶች' : 'Houses waiting' }}</span>
            <strong class="stat-val">{{ waitingTotal() }}</strong>
          </button>
        </div>

        <div class="ah-card filters">
          <input class="ah-input" type="text" [(ngModel)]="searchTerm" [placeholder]="auth.currentLang() === 'am' ? 'ስም፣ ኢሜይል ወይም ስልክ ፈልግ...' : 'Search name, email, or phone...'" />
          <select class="ah-input" [(ngModel)]="locationFilter">
            <option value="all">{{ auth.currentLang() === 'am' ? 'ሁሉም ቦታዎች' : 'All locations' }}</option>
            @for (loc of locations(); track loc.id) {
              <option [value]="loc.id">{{ auth.currentLang() === 'am' ? loc.nameAm : loc.nameEn }}</option>
            }
          </select>
          <select class="ah-input" [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event)">
            <option value="all">{{ auth.currentLang() === 'am' ? 'ሁሉም ሁኔታዎች' : 'All statuses' }}</option>
            <option value="active">{{ auth.currentLang() === 'am' ? 'ንቁ' : 'Active' }}</option>
            <option value="inactive">{{ auth.currentLang() === 'am' ? 'ንቁ ያልሆነ' : 'Not active' }}</option>
            <option value="waiting">{{ auth.currentLang() === 'am' ? 'የሚጠብቁ ቤቶች ያሉት' : 'Has waiting houses' }}</option>
          </select>
        </div>

        <div class="ah-card table-wrap">
          @if (filteredCheckers().length === 0) {
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ምንም አረጋጋጭ አልተገኘም።' : 'No checkers match your filters.' }}</p>
          } @else {
            <table>
              <thead>
                <tr>
                  <th>{{ auth.currentLang() === 'am' ? 'ስም' : 'Name' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ኢሜይል' : 'Email' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ስልክ' : 'Phone' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ቦታ' : 'Location' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'በመጠባበቅ / ጸድቋል / ውድቅ' : 'Waiting / Approved / Rejected' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (c of filteredCheckers(); track c.id) {
                  <tr>
                    <td>
                      <button type="button" class="name-link" (click)="openDetail(c.id)">{{ c.fullName }}</button>
                      @if (!c.isActive && c.openCount > 0) {
                        <div class="warn">{{ auth.currentLang() === 'am' ? 'የሚጠብቁ ቤቶች አሉት — ሌላ ይመድቡ።' : 'Has waiting houses — move them.' }}</div>
                      }
                    </td>
                    <td>{{ c.email }}</td>
                    <td>{{ c.phone || '—' }}</td>
                    <td>{{ locLabel(c.neighborhoodNameEn, c.neighborhoodNameAm) }}</td>
                    <td>{{ c.openCount }} / {{ c.completedCount }} / {{ c.rejectedCount }}</td>
                    <td><span class="ah-badge">{{ c.isActive ? (auth.currentLang() === 'am' ? 'ንቁ' : 'Active') : (auth.currentLang() === 'am' ? 'ንቁ ያልሆነ' : 'Not active') }}</span></td>
                    <td style="display:flex;gap:6px;flex-wrap:wrap;">
                      <button class="ah-btn ah-btn-outline" type="button" (click)="resetPassword(c)">
                        {{ auth.currentLang() === 'am' ? 'የይለፍ ቃል ቀይር' : 'Reset Password' }}
                      </button>
                      <button class="ah-btn ah-btn-outline" type="button" (click)="toggleActive(c)">
                        {{ c.isActive ? (auth.currentLang() === 'am' ? 'አጥፋ' : 'Turn off') : (auth.currentLang() === 'am' ? 'አብራ' : 'Turn on') }}
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </div>
      }

      @if (view() === 'detail' && detail(); as d) {
        <section class="ah-card form-card">
          <h2>{{ d.fullName }}</h2>
          <p class="muted">
            {{ d.email }} · <span class="ah-badge">{{ d.isActive ? (auth.currentLang() === 'am' ? 'ንቁ' : 'Active') : (auth.currentLang() === 'am' ? 'ንቁ ያልሆነ' : 'Not active') }}</span>
            · {{ auth.currentLang() === 'am' ? 'በመጠባበቅ' : 'Waiting' }}: {{ d.openCount }}
            · {{ auth.currentLang() === 'am' ? 'ጸድቋል' : 'Approved' }}: {{ d.completedCount }}
            · {{ auth.currentLang() === 'am' ? 'ውድቅ' : 'Rejected' }}: {{ d.rejectedCount }}
          </p>

          <form (ngSubmit)="saveEdit(d.id)" class="edit-row">
            <input class="ah-input" type="text" name="editName" [(ngModel)]="editName" [placeholder]="'ADMIN_CHECKER.FULL_NAME' | translate" required />
            <input class="ah-input" type="text" name="editPhone" [(ngModel)]="editPhone" [placeholder]="'ADMIN_CHECKER.PHONE' | translate" />
            <select class="ah-input" name="editLoc" [(ngModel)]="editLocationId">
              <option [ngValue]="null">{{ auth.currentLang() === 'am' ? 'ያልተመደበ' : 'Unassigned' }}</option>
              @for (loc of locations(); track loc.id) {
                <option [ngValue]="loc.id">{{ auth.currentLang() === 'am' ? loc.nameAm : loc.nameEn }}</option>
              }
            </select>
            <button class="ah-btn ah-btn-primary" type="submit" [disabled]="saving()">{{ 'COMMON.SAVE' | translate }}</button>
          </form>
        </section>

        <section class="ah-card table-wrap">
          <h3 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'የተመደቡ ቤቶች' : 'Assigned Houses' }}</h3>
          @if (d.assignments.length === 0) {
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ምንም የተመደቡ ቤቶች የሉም።' : 'No assigned houses.' }}</p>
          } @else {
            <table>
              <thead>
                <tr>
                  <th>{{ auth.currentLang() === 'am' ? 'ቤት' : 'House' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ቦታ' : 'Location' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}</th>
                  <th>{{ auth.currentLang() === 'am' ? 'ቀን' : 'Date' }}</th>
                  @if (!d.isActive) { <th></th> }
                </tr>
              </thead>
              <tbody>
                @for (a of d.assignments; track a.listingId + a.visitDate) {
                  <tr>
                    <td>{{ a.title }}</td>
                    <td>{{ a.neighborhood }}</td>
                    <td><span class="ah-badge">{{ a.status }}</span></td>
                    <td>{{ a.visitDate }}</td>
                    @if (!d.isActive) {
                      <td>
                        @if (a.status === 'Assigned' || a.status === 'PendingAssignment') {
                          <div style="display:flex;gap:6px;flex-wrap:wrap;">
                            <select class="ah-input" style="width:auto;padding:4px 8px;" [(ngModel)]="moveTarget[a.listingId]">
                              <option value="">{{ auth.currentLang() === 'am' ? 'ንቁ አረጋጋጭ ይምረጡ' : 'Select active checker' }}</option>
                              @for (ac of activeCheckers(); track ac.id) {
                                <option [value]="ac.id">{{ ac.fullName }}</option>
                              }
                            </select>
                            <button class="ah-btn ah-btn-outline" type="button" [disabled]="!moveTarget[a.listingId]" (click)="moveHouse(a.listingId, d.id)">
                              {{ auth.currentLang() === 'am' ? 'ወደ ሌላ አዛውር' : 'Move to another checker' }}
                            </button>
                          </div>
                        }
                      </td>
                    }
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
    .cards-2 { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-4); }
    .big-card { text-align: left; cursor: pointer; display: flex; flex-direction: column; gap: 6px; padding: var(--ah-space-5); border: 1px solid var(--ah-border); }
    .big-card:hover { border-color: var(--ah-accent, #C5A46D); }
    .big-card h2 { margin: 0; color: var(--ah-primary); }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); }
    .stat-card { text-align: left; cursor: pointer; display: flex; flex-direction: column; gap: 4px; border: 1px solid var(--ah-border); }
    .stat-card:hover { border-color: var(--ah-accent, #C5A46D); }
    .stat-label { font-size: 0.85rem; color: var(--ah-text-muted); }
    .stat-val { font-size: 1.6rem; color: var(--ah-primary); }
    .filters, .edit-row { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: var(--ah-space-2); align-items: center; }
    .form-stack { display: flex; flex-direction: column; gap: var(--ah-space-3); max-width: 480px; }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .form-card { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    th, td { text-align: left; padding: 8px; border-bottom: 1px solid var(--ah-border); }
    .name-link { background: none; border: none; padding: 0; font: inherit; font-weight: 700; color: var(--ah-primary); cursor: pointer; }
    .warn { font-size: 0.78rem; color: var(--ah-warning, #8a5a12); font-weight: 600; }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminCheckersHubComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);
  private readonly base = API_CONFIG.baseUrl;

  readonly view = signal<'hub' | 'create' | 'manage' | 'detail'>('hub');
  readonly saving = signal(false);
  readonly msg = signal('');
  readonly err = signal('');
  readonly checkers = signal<CheckerRow[]>([]);
  readonly locations = signal<Array<{ id: number; nameEn: string; nameAm: string }>>([]);
  readonly detail = signal<CheckerDetail | null>(null);
  readonly statusFilter = signal<'all' | 'active' | 'inactive' | 'waiting'>('all');

  searchTerm = '';
  locationFilter = 'all';
  newName = '';
  newEmail = '';
  newPhone = '';
  newPassword = '';
  newLocationId: number | null = null;
  editName = '';
  editPhone = '';
  editLocationId: number | null = null;
  moveTarget: Record<string, string> = {};

  readonly activeCount = computed(() => this.checkers().filter((c) => c.isActive).length);
  readonly inactiveCount = computed(() => this.checkers().filter((c) => !c.isActive).length);
  readonly waitingTotal = computed(() => this.checkers().reduce((s, c) => s + (c.openCount ?? 0), 0));
  readonly activeCheckers = computed(() => this.checkers().filter((c) => c.isActive));

  readonly filteredCheckers = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    const st = this.statusFilter();
    const loc = this.locationFilter;
    return this.checkers().filter((c) => {
      if (st === 'active' && !c.isActive) return false;
      if (st === 'inactive' && c.isActive) return false;
      if (st === 'waiting' && c.openCount <= 0) return false;
      if (loc !== 'all' && String(c.neighborhoodId ?? '') !== loc) return false;
      if (!q) return true;
      return c.fullName.toLowerCase().includes(q) || c.email.toLowerCase().includes(q) || (c.phone || '').toLowerCase().includes(q);
    });
  });

  readonly title = computed(() => {
    const am = this.auth.currentLang() === 'am';
    if (this.view() === 'create') return am ? 'አረጋጋጭ ፍጠር' : 'Create Checker';
    if (this.view() === 'manage') return am ? 'አረጋጋጮችን አስተዳድር' : 'Manage Checkers';
    if (this.view() === 'detail') return am ? 'የአረጋጋጭ ዝርዝር' : 'Checker Details';
    return am ? 'አረጋጋጮች' : 'Checkers';
  });

  readonly subtitle = computed(() => {
    const am = this.auth.currentLang() === 'am';
    if (this.view() === 'create') return am ? 'አዲስ የተቆጣጣሪ መለያ ይፍጠሩ።' : 'Create a new checker account.';
    if (this.view() === 'manage') return am ? 'አረጋጋጮችን ይፈልጉ እና ያስተዳድሩ።' : 'Search, filter, and manage checkers.';
    if (this.view() === 'detail') return am ? 'መረጃን ያርትዑ ወይም የሚጠብቁ ቤቶችን ያዛውሩ።' : 'Edit checker details or move waiting houses.';
    return am ? 'ለመጀመር ከሁለቱ አንዱን ይምረጡ።' : 'Choose Create Checker or Manage Checkers.';
  });

  ngOnInit(): void {
    this.loadLocations();
    this.loadCheckers();
  }

  locLabel(en?: string | null, am?: string | null): string {
    return (this.auth.currentLang() === 'am' ? am : en) || en || (this.auth.currentLang() === 'am' ? 'ያልተመደበ' : 'Unassigned');
  }

  openManage(): void {
    this.view.set('manage');
    this.loadCheckers();
  }

  goBack(): void {
    this.msg.set('');
    this.err.set('');
    if (this.view() === 'detail') {
      this.detail.set(null);
      this.view.set('manage');
      return;
    }
    this.view.set('hub');
  }

  loadLocations(): void {
    this.http.get<Array<{ id: number; nameEn: string; nameAm: string }>>(`${this.base}/api/reference-data/neighborhoods`).subscribe({
      next: (d) => this.locations.set(d ?? []),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load locations.')
    });
  }

  loadCheckers(): void {
    this.http.get<CheckerRow[]>(`${this.base}/api/admin/checkers/workload`).subscribe({
      next: (d) => this.checkers.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load checkers.')
    });
  }

  createChecker(): void {
    this.msg.set('');
    this.err.set('');
    if (!this.newLocationId) {
      this.err.set(this.auth.currentLang() === 'am' ? 'እባክዎ ቦታ ይምረጡ።' : 'Please choose a location.');
      return;
    }
    this.saving.set(true);
    this.http.post(`${this.base}/api/admin/checkers`, {
      fullName: this.newName,
      email: this.newEmail,
      phone: this.newPhone || null,
      password: this.newPassword,
      neighborhoodId: this.newLocationId
    }).subscribe({
      next: () => {
        this.saving.set(false);
        this.newName = '';
        this.newEmail = '';
        this.newPhone = '';
        this.newPassword = '';
        this.newLocationId = null;
        this.msg.set(this.auth.currentLang() === 'am' ? 'አረጋጋጭ ተፈጥሯል።' : 'Checker account created.');
        this.loadCheckers();
      },
      error: (e) => {
        this.saving.set(false);
        const validationErrors = e?.error?.errors;
        if (validationErrors && typeof validationErrors === 'object') {
          const firstKey = Object.keys(validationErrors)[0];
          const firstMsg = firstKey && Array.isArray(validationErrors[firstKey]) ? validationErrors[firstKey][0] : null;
          if (firstMsg) {
            this.err.set(firstMsg);
            return;
          }
        }
        this.err.set(e?.error?.detail || e?.error?.title || 'Could not create checker.');
      }
    });
  }

  resetPassword(c: CheckerRow): void {
    const am = this.auth.currentLang() === 'am';
    if (!confirm(am ? `የ ${c.fullName} የይለፍ ቃል መቀየርዎን እርግጠኛ ነዎት?` : `Are you sure you want to reset the password for ${c.fullName}?`)) return;
    this.msg.set('');
    this.err.set('');
    this.http.post<{ temporaryPassword: string }>(`${this.base}/api/admin/checkers/${c.id}/reset-password`, {}).subscribe({
      next: (res) => {
        this.msg.set(
          am
            ? `የ ${c.fullName} ጊዜያዊ የይለፍ ቃል (አንድ ጊዜ ብቻ ይታያል): ${res.temporaryPassword}`
            : `Temporary password for ${c.fullName} (shown once — copy now): ${res.temporaryPassword}`
        );
      },
      error: (e) => this.err.set(e?.error?.detail || e?.error?.title || 'Could not reset password.')
    });
  }

  toggleActive(c: CheckerRow): void {
    const action = c.isActive ? 'turn off' : 'turn on';
    if (!confirm(`Are you sure you want to ${action} ${c.fullName}?`)) return;
    this.msg.set('');
    this.err.set('');
    this.http.post(`${this.base}/api/admin/checkers/${c.id}/toggle-active`, {}).subscribe({
      next: () => {
        this.msg.set(this.auth.currentLang() === 'am' ? 'ሁኔታ ተዘምኗል።' : 'Checker status updated.');
        this.loadCheckers();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not update status.')
    });
  }

  openDetail(id: string): void {
    this.msg.set('');
    this.err.set('');
    this.http.get<CheckerDetail>(`${this.base}/api/admin/checkers/${id}/assignments`).subscribe({
      next: (d) => {
        this.detail.set(d);
        this.editName = d.fullName;
        this.editPhone = d.phone || '';
        const match = this.locations().find((l) => l.nameEn === d.neighborhoodNameEn);
        this.editLocationId = match ? match.id : null;
        this.view.set('detail');
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not load checker details.')
    });
  }

  saveEdit(id: string): void {
    this.saving.set(true);
    this.msg.set('');
    this.err.set('');
    this.http.patch(`${this.base}/api/admin/checkers/${id}`, {
      fullName: this.editName,
      phone: this.editPhone || null,
      neighborhoodId: this.editLocationId
    }).subscribe({
      next: () => {
        this.saving.set(false);
        this.msg.set(this.auth.currentLang() === 'am' ? 'መረጃ ተዘምኗል።' : 'Checker updated.');
        this.loadCheckers();
        this.openDetail(id);
      },
      error: (e) => {
        this.saving.set(false);
        this.err.set(e?.error?.detail || 'Could not update checker.');
      }
    });
  }

  moveHouse(listingId: string, oldCheckerId: string): void {
    const newCheckerId = this.moveTarget[listingId];
    if (!newCheckerId) return;
    if (!confirm('Are you sure you want to move this house to another checker?')) return;
    this.msg.set('');
    this.err.set('');
    this.http.post(`${this.base}/api/admin/listings/${listingId}/reassign-checker`, { checkerId: newCheckerId }).subscribe({
      next: () => {
        this.msg.set(this.auth.currentLang() === 'am' ? 'ቤቱ ወደ ሌላ አረጋጋጭ ተዛውሯል።' : 'House moved to another checker.');
        this.loadCheckers();
        this.openDetail(oldCheckerId);
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not move house.')
    });
  }
}
