import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { CheckerService } from '../../core/services/checker.service';
import { CheckerAssignment } from '../../core/models/verification-admin.models';

@Component({
  selector: 'app-checker-dashboard',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="ah-container" style="padding: var(--space-8) var(--space-4);">
      <h1 class="ah-section-title">{{ 'CHECKER.TITLE' | translate }}</h1>
      <p class="ah-muted" style="margin-bottom: var(--space-6);">{{ 'CHECKER.SUBTITLE' | translate }}</p>

      @if (message()) {
        <div class="ah-alert ah-alert-success" style="margin-bottom: var(--space-4);">{{ message() }}</div>
      }
      @if (error()) {
        <div class="ah-alert ah-alert-error" style="margin-bottom: var(--space-4);">{{ error() }}</div>
      }

      @if (loading()) {
        <p class="ah-muted">{{ 'COMMON.LOADING' | translate }}</p>
      } @else if (assignments().length === 0) {
        <div class="ah-card" style="padding: var(--space-6);">
          <p class="ah-muted">{{ 'CHECKER.NO_ASSIGNMENTS' | translate }}</p>
        </div>
      } @else {
        <div style="display: grid; gap: var(--space-4);">
          @for (item of assignments(); track item.inspectionId) {
            <div class="ah-card" style="padding: var(--space-5);">
              <div style="display: flex; justify-content: space-between; gap: var(--space-4); flex-wrap: wrap;">
                <div>
                  <h2 style="margin: 0 0 var(--space-1);">{{ item.listingTitle }}</h2>
                  <p class="ah-muted" style="margin: 0;">
                    {{ item.neighborhood }} &middot; {{ item.purpose }} &middot; {{ item.priceEtb }} ETB
                    @if (item.areaSqm) { &middot; {{ item.areaSqm }} {{ 'LISTINGS.SQM_UNIT' | translate }} }
                  </p>
                </div>
                <div style="display: flex; align-items: center; gap: var(--space-3);">
                  <span class="ah-badge">{{ item.status }}</span>
                  <button type="button" class="ah-btn ah-btn-primary" (click)="select(item)">
                    {{ 'CHECKER.INSPECT_BTN' | translate }}
                  </button>
                </div>
              </div>

              @if (selectedListingId() === item.listingId) {
                <form (ngSubmit)="submit(item.listingId)" style="margin-top: var(--space-5); border-top: 1px solid var(--color-border); padding-top: var(--space-4); display: grid; gap: var(--space-3);">
                  <label class="ah-label">
                    {{ 'CHECKER.VISIT_DATE' | translate }}
                    <input type="date" class="ah-input" name="visitDate" [(ngModel)]="visitDate" required />
                  </label>
                  <label style="display: flex; gap: var(--space-2); align-items: center;">
                    <input type="checkbox" name="availabilityConfirmed" [(ngModel)]="availabilityConfirmed" />
                    {{ 'CHECKER.AVAILABILITY_CONFIRMED' | translate }}
                  </label>
                  <label style="display: flex; gap: var(--space-2); align-items: center;">
                    <input type="checkbox" name="priceConfirmed" [(ngModel)]="priceConfirmed" />
                    {{ 'CHECKER.PRICE_CONFIRMED' | translate }}
                  </label>
                  <label style="display: flex; gap: var(--space-2); align-items: center;">
                    <input type="checkbox" name="rightToTransactConfirmed" [(ngModel)]="rightToTransactConfirmed" />
                    {{ 'CHECKER.RIGHT_TO_TRANSACT' | translate }}
                  </label>
                  <label class="ah-label">
                    {{ 'CHECKER.CORRECT_AREA' | translate }}
                    <input type="number" min="0.01" step="0.01" class="ah-input" name="correctedAreaSqm" [(ngModel)]="correctedAreaSqm" />
                  </label>
                  @if (correctedAreaSqm) {
                    <label class="ah-label">
                      {{ 'CHECKER.CORRECTION_REASON' | translate }}
                      <input type="text" class="ah-input" name="correctionReason" [(ngModel)]="correctionReason" required />
                    </label>
                  }
                  <label class="ah-label">
                    {{ 'CHECKER.NOTES' | translate }}
                    <textarea class="ah-input" name="notes" rows="3" [(ngModel)]="notes"></textarea>
                  </label>
                  <label class="ah-label">
                    {{ 'CHECKER.DECISION' | translate }}
                    <select class="ah-input" name="approve" [(ngModel)]="approve">
                      <option [ngValue]="true">{{ 'CHECKER.APPROVE' | translate }}</option>
                      <option [ngValue]="false">{{ 'CHECKER.REJECT' | translate }}</option>
                    </select>
                  </label>
                  @if (!approve) {
                    <label class="ah-label">
                      {{ 'CHECKER.REJECTION_REASON' | translate }}
                      <input type="text" class="ah-input" name="rejectionReason" [(ngModel)]="rejectionReason" required />
                    </label>
                  }
                  <div style="display: flex; gap: var(--space-3);">
                    <button type="submit" class="ah-btn ah-btn-primary" [disabled]="submitting()">
                      {{ 'CHECKER.SUBMIT' | translate }}
                    </button>
                    <button type="button" class="ah-btn ah-btn-secondary" (click)="selectedListingId.set(null)">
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
  `
})
export class CheckerDashboardComponent implements OnInit {
  private readonly checkerService = inject(CheckerService);

  readonly assignments = signal<CheckerAssignment[]>([]);
  readonly loading = signal(true);
  readonly submitting = signal(false);
  readonly selectedListingId = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly error = signal<string | null>(null);

  visitDate = new Date().toISOString().slice(0, 10);
  availabilityConfirmed = true;
  priceConfirmed = true;
  rightToTransactConfirmed = true;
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
    this.message.set(null);
    this.error.set(null);
  }

  submit(listingId: string): void {
    this.submitting.set(true);
    this.error.set(null);
    this.message.set(null);
    this.checkerService.submitInspection(listingId, {
      visitDate: this.visitDate,
      availabilityConfirmed: this.availabilityConfirmed,
      priceConfirmed: this.priceConfirmed,
      rightToTransactConfirmed: this.rightToTransactConfirmed,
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
