import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import {
  AdminDashboard,
  AdminListingQueueItem,
  AdminReportQueueItem,
  AdminVerificationQueueItem
} from '../../core/models/verification-admin.models';
import { AdminService } from '../../core/services/admin.service';

type AdminSection = 'overview' | 'listings' | 'checkers' | 'reports' | 'verifications' | 'users' | 'messages' | 'fees';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, TranslatePipe],
  template: `
    <div class="admin-shell">
      <main class="admin-main">
        <div class="hub-header">
          <div>
            <h1>{{ 'PAGES.ADMIN_TITLE' | translate }}</h1>
            <p class="subtitle">{{ 'PAGES.ADMIN_DESC' | translate }}</p>
          </div>
          <button type="button" class="ah-btn ah-btn-outline" (click)="exportReportsCsv()">
            Download Reports CSV
          </button>
        </div>

        @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
        @if (err()) { <div class="err-msg">{{ err() }}</div> }

        @if (section() === 'overview') {
          @if (dashboard(); as d) {
            <div class="stats-grid">
              <a class="ah-card stat-card stat-link" routerLink="/admin/listings">
                <span class="stat-label">{{ 'ADMIN.PENDING_LISTINGS' | translate }}</span>
                <strong class="stat-val">{{ d.pendingListingsCount }}</strong>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/listings" [queryParams]="{ status: 'Suspended' }">
                <span class="stat-label">{{ 'ADMIN.SUSPENDED_LISTINGS' | translate }}</span>
                <strong class="stat-val">{{ d.suspendedListingsCount }}</strong>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/verifications">
                <span class="stat-label">{{ 'ADMIN.PENDING_VERIFICATIONS' | translate }}</span>
                <strong class="stat-val">{{ d.pendingVerificationsCount }}</strong>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/reports">
                <span class="stat-label">{{ 'ADMIN.OPEN_REPORTS' | translate }}</span>
                <strong class="stat-val">{{ d.openReportsCount }}</strong>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/registry">
                <span class="stat-label">Pending Registry Checks</span>
                <strong class="stat-val">{{ d.pendingRegistryChecksCount ?? 0 }}</strong>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/assign-checker">
                <span class="stat-label">Waiting for Checker</span>
                <strong class="stat-val">{{ d.waitingForCheckerAssignmentCount ?? 0 }}</strong>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/listings">
                <span class="stat-label">Awaiting Final Approval</span>
                <strong class="stat-val">{{ d.inspectionsAwaitingApprovalCount ?? 0 }}</strong>
              </a>
            </div>
          }
          <div class="ah-card">
            <h2>Quick Controls</h2>
            <p class="muted">Use the left sidebar to publish listings, manage checkers, review seeker reports, verify IDs, answer contact messages, and view fee settings.</p>
          </div>
        }

        @if (section() === 'listings') {
          <div class="admin-grid">
            <section class="ah-card form-card">
              <h2>{{ 'ADMIN.MODERATE_LISTING' | translate }}</h2>
              <input class="ah-input" type="text" [(ngModel)]="listingId" placeholder="Listing ID (GUID)" />
              <select class="ah-input" [(ngModel)]="listingAction">
                <option value="Approve">Approve & Publish</option>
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
          </div>

          <section class="ah-card queue-card">
            <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;margin-bottom:10px;">
              <h2 style="margin:0;">{{ 'ADMIN.LISTING_QUEUE' | translate }}</h2>
              @if (statusFilter()) {
                <span style="display:inline-flex;align-items:center;gap:6px;">
                  <span class="ah-badge">Filter: {{ statusFilter() }}</span>
                  <button class="ah-btn ah-btn-outline" type="button" (click)="statusFilter.set('')">Clear filter</button>
                </span>
              }
            </div>
            @if (!statusFilter()) {
              <div style="display:flex;gap:8px;flex-wrap:wrap;margin-bottom:12px;">
                <button type="button" class="ah-btn" [class.ah-btn-primary]="listingTab() === 'ready'" [class.ah-btn-outline]="listingTab() !== 'ready'" (click)="listingTab.set('ready')">Ready to publish ({{ readyToPublishCount() }})</button>
                <button type="button" class="ah-btn" [class.ah-btn-primary]="listingTab() === 'rejected'" [class.ah-btn-outline]="listingTab() !== 'rejected'" (click)="listingTab.set('rejected')">Rejected ({{ rejectedCount() }})</button>
                <button type="button" class="ah-btn" [class.ah-btn-primary]="listingTab() === 'published'" [class.ah-btn-outline]="listingTab() !== 'published'" (click)="listingTab.set('published')">Published ({{ publishedCount() }})</button>
              </div>
            }
            @if (filteredListings().length === 0) {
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
                    @for (item of filteredListings(); track item.id) {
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
        }

        @if (section() === 'checkers') {
          <div class="admin-grid">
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

          <section class="ah-card queue-card">
            <h2>Checker Workload</h2>
            @if (workload().length === 0) {
              <p class="muted">No checker accounts created yet.</p>
            } @else {
              <div class="table-wrap">
                <table>
                  <thead>
                    <tr><th>Name</th><th>Email</th><th>Status</th><th>Open</th><th>Completed</th><th>Rejected</th><th></th></tr>
                  </thead>
                  <tbody>
                    @for (c of workload(); track c.id) {
                      <tr>
                        <td>{{ c.fullName }}</td>
                        <td>{{ c.email }}</td>
                        <td><span class="ah-badge">{{ c.isActive !== false ? 'Active' : 'Inactive' }}</span></td>
                        <td>{{ c.openCount }}</td>
                        <td>{{ c.completedCount }}</td>
                        <td>{{ c.rejectedCount }}</td>
                        <td style="display:flex;gap:6px;">
                          <button class="ah-btn ah-btn-outline" type="button" (click)="assignCheckerId = c.id">Select</button>
                          <button class="ah-btn ah-btn-outline" type="button" (click)="toggleCheckerActive(c)">{{ c.isActive !== false ? 'Deactivate' : 'Reactivate' }}</button>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }

        @if (section() === 'reports') {
          <section class="ah-card queue-card">
            <div style="display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px; margin-bottom: 12px;">
              <h2 style="margin: 0;">Seeker Reports</h2>
              <button type="button" class="ah-btn ah-btn-primary" (click)="exportReportsCsv()">Export CSV Report</button>
            </div>
            @if (openReports().length === 0) {
              <p class="muted">{{ 'ADMIN.EMPTY_QUEUE' | translate }}</p>
            } @else {
              <div class="table-wrap">
                <table>
                  <thead><tr><th>Listing</th><th>Reason</th><th>Status</th><th>Date</th><th></th></tr></thead>
                  <tbody>
                    @for (item of openReports(); track item.id) {
                      <tr>
                        <td>{{ item.listingTitle }}</td>
                        <td>{{ item.reason }}</td>
                        <td><span class="ah-badge">{{ item.status }}</span></td>
                        <td>{{ item.createdAtUtc | date:'mediumDate' }}</td>
                        <td style="display:flex;gap:6px;flex-wrap:wrap;">
                          <button class="ah-btn ah-btn-outline" type="button" (click)="updateReportStatus(item.id, 'Reviewed')">Reviewed</button>
                          <button class="ah-btn ah-btn-outline" type="button" (click)="updateReportStatus(item.id, 'Resolved')">Resolved</button>
                          <button class="ah-btn ah-btn-outline" type="button" (click)="updateReportStatus(item.id, 'Rejected')">Rejected</button>
                          <button class="ah-btn ah-btn-outline" type="button" (click)="selectListing(item.listingId); section.set('listings')">Moderate</button>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }

        @if (section() === 'verifications') {
          <section class="ah-card form-card" style="margin-bottom: 16px;">
            <h2>{{ 'ADMIN.REVIEW_VERIFICATION' | translate }}</h2>
            <input class="ah-input" type="text" [(ngModel)]="submissionId" placeholder="Submission ID (GUID)" />
            <select class="ah-input" [(ngModel)]="verApprove">
              <option [ngValue]="true">Approve</option>
              <option [ngValue]="false">Reject</option>
            </select>
            <input class="ah-input" type="text" [(ngModel)]="verReason" placeholder="Rejection reason (if rejecting)" />
            <button class="ah-btn ah-btn-primary" type="button" (click)="reviewVerification()">{{ 'COMMON.SUBMIT' | translate }}</button>
          </section>

          <section class="ah-card queue-card">
            <h2>Pending Verifications</h2>
            @if (pendingVerifications().length === 0) {
              <p class="muted">{{ 'ADMIN.EMPTY_QUEUE' | translate }}</p>
            } @else {
              <div class="table-wrap">
                <table>
                  <thead><tr><th>User</th><th>Document</th><th>Status</th><th></th></tr></thead>
                  <tbody>
                    @for (v of pendingVerifications(); track v.id) {
                      <tr>
                        <td>{{ v.userName }}</td>
                        <td>{{ v.documentType }}</td>
                        <td><span class="ah-badge">{{ v.status }}</span></td>
                        <td><button class="ah-btn ah-btn-outline" type="button" (click)="submissionId = v.id">Select</button></td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }

        @if (section() === 'users') {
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
        }

        @if (section() === 'messages') {
          <section class="ah-card queue-card">
            <h2>Contact Messages</h2>
            @if (contactMessages().length === 0) {
              <p class="muted">No messages yet.</p>
            } @else {
              <div class="table-wrap">
                <table>
                  <thead><tr><th>Name</th><th>Contact</th><th>Subject</th><th>Message</th><th>Status</th></tr></thead>
                  <tbody>
                    @for (m of contactMessages(); track m.id) {
                      <tr>
                        <td>{{ m.name }}</td>
                        <td>{{ m.contactInfo }}</td>
                        <td>{{ m.subject }}</td>
                        <td>{{ m.message }}</td>
                        <td><span class="ah-badge">{{ m.status }}</span></td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }

        @if (section() === 'fees') {
          <section class="ah-card queue-card">
            <h2>Fees & Pricing (DB-Backed)</h2>
            @if (feeSettings().length === 0) {
              <p class="muted">No fee settings loaded.</p>
            } @else {
              <div class="table-wrap">
                <table>
                  <thead><tr><th>Setting</th><th>Description</th><th>Value</th></tr></thead>
                  <tbody>
                    @for (f of feeSettings(); track f.key) {
                      <tr>
                        <td><code>{{ f.key }}</code></td>
                        <td>{{ f.description }}</td>
                        <td><strong>{{ f.value }}{{ f.isPercent ? '%' : ' ETB' }}</strong></td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }
      </main>
    </div>
  `,
  styles: [`
    .admin-shell { display: block; margin: 0; }
    .admin-sidebar { position: sticky; top: 16px; padding: var(--ah-space-3); display: flex; flex-direction: column; gap: var(--ah-space-2); }
    .sidebar-title { font-family: var(--ah-font-heading); font-weight: 700; font-size: 1.15rem; padding: var(--ah-space-2); border-bottom: 1px solid var(--ah-border); color: var(--ah-primary); }
    .sidebar-nav { display: flex; flex-direction: column; gap: 4px; }
    .sidebar-nav button { text-align: left; background: transparent; border: none; color: var(--ah-text); padding: 9px 12px; border-radius: var(--ah-radius-sm); cursor: pointer; font: inherit; font-weight: 500; }
    .sidebar-nav button:hover, .sidebar-nav button.active { background: var(--ah-primary); color: var(--ah-on-primary); }
    .admin-main { display: flex; flex-direction: column; gap: var(--ah-space-4); min-width: 0; }
    .hub-header { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .subtitle { color: var(--ah-text-muted); margin: 0; }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: var(--ah-space-3); }
    .stat-card { display: flex; flex-direction: column; gap: 4px; }
    .stat-link { text-decoration: none; color: inherit; cursor: pointer; transition: border-color 0.15s ease, transform 0.15s ease; }
    .stat-link:hover, .stat-link:focus-visible { border-color: var(--ah-accent, #C5A46D); transform: translateY(-2px); outline: none; }
    .stat-label { color: var(--ah-text-muted); font-size: 0.85rem; }
    .stat-val { font-size: 1.75rem; color: var(--ah-primary); }
    .admin-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: var(--ah-space-4); }
    .form-card { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .queue-card { overflow: hidden; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; }
    th, td { text-align: left; padding: var(--ah-space-2); border-bottom: 1px solid var(--ah-border); font-size: 0.9rem; }
    .muted { color: var(--ah-text-muted); margin: 0; }
    @media (max-width: 860px) { .admin-shell { grid-template-columns: 1fr; } .admin-sidebar { position: static; } .sidebar-nav { flex-direction: row; flex-wrap: wrap; } }
  `]
})
export class AdminDashboardComponent implements OnInit {
  private readonly adminService = inject(AdminService);
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  readonly section = signal<AdminSection>('overview');
  private readonly route = inject(ActivatedRoute);
  readonly dashboard = signal<AdminDashboard | null>(null);
  readonly statusFilter = signal('');
  readonly listingTab = signal<'ready' | 'rejected' | 'published'>('ready');
  readonly pendingListings = signal<AdminListingQueueItem[]>([]);
  readonly readyToPublishCount = computed(() =>
    this.pendingListings().filter((x) => x.status === 'Pending' && x.isPaid && (x.inspectionStatus === 'Approved' || (x as { registryStatus?: string }).registryStatus === 'SkippedTrustedOrg')).length
  );
  readonly rejectedCount = computed(() =>
    this.pendingListings().filter((x) => x.status === 'Rejected').length
  );
  readonly publishedCount = computed(() =>
    this.pendingListings().filter((x) => x.status === 'Approved').length
  );
  readonly filteredListings = computed(() => {
    const f = this.statusFilter().trim().toLowerCase();
    if (f) return this.pendingListings().filter((x) => x.status.toLowerCase() === f);
    const tab = this.listingTab();
    if (tab === 'ready') {
      return this.pendingListings().filter((x) => x.status === 'Pending' && x.isPaid && (x.inspectionStatus === 'Approved' || (x as { registryStatus?: string }).registryStatus === 'SkippedTrustedOrg'));
    }
    if (tab === 'rejected') {
      return this.pendingListings().filter((x) => x.status === 'Rejected');
    }
    return this.pendingListings().filter((x) => x.status === 'Approved');
  });
  readonly pendingVerifications = signal<AdminVerificationQueueItem[]>([]);
  readonly openReports = signal<AdminReportQueueItem[]>([]);
  readonly workload = signal<Array<{ id: string; fullName: string; email: string; isActive?: boolean; openCount: number; completedCount: number; rejectedCount: number }>>([]);

  toggleCheckerActive(c: { id: string; fullName: string; isActive?: boolean }): void {
    const action = c.isActive !== false ? 'deactivate' : 'reactivate';
    if (!confirm(`Are you sure you want to ${action} ${c.fullName}?`)) return;
    this.http.post(`${this.base}/api/admin/checkers/${c.id}/toggle-active`, {}).subscribe({
      next: () => this.loadDashboard(),
      error: (e) => this.err.set(e?.error?.detail || 'Could not update checker status.')
    });
  }
  readonly contactMessages = signal<Array<{ id: string; name: string; contactInfo: string; subject: string; message: string; status: string }>>([]);
  readonly feeSettings = signal<Array<{ key: string; description: string; value: number; isPercent: boolean }>>([]);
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
    const initialSection = this.route.snapshot.data['section'] as AdminSection | undefined;
    if (initialSection) this.section.set(initialSection);
    this.route.queryParamMap.subscribe((qp) => this.statusFilter.set(qp.get('status') ?? ''));
    this.loadDashboard();
  }

  updateReportStatus(reportId: string, status: 'Reviewed' | 'Resolved' | 'Rejected'): void {
    this.msg.set('');
    this.err.set('');
    this.http.patch(`${this.base}/api/admin/reports/${reportId}/status`, { status }).subscribe({
      next: () => {
        this.msg.set(`Report marked as ${status}.`);
        this.loadDashboard();
      },
      error: (e) => this.err.set(e?.error?.detail || `Could not mark report as ${status}.`)
    });
  }

  loadDashboard(): void {
    this.adminService.getDashboard().subscribe((d) => this.dashboard.set(d));
    this.adminService.getPendingListings().subscribe((d) => this.pendingListings.set(d));
    this.adminService.getPendingVerifications().subscribe((d) => this.pendingVerifications.set(d));
    this.adminService.getOpenReports().subscribe((d) => this.openReports.set(d));
    this.http.get<Array<{ id: string; fullName: string; email: string; isActive?: boolean; openCount: number; completedCount: number; rejectedCount: number }>>(`${this.base}/api/admin/checkers/workload`).subscribe({ next: (d) => this.workload.set(d), error: () => {} });
    this.http.get<Array<{ id: string; name: string; contactInfo: string; subject: string; message: string; status: string }>>(`${this.base}/api/admin/contact-messages`).subscribe({ next: (d) => this.contactMessages.set(d), error: () => {} });
    this.http.get<Array<{ key: string; description: string; value: number; isPercent: boolean }>>(`${this.base}/api/admin/fees`).subscribe({ next: (d) => this.feeSettings.set(d), error: () => {} });
  }

  exportReportsCsv(): void {
    const rows = [
      ['ReportId', 'ListingTitle', 'Reason', 'Status', 'CreatedAtUtc'],
      ...this.openReports().map((r) => [r.id, `"${(r.listingTitle || '').replace(/"/g, '""')}"`, r.reason, r.status, r.createdAtUtc])
    ];
    const blob = new Blob([rows.map((r) => r.join(',')).join('\n')], { type: 'text/csv;charset=utf-8;' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = `addis-housing-reports-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(a.href);
  }

  selectListing(id: string): void {
    this.listingId = id;
    this.tierListingId = id;
    this.assignListingId = id;
  }

  moderateListing(): void {
    this.clearFeedback();
    this.adminService.moderateListing(this.listingId, this.listingAction, this.listingReason).subscribe({
      next: () => { this.msg.set('Listing moderation updated.'); this.loadDashboard(); },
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
      next: () => { this.msg.set('Verification reviewed.'); this.loadDashboard(); },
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
        this.loadDashboard();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not create checker.')
    });
  }

  assignChecker(): void {
    this.clearFeedback();
    this.adminService.assignChecker(this.assignListingId, this.assignCheckerId).subscribe({
      next: () => { this.msg.set('Checker assigned to listing.'); this.loadDashboard(); },
      error: (e) => this.err.set(e?.error?.detail || 'Could not assign checker.')
    });
  }

  private clearFeedback(): void {
    this.msg.set('');
    this.err.set('');
  }
}
