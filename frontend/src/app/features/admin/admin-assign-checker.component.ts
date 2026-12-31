import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface AssignableListing {
  id: string;
  title: string;
  posterType: string;
  neighborhood?: string;
  registryStatus?: string;
  inspectionStatus?: string;
  assignedCheckerId?: string | null;
}

interface CheckerItem {
  id: string;
  fullName: string;
  email: string;
  isActive: boolean;
}

@Component({
  selector: 'app-admin-assign-checker',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="ah-card page-card">
      <h1>{{ 'ADMIN_NAV.ASSIGN_CHECKER' | translate }}</h1>
      <p class="muted">Select a listing that passed the registry check and assign an active checker.</p>

      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (loading()) {
        <p class="muted">{{ 'COMMON.LOADING' | translate }}</p>
      } @else if (listings().length === 0) {
        <p class="muted">No listings are waiting for checker assignment.</p>
      } @else {
        <div class="list">
          @for (item of listings(); track item.id) {
            <article class="ah-card row-card">
              <div>
                <div class="title-row">
                  <strong>{{ item.title }}</strong>
                  <span class="ah-badge">{{ item.posterType }}</span>
                  <span class="ah-badge">{{ item.registryStatus || 'Match' }}</span>
                </div>
                <p class="meta">{{ item.neighborhood || 'Addis Ababa' }} · {{ item.inspectionStatus || 'PendingAssignment' }}</p>
              </div>
              <div class="assign-controls">
                <select class="ah-input" [(ngModel)]="selectedChecker[item.id]">
                  <option value="">Select checker</option>
                  @for (c of activeCheckers(); track c.id) {
                    <option [value]="c.id">{{ c.fullName }} ({{ c.email }})</option>
                  }
                </select>
                <button class="ah-btn ah-btn-primary" type="button" [disabled]="!selectedChecker[item.id]" (click)="assign(item.id)">
                  Assign
                </button>
              </div>
            </article>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .page-card { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .row-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .title-row { display: flex; align-items: center; gap: var(--ah-space-2); flex-wrap: wrap; }
    .meta, .muted { color: var(--ah-text-muted); margin: 4px 0 0; font-size: 0.9rem; }
    .assign-controls { display: flex; gap: var(--ah-space-2); align-items: center; flex-wrap: wrap; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminAssignCheckerComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  readonly loading = signal(true);
  readonly listings = signal<AssignableListing[]>([]);
  readonly activeCheckers = signal<CheckerItem[]>([]);
  readonly msg = signal('');
  readonly err = signal('');
  selectedChecker: Record<string, string> = {};

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.err.set('');
    this.http.get<AssignableListing[]>(`${this.base}/api/admin/listings`).subscribe({
      next: (list) => {
        this.listings.set(list.filter((x) => !x.assignedCheckerId && (x.registryStatus === 'Match' || x.registryStatus === 'SkippedTrustedOrg' || x.inspectionStatus === 'PendingAssignment')));
        this.loading.set(false);
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || 'Could not load listings.');
      }
    });
    this.http.get<CheckerItem[]>(`${this.base}/api/admin/checkers`).subscribe({
      next: (checkers) => this.activeCheckers.set(checkers.filter((c) => c.isActive)),
      error: () => {}
    });
  }

  assign(listingId: string): void {
    const checkerId = this.selectedChecker[listingId];
    if (!checkerId) return;
    this.msg.set('');
    this.err.set('');
    this.http.post(`${this.base}/api/admin/listings/${listingId}/assign-checker`, { checkerId }).subscribe({
      next: () => {
        this.msg.set('Checker assigned.');
        this.load();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not assign checker.')
    });
  }
}
