import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import {
  AdminDashboard,
  AdminListingQueueItem,
  AdminReportQueueItem,
  AdminVerificationQueueItem
} from '../../core/models/verification-admin.models';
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

      <section class="ah-card form-card">
        <h2>{{ 'ADMIN_CHECKER.CREATE_TITLE' | translate }}</h2>
        <input class="ah-input" type="text" [(ngModel)]="checkerName" [placeholder]="'ADMIN_CHECKER.FULL_NAME' | translate" />
        <input class="ah-input" type="email" [(ngModel)]="checkerEmail" [placeholder]="'ADMIN_CHECKER.EMAIL' | translate" />
        <input class="ah-input" type="text" [(ngModel)]="checkerPhone" [placeholder]="'ADMIN_CHECKER.PHONE' | translate" />
        <input class="ah-input" type="password" [(ngModel)]="checkerPassword" [placeholder]="'ADMIN_CHECKER.PASSWORD' | translate" />
        <button class="ah-btn ah-btn-primary" type="button" (click)="createChecker()">{{ 'ADMIN_CHECKER.CREATE_BTN' | translate }}</button>
      </section>

      <section class="ah-card form-card">
        <h2>{{ 'ADMIN_CHECKER.ASSIGN_BTN' | translate }}</h2>
        <input class="ah-input" type="text" [(ngModel)]="assignListingId" placeholder="Listing ID (GUID)" />
        <input class="ah-input" type="text" [(ngModel)]="assignCheckerId" [placeholder]="'ADMIN_CHECKER.ASSIGN_PLACEHOLDER' | translate" />
        <button class="ah-btn ah-btn-primary" type="button" (click)="assignChecker()">{{ 'ADMIN_CHECKER.ASSIGN_BTN' | translate }}</button>
      </section>
    </div>

    <div class="queues">
      <section class="ah-card queue-card">
        <h2>{{ 'ADMIN.LISTING_QUEUE' | translate }}</h2>
        @if (pendingListings().length === 0) {
          <p class="muted">{{ 'ADMIN.EMPTY_QUEUE' | translate }}</p>
        } @else {
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ 'OWNER.TITLE' | translate }}</th>
                  <th>{{ 'OWNER.POSTER_TYPE' | translate }}</th>
                  <th>{{ 'VERIFICATION.STATUS' | translate }}</th>
                  <th>{{ 'ADMIN_CHECKER.PAYMENT_COL' | translate }}</th>
                  <th>{{ 'ADMIN_CHECKER.INSPECTION_COL' | translate }}</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (item of pendingListings(); track item.id) {
                  <tr>
                    <td>{{ item.title }}</td>
                    <td>{{ item.posterType }}</td>
                    <td><span class="ah-badge">{{ item.status }}</span></td>
                    <td><span class="ah-badge">{{ (item.isPaid ? 'OWNER_FLOW.PAID' : 'OWNER_FLOW.UNPAID') | translate }}</span></td>
                    <td><span class="ah-badge">{{ item.inspectionStatus || 'None' }}</span></td>
                    <td><button class="ah-btn ah-btn-outline" type="button" (click)="selectListing(item.id)">{{ 'ADMIN.SELECT' | translate }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>

      <section class="ah-card queue-card">
        <h2>{{ 'ADMIN.VERIFICATION_QUEUE' | translate }}</h2>
        @if (pendingVerifications().length === 0) {
          <p class="muted">{{ 'ADMIN.EMPTY_QUEUE' | translate }}</p>
        } @else {
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ 'AUTH.FULL_NAME' | translate }}</th>
                  <th>{{ 'VERIFICATION.DOC_TYPE' | translate }}</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (item of pendingVerifications(); track item.id) {
                  <tr>
                    <td>{{ item.userName }}</td>
                    <td>{{ item.documentType }}</td>
                    <td><button class="ah-btn ah-btn-outline" type="button" (click)="submissionId = item.id">{{ 'ADMIN.SELECT' | translate }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>

      <section class="ah-card queue-card">
        <h2>{{ 'ADMIN.REPORT_QUEUE' | translate }}</h2>
        @if (openReports().length === 0) {
          <p class="muted">{{ 'ADMIN.EMPTY_QUEUE' | translate }}</p>
        } @else {
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{{ 'OWNER.TITLE' | translate }}</th>
                  <th>{{ 'ADMIN.REASON' | translate }}</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (item of openReports(); track item.id) {
                  <tr>
                    <td>{{ item.listingTitle }}</td>
                    <td>{{ item.reason }}</td>
                    <td><button class="ah-btn ah-btn-outline" type="button" (click)="selectListing(item.listingId)">{{ 'ADMIN.SELECT' | translate }}</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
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
    .queues { display: flex; flex-direction: column; gap: var(--ah-space-4); margin-top: var(--ah-space-5); }
    .queue-card { overflow: hidden; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; }
    th, td { text-align: left; padding: var(--ah-space-2); border-bottom: 1px solid var(--ah-border); font-size: 0.9rem; }
    .muted { color: var(--ah-text-muted); margin: 0; }
  `]
})
export class AdminDashboardComponent implements OnInit {
  private readonly adminService = inject(AdminService);

  readonly dashboard = signal<AdminDashboard | null>(null);
  readonly pendingListings = signal<AdminListingQueueItem[]>([]);
  readonly pendingVerifications = signal<AdminVerificationQueueItem[]>([]);
  readonly openReports = signal<AdminReportQueueItem[]>([]);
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

  checkerName = '';
  checkerEmail = '';
  checkerPhone = '';
  checkerPassword = '';
  assignListingId = '';
  assignCheckerId = '';

  ngOnInit(): void {
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.adminService.getDashboard().subscribe((d) => this.dashboard.set(d));
    this.adminService.getPendingListings().subscribe((d) => this.pendingListings.set(d));
    this.adminService.getPendingVerifications().subscribe((d) => this.pendingVerifications.set(d));
    this.adminService.getOpenReports().subscribe((d) => this.openReports.set(d));
  }

  selectListing(id: string): void {
    this.listingId = id;
    this.tierListingId = id;
    this.assignListingId = id;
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

  createChecker(): void {
    this.clearFeedback();
    this.adminService.createChecker({
      fullName: this.checkerName,
      email: this.checkerEmail,
      phone: this.checkerPhone || undefined,
      password: this.checkerPassword
    }).subscribe({
      next: (res) => {
        this.assignCheckerId = res.id;
        this.msg.set(`Checker created: ${res.fullName} (${res.id})`);
        this.checkerName = '';
        this.checkerEmail = '';
        this.checkerPhone = '';
        this.checkerPassword = '';
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not create checker.')
    });
  }

  assignChecker(): void {
    this.clearFeedback();
    this.adminService.assignChecker(this.assignListingId, this.assignCheckerId).subscribe({
      next: () => {
        this.msg.set('Checker assigned to listing.');
        this.loadDashboard();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not assign checker.')
    });
  }

  private clearFeedback(): void {
    this.msg.set('');
    this.err.set('');
  }
}
