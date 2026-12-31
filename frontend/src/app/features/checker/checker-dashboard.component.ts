import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { CheckerService } from '../../core/services/checker.service';
import { CheckerAssignment } from '../../core/models/verification-admin.models';

@Component({
  selector: 'app-checker-dashboard',
  standalone: true,
  imports: [DatePipe, FormsModule, TranslatePipe],
  template: `
    <section class="ah-container" style="padding: var(--ah-space-5) var(--ah-space-4);">
      <h1 style="margin: 0 0 var(--ah-space-1);">{{ 'CHECKER.TITLE' | translate }}</h1>
      <p style="margin: 0 0 var(--ah-space-5); color: var(--ah-text-muted);">{{ 'CHECKER.SUBTITLE' | translate }}</p>

      <div class="stats-grid">
        <div class="ah-card stat-card"><span class="stat-label">Assigned</span><strong class="stat-val">{{ assignedCount() }}</strong></div>
        <div class="ah-card stat-card"><span class="stat-label">Express</span><strong class="stat-val">{{ expressCount() }}</strong></div>
        <div class="ah-card stat-card"><span class="stat-label">Completed</span><strong class="stat-val">{{ completedCount() }}</strong></div>
        <div class="ah-card stat-card"><span class="stat-label">Rejected</span><strong class="stat-val">{{ rejectedCount() }}</strong></div>
      </div>

      <div class="toolbar">
        <div class="tabs">
          <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'active'" [class.ah-btn-outline]="tab() !== 'active'" (click)="tab.set('active')">Active</button>
          <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'completed'" [class.ah-btn-outline]="tab() !== 'completed'" (click)="tab.set('completed')">Completed</button>
          <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'history'" [class.ah-btn-outline]="tab() !== 'history'" (click)="tab.set('history')">History</button>
        </div>
        <input class="ah-input" style="max-width: 260px;" type="text" [(ngModel)]="searchTerm" placeholder="Search title or neighborhood..." />
      </div>

      @if (message()) {
        <div class="ok-msg">{{ message() }}</div>
      }
      @if (error()) {
        <div class="err-msg">{{ error() }}</div>
      }

      @if (loading()) {
        <p style="color: var(--ah-text-muted);">{{ 'COMMON.LOADING' | translate }}</p>
      } @else if (filteredAssignments().length === 0) {
        <div class="ah-card" style="padding: var(--ah-space-5);">
          <p style="margin: 0; color: var(--ah-text-muted);">{{ 'CHECKER.NO_ASSIGNMENTS' | translate }}</p>
        </div>
      } @else {
        <div style="display: grid; gap: var(--ah-space-4);">
          @for (item of filteredAssignments(); track item.inspectionId) {
            <div class="ah-card" style="padding: var(--ah-space-5);">
              <div style="display: flex; justify-content: space-between; gap: var(--ah-space-4); flex-wrap: wrap;">
                <div>
                  <div style="display: flex; gap: 8px; align-items: center; flex-wrap: wrap;">
                    <h2 style="margin: 0;">{{ item.listingTitle }}</h2>
                    @if (item.posterType === 'Agent') {
                      <span class="ah-badge" style="background: var(--ah-accent, #C5A46D); color: var(--ah-primary-dark, #2E1D14);">{{ 'CHECKER.POSTED_BY_AGENT' | translate }}</span>
                    }
                    @if (item.isExpress) {
                      <span class="ah-badge" style="background: var(--ah-primary); color: var(--ah-on-primary);">{{ 'PAYMENT.URGENT_BADGE' | translate }}</span>
                    }
                    <span class="ah-badge">{{ item.status }}</span>
                  </div>
                  <p style="margin: 4px 0 0; color: var(--ah-text-muted);">
                    {{ item.neighborhood }} · {{ item.purpose }} · {{ item.priceEtb.toLocaleString() }} ETB
                    @if (item.areaSqm) { · {{ item.areaSqm }} {{ 'LISTINGS.SQM_UNIT' | translate }} }
                  </p>
                  @if (item.ownerName) {
                    <p style="margin: 4px 0 0; font-size: 0.9rem;">
                      <strong>{{ item.posterType || 'Owner' }}:</strong> {{ item.ownerName }}
                      @if (item.ownerPhone) { · {{ item.ownerPhone }} }
                    </p>
                  }
                  @if (item.isExpress && item.expressInspectionDeadlineUtc) {
                    <p style="margin: 4px 0 0; font-size: 0.85rem; color: var(--ah-warning);">
                      Deadline: {{ item.expressInspectionDeadlineUtc | date:'medium' }}
                    </p>
                  }
                </div>
                <div style="display: flex; align-items: center; gap: var(--ah-space-3);">
                  <button type="button" class="ah-btn ah-btn-primary" (click)="select(item)">
                    {{ 'CHECKER.INSPECT_BTN' | translate }}
                  </button>
                </div>
              </div>

              @if (selectedListingId() === item.listingId) {
                <form (ngSubmit)="submit(item.listingId)" class="inspect-form">
                  <label class="field">
                    {{ 'CHECKER.VISIT_DATE' | translate }}
                    <input type="date" class="ah-input" name="visitDate" [(ngModel)]="visitDate" required />
                  </label>
                  <label class="check">
                    <input type="checkbox" name="availabilityConfirmed" [(ngModel)]="availabilityConfirmed" />
                    {{ 'CHECKER.AVAILABILITY_CONFIRMED' | translate }}
                  </label>
                  <label class="check">
                    <input type="checkbox" name="priceConfirmed" [(ngModel)]="priceConfirmed" />
                    {{ 'CHECKER.PRICE_CONFIRMED' | translate }}
                  </label>
                  <label class="check">
                    <input type="checkbox" name="rightToTransactConfirmed" [(ngModel)]="rightToTransactConfirmed" />
                    {{ 'CHECKER.RIGHT_TO_TRANSACT' | translate }}
                  </label>
                  @if (item.posterType === 'Agent' && approve) {
                    <label class="check">
                      <input type="checkbox" name="enteredHouseConfirmed" [(ngModel)]="enteredHouseConfirmed" />
                      {{ 'CHECKER.ENTERED_HOUSE' | translate }}
                    </label>
                    <label class="check">
                      <input type="checkbox" name="photosMatchConfirmed" [(ngModel)]="photosMatchConfirmed" />
                      {{ 'CHECKER.PHOTOS_MATCH' | translate }}
                    </label>
                  }
                  <label class="field">
                    {{ 'CHECKER.CORRECT_AREA' | translate }}
                    <input type="number" min="0.01" step="0.01" class="ah-input" name="correctedAreaSqm" [(ngModel)]="correctedAreaSqm" />
                  </label>
                  @if (correctedAreaSqm) {
                    <label class="field">
                      {{ 'CHECKER.CORRECTION_REASON' | translate }}
                      <input type="text" class="ah-input" name="correctionReason" [(ngModel)]="correctionReason" required />
                    </label>
                  }
                  <label class="field">
                    {{ 'CHECKER.NOTES' | translate }}
                    <textarea class="ah-input" name="notes" rows="3" [(ngModel)]="notes"></textarea>
                  </label>
                  <label class="field">
                    {{ 'CHECKER.DECISION' | translate }}
                    <select class="ah-input" name="approve" [(ngModel)]="approve">
                      <option [ngValue]="true">{{ 'CHECKER.APPROVE' | translate }}</option>
                      <option [ngValue]="false">{{ 'CHECKER.REJECT' | translate }}</option>
                    </select>
                  </label>
                  @if (!approve) {
                    <label class="field">
                      {{ 'CHECKER.REJECTION_REASON' | translate }}
                      <input type="text" class="ah-input" name="rejectionReason" [(ngModel)]="rejectionReason" required />
                    </label>
                  }
                  <div style="display: flex; gap: var(--ah-space-3);">
                    <button type="submit" class="ah-btn ah-btn-primary" [disabled]="submitting()">
                      {{ 'CHECKER.SUBMIT' | translate }}
                    </button>
                    <button type="button" class="ah-btn ah-btn-outline" (click)="selectedListingId.set(null)">
                      {{ 'COMMON.CANCEL' | translate }}
                    </button>
                  </div>
                </form>
              }
            </div>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); margin-bottom: var(--ah-space-4); }
    .stat-card { display: flex; flex-direction: column; gap: 4px; }
    .stat-label { color: var(--ah-text-muted); font-size: 0.85rem; }
    .stat-val { font-size: 1.6rem; color: var(--ah-primary); }
    .toolbar { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; margin-bottom: var(--ah-space-4); }
    .tabs { display: flex; gap: var(--ah-space-2); }
    .inspect-form { margin-top: var(--ah-space-4); border-top: 1px solid var(--ah-border); padding-top: var(--ah-space-4); display: grid; gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .check { display: flex; gap: 8px; align-items: center; font-size: 0.9rem; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class CheckerDashboardComponent implements OnInit {
  private readonly checkerService = inject(CheckerService);

  readonly assignments = signal<CheckerAssignment[]>([]);
  readonly loading = signal(true);
  readonly submitting = signal(false);
  readonly selectedListingId = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly tab = signal<'active' | 'completed' | 'history'>('active');
  searchTerm = '';

  readonly assignedCount = computed(() => this.assignments().filter((x) => x.status === 'Assigned' || x.status === 'PendingAssignment').length);
  readonly expressCount = computed(() => this.assignments().filter((x) => x.isExpress && x.status === 'Assigned').length);
  readonly completedCount = computed(() => this.assignments().filter((x) => x.status === 'Approved').length);
  readonly rejectedCount = computed(() => this.assignments().filter((x) => x.status === 'Rejected').length);

  readonly filteredAssignments = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    return this.assignments().filter((x) => {
      const inTab = this.tab() === 'active'
        ? (x.status === 'Assigned' || x.status === 'PendingAssignment')
        : this.tab() === 'completed'
          ? x.status === 'Approved'
          : (x.status === 'Approved' || x.status === 'Rejected');
      if (!inTab) return false;
      if (!q) return true;
      return x.listingTitle.toLowerCase().includes(q) || x.neighborhood.toLowerCase().includes(q);
    });
  });

  visitDate = new Date().toISOString().slice(0, 10);
  availabilityConfirmed = true;
  priceConfirmed = true;
  rightToTransactConfirmed = true;
  enteredHouseConfirmed = false;
  photosMatchConfirmed = false;
  notes = '';
  correctedAreaSqm: number | null = null;
  correctionReason = '';
  approve = true;
  rejectionReason = '';

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.checkerService.getAssignments().subscribe({
      next: (list) => {
        this.assignments.set(list);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.detail || 'Failed to load assignments.');
        this.loading.set(false);
      }
    });
  }

  select(item: CheckerAssignment): void {
    this.selectedListingId.set(item.listingId);
    this.enteredHouseConfirmed = false;
    this.photosMatchConfirmed = false;
    this.message.set(null);
    this.error.set(null);
  }

  submit(listingId: string): void {
    const item = this.assignments().find((x) => x.listingId === listingId);
    if (this.approve && item?.posterType === 'Agent' && (!this.enteredHouseConfirmed || !this.photosMatchConfirmed)) {
      this.error.set(
        document.documentElement.lang === 'am'
          ? 'በደላላ ለተለጠፈ ቤት ከማጽደቅዎ በፊት ወደ ቤቱ መግባትዎን እና ፎቶዎቹ መዛመዳቸውን ያረጋግጡ።'
          : 'For agent-posted listings, confirm you entered the house and that photos match the house before approving.'
      );
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    this.message.set(null);
    this.checkerService.submitInspection(listingId, {
      visitDate: this.visitDate,
      availabilityConfirmed: this.availabilityConfirmed,
      priceConfirmed: this.priceConfirmed,
      rightToTransactConfirmed: this.rightToTransactConfirmed,
      enteredHouseConfirmed: this.enteredHouseConfirmed,
      photosMatchConfirmed: this.photosMatchConfirmed,
      notes: this.notes || undefined,
      correctedAreaSqm: this.correctedAreaSqm ?? undefined,
      correctionReason: this.correctedAreaSqm ? (this.correctionReason || undefined) : undefined,
      approve: this.approve,
      rejectionReason: this.approve ? undefined : this.rejectionReason
    }).subscribe({
      next: () => {
        this.submitting.set(false);
        this.selectedListingId.set(null);
        this.message.set('Inspection submitted.');
        this.load();
      },
      error: (err) => {
        this.submitting.set(false);
        this.error.set(err?.error?.detail || err?.error?.title || 'Failed to submit inspection.');
      }
    });
  }
}
