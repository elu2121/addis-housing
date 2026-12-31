import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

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
  neighborhoodId?: number | null;
  neighborhoodNameEn?: string | null;
  neighborhoodNameAm?: string | null;
  openCount?: number;
  completedCount?: number;
  rejectedCount?: number;
}

interface EligibleResponse {
  exactLocationCheckers: CheckerItem[];
  nearbyLocationCheckers: CheckerItem[];
}

@Component({
  selector: 'app-admin-assign-checker',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="ah-card page-card">
      <h1>{{ auth.currentLang() === 'am' ? 'አረጋጋጭ መመደብ' : 'Assign Checker' }}</h1>
      <p class="muted">{{ auth.currentLang() === 'am' ? 'የመዝገብ ምርመራ ያለፉ ቤቶችን ለንቁ አረጋጋጮች ይመድቡ።' : 'Assign eligible properties to active checkers for physical inspection.' }}</p>

      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      <div class="tabs" role="tablist">
        <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'awaiting'" [class.ah-btn-outline]="tab() !== 'awaiting'" (click)="tab.set('awaiting')">
          {{ auth.currentLang() === 'am' ? 'ምደባን በመጠባበቅ ላይ' : 'Awaiting Assignment' }} ({{ awaitingCount() }})
        </button>
        <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'assigned'" [class.ah-btn-outline]="tab() !== 'assigned'" (click)="tab.set('assigned')">
          {{ auth.currentLang() === 'am' ? 'ተመድቧል' : 'Assigned' }} ({{ assignedCount() }})
        </button>
        <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'submitted'" [class.ah-btn-outline]="tab() !== 'submitted'" (click)="tab.set('submitted')">
          {{ auth.currentLang() === 'am' ? 'የምርመራ ውጤት ቀርቧል' : 'Inspection Submitted' }} ({{ submittedCount() }})
        </button>
      </div>

      @if (loading()) {
        <p class="muted">{{ 'COMMON.LOADING' | translate }}</p>
      } @else if (visibleListings().length === 0) {
        <p class="muted">{{ auth.currentLang() === 'am' ? 'በዚህ ክፍል ውስጥ ምንም ቤቶች የሉም።' : 'No listings in this status.' }}</p>
      } @else {
        <div class="list">
          @for (item of visibleListings(); track item.id) {
            <article class="ah-card row-card">
              <div>
                <div class="title-row">
                  <strong>{{ item.title }}</strong>
                  <span class="ah-badge">{{ item.posterType }}</span>
                  <span class="ah-badge">{{ item.registryStatus || 'Match' }}</span>
                </div>
                <p class="meta">{{ auth.currentLang() === 'am' ? 'ቦታ' : 'Location' }}: {{ item.neighborhood || 'Addis Ababa' }} · {{ item.inspectionStatus || 'PendingAssignment' }}</p>
              </div>
              @if (tab() === 'awaiting') {
                <button class="ah-btn ah-btn-primary" type="button" (click)="findCandidates(item)">
                  {{ auth.currentLang() === 'am' ? 'አረጋጋጮችን ፈልግ' : 'Find Checkers' }}
                </button>
              }
            </article>
          }
        </div>
      }

      @if (selectedListing(); as sel) {
        <div class="ah-card candidates-box">
          <div class="cand-head">
            <h3>{{ sel.title }} — {{ sel.neighborhood || 'Addis Ababa' }}</h3>
            <button class="ah-btn ah-btn-outline" type="button" (click)="selectedListing.set(null)">✕</button>
          </div>

          @if (loadingCandidates()) {
            <p class="muted">{{ 'COMMON.LOADING' | translate }}</p>
          } @else if (exactCheckers().length > 0) {
            <h4>{{ auth.currentLang() === 'am' ? 'በተመሳሳይ ቦታ ያሉ አረጋጋጮች' : 'Exact Location Checkers' }}</h4>
            <div class="list">
              @for (c of exactCheckers(); track c.id) {
                <div class="cand-row">
                  <div>
                    <strong>{{ c.fullName }}</strong>
                    <span class="meta"> · {{ locName(c) }} · {{ auth.currentLang() === 'am' ? 'ክፍት' : 'Open' }}: {{ c.openCount ?? 0 }}</span>
                  </div>
                  <button class="ah-btn ah-btn-primary" type="button" (click)="pendingConfirm.set({ listing: sel, checker: c })">
                    {{ auth.currentLang() === 'am' ? 'ምረጥ' : 'Select' }}
                  </button>
                </div>
              }
            </div>
          } @else if (nearbyCheckers().length > 0) {
            <h4>{{ auth.currentLang() === 'am' ? 'በአቅራቢያ ቦታ ያሉ አረጋጋጮች' : 'Nearby Location Checkers' }}</h4>
            <p class="muted">{{ auth.currentLang() === 'am' ? 'በተመሳሳይ ቦታ ንቁ አረጋጋጭ የለም። በአቅራቢያ ካሉ አረጋጋጮች አንዱን ይምረጡ።' : 'No active checker in the exact location. Choose one from a verified nearby location.' }}</p>
            <div class="list">
              @for (c of nearbyCheckers(); track c.id) {
                <div class="cand-row">
                  <div>
                    <strong>{{ c.fullName }}</strong>
                    <span class="meta"> · {{ locName(c) }} · {{ auth.currentLang() === 'am' ? 'ክፍት' : 'Open' }}: {{ c.openCount ?? 0 }}</span>
                  </div>
                  <button class="ah-btn ah-btn-primary" type="button" (click)="pendingConfirm.set({ listing: sel, checker: c })">
                    {{ auth.currentLang() === 'am' ? 'ምረጥ' : 'Select' }}
                  </button>
                </div>
              }
            </div>
          } @else {
            <p class="muted">{{ auth.currentLang() === 'am' ? 'ምንም ብቁ አረጋጋጭ አልተገኘም። ቤቱ ሳይመደብ ይቆያል።' : 'No eligible checker is available for this location or nearby locations. The listing remains unassigned.' }}</p>
          }
        </div>
      }

      @if (pendingConfirm(); as pc) {
        <div class="ah-card confirm-box" role="dialog" aria-modal="true">
          <h3>{{ auth.currentLang() === 'am' ? 'ምደባን ያረጋግጡ' : 'Confirm Assignment' }}</h3>
          <p><strong>{{ pc.listing.title }}</strong> ({{ pc.listing.neighborhood || 'Addis Ababa' }})</p>
          <p>
            {{ auth.currentLang() === 'am' ? 'አረጋጋጭ' : 'Checker' }}: <strong>{{ pc.checker.fullName }}</strong>
            · {{ auth.currentLang() === 'am' ? 'ቦታ' : 'Location' }}: {{ locName(pc.checker) }}
            · {{ auth.currentLang() === 'am' ? 'ክፍት' : 'Open' }}: {{ pc.checker.openCount ?? 0 }}
          </p>
          <div class="assign-controls">
            <button class="ah-btn ah-btn-primary" type="button" [disabled]="assigning()" (click)="confirmAssign()">
              {{ assigning() ? '...' : (auth.currentLang() === 'am' ? 'ምደባን አረጋግጥ' : 'Confirm Assignment') }}
            </button>
            <button class="ah-btn ah-btn-outline" type="button" [disabled]="assigning()" (click)="pendingConfirm.set(null)">
              {{ 'COMMON.CANCEL' | translate }}
            </button>
          </div>
        </div>
      }
    </section>
  `,
  styles: [`
    .page-card { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .tabs { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-2); }
    .row-card, .cand-row { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .cand-row { padding: 8px 0; border-bottom: 1px solid var(--ah-border); }
    .cand-head { display: flex; justify-content: space-between; align-items: center; }
    .cand-head h3, .candidates-box h4 { margin: 0; }
    .candidates-box { display: flex; flex-direction: column; gap: var(--ah-space-2); border: 1px solid var(--ah-accent, #C5A46D); }
    .title-row { display: flex; align-items: center; gap: var(--ah-space-2); flex-wrap: wrap; }
    .meta, .muted { color: var(--ah-text-muted); margin: 4px 0 0; font-size: 0.9rem; }
    .assign-controls { display: flex; gap: var(--ah-space-2); align-items: center; flex-wrap: wrap; }
    .confirm-box { border: 2px solid var(--ah-accent, #C5A46D); display: flex; flex-direction: column; gap: 8px; }
    .confirm-box h3, .confirm-box p { margin: 0; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminAssignCheckerComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);
  private readonly base = API_CONFIG.baseUrl;

  readonly loading = signal(true);
  readonly loadingCandidates = signal(false);
  readonly assigning = signal(false);
  readonly tab = signal<'awaiting' | 'assigned' | 'submitted'>('awaiting');
  readonly allListings = signal<AssignableListing[]>([]);
  readonly selectedListing = signal<AssignableListing | null>(null);
  readonly exactCheckers = signal<CheckerItem[]>([]);
  readonly nearbyCheckers = signal<CheckerItem[]>([]);
  readonly pendingConfirm = signal<{ listing: AssignableListing; checker: CheckerItem } | null>(null);
  readonly msg = signal('');
  readonly err = signal('');

  readonly awaitingListings = computed(() =>
    this.allListings().filter((x) => !x.assignedCheckerId && (x.registryStatus === 'Match' || x.registryStatus === 'SkippedTrustedOrg' || x.inspectionStatus === 'PendingAssignment'))
  );
  readonly assignedListings = computed(() =>
    this.allListings().filter((x) => !!x.assignedCheckerId && x.inspectionStatus === 'Assigned')
  );
  readonly submittedListings = computed(() =>
    this.allListings().filter((x) => x.inspectionStatus === 'Approved' || x.inspectionStatus === 'Rejected')
  );

  readonly awaitingCount = computed(() => this.awaitingListings().length);
  readonly assignedCount = computed(() => this.assignedListings().length);
  readonly submittedCount = computed(() => this.submittedListings().length);

  readonly visibleListings = computed(() => {
    if (this.tab() === 'assigned') return this.assignedListings();
    if (this.tab() === 'submitted') return this.submittedListings();
    return this.awaitingListings();
  });

  locName(c: CheckerItem): string {
    return (this.auth.currentLang() === 'am' ? c.neighborhoodNameAm : c.neighborhoodNameEn) || c.neighborhoodNameEn || 'Unassigned';
  }

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.err.set('');
    this.http.get<AssignableListing[]>(`${this.base}/api/admin/listings`).subscribe({
      next: (list) => {
        this.allListings.set(list);
        this.loading.set(false);
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || 'Could not load listings.');
      }
    });
  }

  findCandidates(listing: AssignableListing): void {
    this.selectedListing.set(listing);
    this.pendingConfirm.set(null);
    this.loadingCandidates.set(true);
    this.exactCheckers.set([]);
    this.nearbyCheckers.set([]);
    this.err.set('');
    this.http.get<EligibleResponse>(`${this.base}/api/admin/listings/${listing.id}/eligible-checkers`).subscribe({
      next: (res) => {
        this.loadingCandidates.set(false);
        this.exactCheckers.set(res.exactLocationCheckers ?? []);
        this.nearbyCheckers.set(res.nearbyLocationCheckers ?? []);
      },
      error: (e) => {
        this.loadingCandidates.set(false);
        this.err.set(e?.error?.detail || 'Could not load eligible checkers.');
      }
    });
  }

  confirmAssign(): void {
    const pc = this.pendingConfirm();
    if (!pc || this.assigning()) return;
    this.assigning.set(true);
    this.msg.set('');
    this.err.set('');
    this.http.post(`${this.base}/api/admin/listings/${pc.listing.id}/assign-checker`, { checkerId: pc.checker.id }).subscribe({
      next: () => {
        this.assigning.set(false);
        this.pendingConfirm.set(null);
        this.selectedListing.set(null);
        this.msg.set(this.auth.currentLang() === 'am' ? 'አረጋጋጭ ተመድቧል።' : 'Checker assigned.');
        this.load();
      },
      error: (e) => {
        this.assigning.set(false);
        this.pendingConfirm.set(null);
        this.err.set(e?.error?.detail || 'Could not assign checker.');
      }
    });
  }
}
