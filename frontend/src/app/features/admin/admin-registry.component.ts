import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface RegistryQueueItem {
  id: string;
  title: string;
  description?: string | null;
  purpose?: string;
  neighborhood?: string;
  posterType?: string;
  isTrustedOrganization?: boolean;
  ownerFullName?: string | null;
  ownerNationalIdLast4?: string | null;
  houseNumber?: string | null;
  registryStatus: string;
  registryResultNote?: string | null;
  registryRequestedAtUtc?: string | null;
  registryRespondedAtUtc?: string | null;
  createdAtUtc?: string;
  status: string;
}

@Component({
  selector: 'app-admin-registry',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="reg-page">
      <div class="banner" role="note">
        <strong>{{ banner() || ('REGISTRY.BANNER' | translate) }}</strong>
      </div>
      <h1>{{ 'REGISTRY.TITLE' | translate }}</h1>
      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      <div class="ah-card filters">
        <input class="ah-input" type="text" [(ngModel)]="searchTerm" [placeholder]="auth.currentLang() === 'am' ? 'ርዕስ ወይም ሰፈር ፈልግ...' : 'Search title or location...'" />
        <select class="ah-input" [(ngModel)]="purposeFilter">
          <option value="all">{{ auth.currentLang() === 'am' ? 'ሁሉም ዓይነቶች' : 'All types' }}</option>
          <option value="ForRent">{{ auth.currentLang() === 'am' ? 'ኪራይ' : 'Rent' }}</option>
          <option value="ForSale">{{ auth.currentLang() === 'am' ? 'ሽያጭ' : 'Sale' }}</option>
          <option value="ShortTerm">{{ auth.currentLang() === 'am' ? 'አጭር ቆይታ' : 'Short-term' }}</option>
        </select>
        <select class="ah-input" [(ngModel)]="posterFilter">
          <option value="all">{{ auth.currentLang() === 'am' ? 'ሁሉም ፖስተሮች' : 'All posters' }}</option>
          <option value="Owner">Owner</option>
          <option value="Agent">Agent</option>
          <option value="TrustedOrganization">Trusted Organization</option>
        </select>
        <select class="ah-input" [(ngModel)]="statusFilter">
          <option value="all">{{ auth.currentLang() === 'am' ? 'ሁሉም ሁኔታዎች' : 'All statuses' }}</option>
          <option value="None">Pending (None)</option>
          <option value="Match">Match</option>
          <option value="Mismatch">Mismatch</option>
          <option value="NotFound">Not Found</option>
          <option value="SkippedTrustedOrg">Skipped (Trusted Org)</option>
        </select>
      </div>

      @if (filteredItems().length === 0) {
        <div class="ah-card empty">{{ 'REGISTRY.EMPTY' | translate }}</div>
      } @else {
        <div class="ah-card table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ auth.currentLang() === 'am' ? 'ርዕስ' : 'Listing Title' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ዓይነት' : 'Type' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'አካባቢ' : 'Location' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ፖስተር' : 'Poster' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ቀን' : 'Date' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (item of filteredItems(); track item.id) {
                <tr>
                  <td><strong>{{ item.title }}</strong></td>
                  <td>{{ purposeLabel(item.purpose) }}</td>
                  <td>{{ item.neighborhood || '—' }}</td>
                  <td><span class="ah-badge">{{ item.posterType || 'Owner' }}</span></td>
                  <td>{{ item.createdAtUtc | date:'shortDate' }}</td>
                  <td><span class="ah-badge">{{ item.registryStatus }}</span></td>
                  <td>
                    <button class="ah-btn ah-btn-outline" type="button" (click)="selected.set(item)">
                      {{ auth.currentLang() === 'am' ? 'ዝርዝር' : 'View Details' }}
                    </button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      @if (selected(); as sel) {
        <div class="ah-card details-card">
          <div class="details-head">
            <h2>{{ sel.title }}</h2>
            <button class="ah-btn ah-btn-outline" type="button" (click)="selected.set(null)">✕</button>
          </div>

          <div class="details-grid">
            <section>
              <h3>{{ auth.currentLang() === 'am' ? 'የቤቱ መረጃ' : 'Property Information' }}</h3>
              <p><strong>{{ auth.currentLang() === 'am' ? 'ዓይነት' : 'Type' }}:</strong> {{ purposeLabel(sel.purpose) }}</p>
              <p><strong>{{ auth.currentLang() === 'am' ? 'አካባቢ' : 'Location' }}:</strong> {{ sel.neighborhood || '—' }}</p>
              <p><strong>{{ auth.currentLang() === 'am' ? 'የቤት ቁጥር' : 'House Number' }}:</strong> {{ sel.houseNumber || '—' }}</p>
              @if (sel.description) {
                <p class="meta">{{ sel.description }}</p>
              }
            </section>

            <section>
              <h3>{{ auth.currentLang() === 'am' ? 'የፖስተር መረጃ' : 'Poster Information' }}</h3>
              <p><strong>{{ auth.currentLang() === 'am' ? 'ዓይነት' : 'Poster Type' }}:</strong> <span class="ah-badge">{{ sel.posterType || 'Owner' }}</span></p>
              @if (sel.isTrustedOrganization) {
                <p class="meta">{{ auth.currentLang() === 'am' ? 'ታማኝ ድርጅት — ከመደበኛ የመዝገብ ምርመራ ነፃ ነው።' : 'Trusted Organization — exempt from normal registry check.' }}</p>
              } @else if (sel.posterType === 'Agent') {
                <p class="meta">{{ auth.currentLang() === 'am' ? 'የደላላ ዝርዝር — የቤት ቁጥር ብቻ ይፈተሻል። የባለቤቱ ፈቃድ ተረጋግጧል።' : 'Agent listing — checks house number only. Owner permission confirmed.' }}</p>
              } @else {
                <p><strong>{{ auth.currentLang() === 'am' ? 'ሙሉ ስም' : 'Full Name' }}:</strong> {{ sel.ownerFullName || '—' }}</p>
                <p><strong>{{ 'REGISTRY.ID_LAST4' | translate }}:</strong> {{ sel.ownerNationalIdLast4 || '—' }}</p>
              }
              <p><strong>{{ auth.currentLang() === 'am' ? 'የመዝገብ ሁኔታ' : 'Registry Status' }}:</strong> <span class="ah-badge">{{ sel.registryStatus }}</span></p>
              @if (sel.registryRequestedAtUtc) {
                <p class="meta">{{ 'REGISTRY.CHECKED_AT' | translate }}: {{ sel.registryRequestedAtUtc | date:'short' }}</p>
              }
              @if (sel.registryResultNote) {
                <p class="meta">{{ sel.registryResultNote }}</p>
              }
            </section>
          </div>

          <div class="actions">
            <button class="ah-btn ah-btn-primary" type="button" [disabled]="checking()" (click)="sendCheck(sel.id)">
              {{ checking() ? '...' : (auth.currentLang() === 'am' ? 'መዝገብ ፈትሽ' : 'Check Registry') }}
            </button>
            @if (sel.registryStatus === 'Match' || sel.registryStatus === 'SkippedTrustedOrg') {
              <a class="ah-btn ah-btn-outline" routerLink="/admin/assign-checker">{{ 'REGISTRY.ASSIGN_CHECKER' | translate }}</a>
            }
          </div>
        </div>
      }
    </section>
  `,
  styles: [`
    .reg-page { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .banner { background: #fff3cd; color: #664d03; border: 1px solid #ffecb5; padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .filters { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: var(--ah-space-2); }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    th, td { text-align: left; padding: 8px; border-bottom: 1px solid var(--ah-border); }
    .details-card { display: flex; flex-direction: column; gap: var(--ah-space-3); border-color: var(--ah-accent, #C5A46D); }
    .details-head { display: flex; justify-content: space-between; align-items: center; }
    .details-head h2 { margin: 0; }
    .details-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-4); }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .actions { display: flex; gap: var(--ah-space-2); align-items: center; flex-wrap: wrap; }
    .empty { color: var(--ah-text-muted); text-align: center; padding: var(--ah-space-4); }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminRegistryComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  readonly banner = signal('');
  readonly items = signal<RegistryQueueItem[]>([]);
  readonly selected = signal<RegistryQueueItem | null>(null);
  readonly checking = signal(false);
  readonly msg = signal('');
  readonly err = signal('');

  searchTerm = '';
  purposeFilter = 'all';
  posterFilter = 'all';
  statusFilter = 'all';

  readonly filteredItems = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    return this.items().filter((x) => {
      if (this.purposeFilter !== 'all' && x.purpose !== this.purposeFilter) return false;
      if (this.posterFilter !== 'all' && x.posterType !== this.posterFilter) return false;
      if (this.statusFilter !== 'all' && x.registryStatus !== this.statusFilter) return false;
      if (!q) return true;
      return x.title.toLowerCase().includes(q) || (x.neighborhood || '').toLowerCase().includes(q);
    });
  });

  ngOnInit(): void {
    this.load();
  }

  purposeLabel(p?: string): string {
    if (p === 'ForSale') return this.auth.currentLang() === 'am' ? 'ሽያጭ' : 'Sale';
    if (p === 'ShortTerm') return this.auth.currentLang() === 'am' ? 'አጭር ቆይታ' : 'Short-term';
    return this.auth.currentLang() === 'am' ? 'ኪራይ' : 'Rent';
  }

  load(): void {
    this.http.get<{ banner: string; items: RegistryQueueItem[] }>(`${API_CONFIG.baseUrl}/api/admin/registry/queue`).subscribe({
      next: (res) => {
        this.banner.set(res.banner);
        this.items.set(res.items);
        const sel = this.selected();
        if (sel) {
          this.selected.set(res.items.find((x) => x.id === sel.id) ?? null);
        }
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not load registry queue.')
    });
  }

  sendCheck(id: string): void {
    this.checking.set(true);
    this.msg.set('');
    this.err.set('');
    this.http.post<{ status: string; note: string }>(`${API_CONFIG.baseUrl}/api/admin/registry/listings/${id}/check`, {}).subscribe({
      next: (res) => {
        this.checking.set(false);
        this.msg.set(`Registry check completed: ${res.status} — ${res.note}`);
        this.load();
      },
      error: (e) => {
        this.checking.set(false);
        this.err.set(e?.error?.detail || 'Registry check failed.');
      }
    });
  }
}
