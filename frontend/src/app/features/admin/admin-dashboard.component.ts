import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { AdminDashboard } from '../../core/models/verification-admin.models';
import { AdminService } from '../../core/services/admin.service';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <div class="hub-header">
      <h1>{{ 'PAGES.ADMIN_TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'PAGES.ADMIN_DESC' | translate }}</p>
    </div>

    @if (dashboard(); as d) {
      <div class="stats-grid">
        <div class="ah-card stat-card">
          <span class="stat-label">{{ 'ADMIN.PENDING_LISTINGS' | translate }}</span>
          <strong class="stat-val">{{ d.pendingListingsCount }}</strong>
        </div>
        <div class="ah-card stat-card">
          <span class="stat-label">{{ 'ADMIN.SUSPENDED_LISTINGS' | translate }}</span>
          <strong class="stat-val">{{ d.suspendedListingsCount }}</strong>
        </div>
        <div class="ah-card stat-card">
          <span class="stat-label">{{ 'ADMIN.PENDING_VERIFICATIONS' | translate }}</span>
          <strong class="stat-val">{{ d.pendingVerificationsCount }}</strong>
        </div>
        <div class="ah-card stat-card">
          <span class="stat-label">{{ 'ADMIN.OPEN_REPORTS' | translate }}</span>
          <strong class="stat-val">{{ d.openReportsCount }}</strong>
        </div>
      </div>
    }

    @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
    @if (err()) { <div class="err-msg">{{ err() }}</div> }

    <div class="admin-grid">
      <section class="ah-card form-card">
        <h2>{{ 'ADMIN.MODERATE_LISTING' | translate }}</h2>
        <input class="ah-input" type="text" [(ngModel)]="listingId" placeholder="Listing ID (GUID)" />
        <select class="ah-input" [(ngModel)]="listingAction">
          <option value="Approve">Approve</option>
          <option value="Reject">Reject</option>
          <option value="Suspend">Suspend</option>
          <option value="Restore">Restore</option>
        </select>
        <input class="ah-input" type="text" [(ngModel)]="listingReason" placeholder="Reason (required for Reject/Suspend)" />
        <button class="ah-btn ah-btn-primary" type="button" (click)="moderateListing()">{{ 'COMMON.SUBMIT' | translate }}</button>
      </section>

      <section class="ah-card form-card">
        <h2>{{ 'ADMIN.ASSIGN_TIER' | translate }}</h2>
        <input class="ah-input" type="text" [(ngModel)]="tierListingId" placeholder="Listing ID (GUID)" />
        <select class="ah-input" [(ngModel)]="tierValue">
          <option value="Free">Free</option>
          <option value="Featured">Featured</option>
          <option value="Premium">Premium</option>
        </select>
        <button class="ah-btn ah-btn-primary" type="button" (click)="assignTier()">{{ 'COMMON.SAVE' | translate }}</button>
      </section>

      <section class="ah-card form-card">
        <h2>{{ 'ADMIN.REVIEW_VERIFICATION' | translate }}</h2>
        <input class="ah-input" type="text" [(ngModel)]="submissionId" placeholder="Submission ID (GUID)" />
        <select class="ah-input" [(ngModel)]="verApprove">
          <option [ngValue]="true">Approve</option>
          <option [ngValue]="false">Reject</option>
        </select>
        <input class="ah-input" type="text" [(ngModel)]="verReason" placeholder="Rejection reason (if rejecting)" />
        <button class="ah-btn ah-btn-primary" type="button" (click)="reviewVerification()">{{ 'COMMON.SUBMIT' | translate }}</button>
      </section>

      <section class="ah-card form-card">
        <h2>{{ 'ADMIN.USER_STATUS' | translate }}</h2>
        <input class="ah-input" type="text" [(ngModel)]="targetUserId" placeholder="User ID (GUID)" />
        <select class="ah-input" [(ngModel)]="userActive">
          <option [ngValue]="true">Activate</option>
          <option [ngValue]="false">Deactivate</option>
        </select>
        <input class="ah-input" type="text" [(ngModel)]="userReason" placeholder="Reason (optional)" />
        <button class="ah-btn ah-btn-primary" type="button" (click)="setUserActive()">{{ 'COMMON.SAVE' | translate }}</button>
      </section>
    </div>
  `,
  styles: [`
    .hub-header { margin: var(--ah-space-4) 0; }
    .subtitle { color: var(--ah-text-muted); margin: 0; }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: var(--ah-space-3); margin-bottom: var(--ah-space-5); }
    .stat-card { display: flex; flex-direction: column; gap: var(--ah-space-1); }
    .stat-label { color: var(--ah-text-muted); font-size: 0.875rem; }
    .stat-val { font-size: 1.75rem; color: var(--ah-primary); }
    .admin-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: var(--ah-space-4); }
    .form-card { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4); }
  `]
})
export class AdminDashboardComponent implements OnInit {
  private readonly adminService = inject(AdminService);

  readonly dashboard = signal<AdminDashboard | null>(null);
  readonly msg = signal('');
  readonly err = signal('');

  listingId = '';
  listingAction: 'Approve' | 'Reject' | 'Suspend' | 'Restore' = 'Approve';
  listingReason = '';

  tierListingId = '';
  tierValue: 'Free' | 'Featured' | 'Premium' = 'Free';

  submissionId = '';
  verApprove = true;
  verReason = '';

  targetUserId = '';
  userActive = true;
  userReason = '';

  ngOnInit(): void {
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.adminService.getDashboard().subscribe((d) => this.dashboard.set(d));
  }

  moderateListing(): void {
    this.clearFeedback();
    this.adminService.moderateListing(this.listingId, this.listingAction, this.listingReason).subscribe({
      next: () => {
        this.msg.set('Listing moderation updated.');
        this.loadDashboard();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Moderation failed.')
    });
  }

  assignTier(): void {
    this.clearFeedback();
    this.adminService.assignTier(this.tierListingId, this.tierValue).subscribe({
      next: () => this.msg.set('Listing tier updated.'),
      error: (e) => this.err.set(e?.error?.detail || 'Tier assignment failed.')
    });
  }

  reviewVerification(): void {
    this.clearFeedback();
    this.adminService.reviewVerification(this.submissionId, this.verApprove, this.verReason).subscribe({
      next: () => {
        this.msg.set('Verification reviewed.');
        this.loadDashboard();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Verification review failed.')
    });
  }

  setUserActive(): void {
    this.clearFeedback();
    this.adminService.setUserActive(this.targetUserId, this.userActive, this.userReason).subscribe({
      next: () => this.msg.set('User status updated.'),
      error: (e) => this.err.set(e?.error?.detail || 'User update failed.')
    });
  }

  private clearFeedback(): void {
    this.msg.set('');
    this.err.set('');
  }
}
