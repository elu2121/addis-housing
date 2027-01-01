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
import { AuthService } from '../../core/services/auth.service';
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
            <h1>{{ sectionTitle() }}</h1>
            <p class="subtitle">{{ sectionSubtitle() }}</p>
          </div>
          @if (section() === 'reports') {
            <button type="button" class="ah-btn ah-btn-outline" (click)="exportReportsCsv()">
              Download Reports CSV
            </button>
          }
        </div>

        @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
        @if (err()) { <div class="err-msg">{{ err() }}</div> }

        @if (section() === 'overview') {
          @if (dashboard(); as d) {
            <div class="stats-grid">
              <a class="ah-card stat-card stat-link" routerLink="/admin/listings">
                <span class="stat-label">{{ auth.currentLang() === 'am' ? 'በመጠባበቅ ላይ ያሉ ቤቶች' : 'Pending Listings' }}</span>
                <strong class="stat-val">{{ d.pendingListingsCount }}</strong>
                <small class="muted">{{ auth.currentLang() === 'am' ? 'የአስተዳዳሪ እርምጃ የሚጠብቁ ቤቶች።' : 'Properties waiting for Admin action.' }}</small>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/listings" [queryParams]="{ status: 'Suspended' }">
                <span class="stat-label">{{ auth.currentLang() === 'am' ? 'የታገዱ ቤቶች' : 'Suspended Listings' }}</span>
                <strong class="stat-val">{{ d.suspendedListingsCount }}</strong>
                <small class="muted">{{ auth.currentLang() === 'am' ? 'ለጊዜው ከሕዝብ የተደበቁ ቤቶች።' : 'Properties temporarily hidden from the public.' }}</small>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/verifications">
                <span class="stat-label">{{ auth.currentLang() === 'am' ? 'የሚጠብቁ ማረጋገጫዎች' : 'Pending Verifications' }}</span>
                <strong class="stat-val">{{ d.pendingVerificationsCount }}</strong>
                <small class="muted">{{ auth.currentLang() === 'am' ? 'የመታወቂያ እና የቤት ቁጥር ማረጋገጫ የሚጠብቁ።' : 'Users waiting for National ID and house number verification.' }}</small>
              </a>
              <a class="ah-card stat-card stat-link" routerLink="/admin/reports">
                <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ክፍት ቅሬታዎች' : 'Open Complaints' }}</span>
                <strong class="stat-val">{{ d.openReportsCount }}</strong>
                <small class="muted">{{ auth.currentLang() === 'am' ? 'የአስተዳዳሪ ግምገማ የሚጠብቁ ቅሬታዎች።' : 'User and Checker problems awaiting Admin review.' }}</small>
              </a>
            </div>

            <div class="admin-grid" style="margin-top: var(--ah-space-4);">
              <section class="ah-card">
                <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'ቅድሚያ የሚሰጣቸው ስራዎች' : 'Priority Tasks' }}</h2>
                <p class="muted" style="margin-bottom:12px;">{{ auth.currentLang() === 'am' ? 'ትኩረትዎን የሚሹ ስራዎች።' : 'Work that needs your attention.' }}</p>
                @if (priorityTasks().length === 0) {
                  <p class="muted">{{ auth.currentLang() === 'am' ? 'በጣም ጥሩ! በአሁኑ ጊዜ አስቸኳይ ስራ የለም።' : 'Great! There are no urgent tasks right now.' }}</p>
                } @else {
                  <div class="table-wrap">
                    <table>
                      <tbody>
                        @for (t of priorityTasks(); track t.route + t.label) {
                          <tr>
                            <td><strong>{{ t.label }}</strong></td>
                            <td><span class="ah-badge">{{ t.count }}</span></td>
                            <td><a class="ah-btn ah-btn-outline" [routerLink]="t.route" [queryParams]="t.queryParams || null">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }}</a></td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                }
              </section>

              <section class="ah-card">
                <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'የቅርብ ጊዜ እንቅስቃሴ' : 'Recent Activity' }}</h2>
                <p class="muted" style="margin-bottom:12px;">{{ auth.currentLang() === 'am' ? 'በአዲስ ሀውሲንግ ላይ የተከናወኑ የቅርብ ጊዜ ተግባራት።' : 'See the latest actions performed on Addis Housing.' }}</p>
                @if (recentActivity().length === 0) {
                  <p class="muted">{{ auth.currentLang() === 'am' ? 'እስካሁን የተመዘገበ እንቅስቃሴ የለም።' : 'No recent activity recorded yet.' }}</p>
                } @else {
                  <div class="table-wrap">
                    <table>
                      <tbody>
                        @for (a of recentActivity(); track a.id) {
                          <tr>
                            <td>
                              <span class="ah-badge">{{ formatActivityAction(a.action) }}</span>
                              <div class="muted" style="font-size:0.8rem;">{{ a.actorName }} · {{ a.createdAtUtc | date:'short' }}</div>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                }
              </section>
            </div>
          }

          <section class="ah-card" style="margin-top: var(--ah-space-4);">
            <h2 style="margin-top:0;">{{ auth.currentLang() === 'am' ? 'ፈጣን ተግባራት' : 'Quick Actions' }}</h2>
            <p class="muted" style="margin-bottom:12px;">{{ auth.currentLang() === 'am' ? 'በተደጋጋሚ የሚጠቀሙባቸውን ገጾች በፍጥነት ይክፈቱ።' : 'Quickly open frequently used Admin tasks.' }}</p>
            <div style="display:flex;flex-wrap:wrap;gap:10px;">
              <a class="ah-btn ah-btn-primary" routerLink="/admin/listings">{{ auth.currentLang() === 'am' ? 'ዝርዝሮችን ገምግም' : 'Review Listings' }}</a>
              <a class="ah-btn ah-btn-outline" routerLink="/admin/registry">{{ auth.currentLang() === 'am' ? 'መዝገብ ፈትሽ' : 'Check Registry' }}</a>
              <a class="ah-btn ah-btn-outline" routerLink="/admin/assign-checker">{{ auth.currentLang() === 'am' ? 'ተቆጣጣሪ መድብ' : 'Assign Checker' }}</a>
              <a class="ah-btn ah-btn-outline" routerLink="/admin/verifications">{{ auth.currentLang() === 'am' ? 'ማረጋገጫዎች' : 'Review Verifications' }}</a>
              <a class="ah-btn ah-btn-outline" routerLink="/admin/reports">{{ auth.currentLang() === 'am' ? 'ቅሬታዎች' : 'Review Complaints' }}</a>
              <a class="ah-btn ah-btn-outline" routerLink="/admin/checkers">{{ auth.currentLang() === 'am' ? 'ተቆጣጣሪዎችን አስተዳድር' : 'Manage Checkers' }}</a>
            </div>
          </section>
        }

        @if (section() === 'listings') {
          <section class="ah-card queue-card">
            <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;margin-bottom:10px;">
              <h2 style="margin:0;">{{ auth.currentLang() === 'am' ? 'ዝርዝሮች እና ማተም' : 'Listings & Publish' }}</h2>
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
                        <td style="display:flex;gap:6px;flex-wrap:wrap;align-items:center;">
                          <select class="ah-input" style="width:auto;padding:4px 8px;" [ngModel]="item.tier" (ngModelChange)="changeRowTier(item.id, $event)" aria-label="Listing tier">
                            <option value="Free">Free</option>
                            <option value="Featured">Featured</option>
                            <option value="Premium">Premium</option>
                          </select>
                          @if (item.status === 'Pending') {
                            <button class="ah-btn ah-btn-primary" type="button" (click)="quickModerate(item.id, 'Approve')">Publish</button>
                            <button class="ah-btn ah-btn-outline" type="button" (click)="quickModerate(item.id, 'Reject')">Reject</button>
                          }
                          @if (item.status === 'Approved') {
                            <button class="ah-btn ah-btn-outline" type="button" (click)="quickModerate(item.id, 'Suspend')">Stop showing</button>
                          }
                          @if (item.status === 'Suspended') {
                            <button class="ah-btn ah-btn-primary" type="button" (click)="quickModerate(item.id, 'Restore')">Restore</button>
                          }
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>
        }

        @if (section() === 'checkers') {
          <div class="stats-grid" style="margin-bottom: var(--ah-space-4);">
            <button type="button" class="ah-card stat-card stat-link" (click)="checkerFilter.set('all')">
              <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ሁሉም አረጋጋጮች' : 'All checkers' }}</span>
              <strong class="stat-val">{{ workload().length }}</strong>
            </button>
            <button type="button" class="ah-card stat-card stat-link" (click)="checkerFilter.set('active')">
              <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ንቁ' : 'Active' }}</span>
              <strong class="stat-val">{{ activeCheckersCount() }}</strong>
            </button>
            <button type="button" class="ah-card stat-card stat-link" (click)="checkerFilter.set('inactive')">
              <span class="stat-label">{{ auth.currentLang() === 'am' ? 'ንቁ ያልሆኑ' : 'Not active' }}</span>
              <strong class="stat-val">{{ inactiveCheckersCount() }}</strong>
            </button>
            <button type="button" class="ah-card stat-card stat-link" (click)="checkerFilter.set('waiting')">
              <span class="stat-label">{{ auth.currentLang() === 'am' ? 'የሚጠብቁ ቤቶች' : 'Houses waiting' }}</span>
              <strong class="stat-val">{{ totalWaitingHouses() }}</strong>
            </button>
          </div>

          <section class="ah-card form-card">
            <h2>{{ 'ADMIN_CHECKER.CREATE_TITLE' | translate }}</h2>
            <form autocomplete="off" style="display:contents;">
              <input class="ah-input" type="text" name="newCheckerName" autocomplete="off" [(ngModel)]="checkerName" [placeholder]="'ADMIN_CHECKER.FULL_NAME' | translate" />
              <input class="ah-input" type="email" name="newCheckerEmail" autocomplete="off" [(ngModel)]="checkerEmail" [placeholder]="'ADMIN_CHECKER.EMAIL' | translate" />
              <input class="ah-input" type="text" name="newCheckerPhone" autocomplete="off" [(ngModel)]="checkerPhone" [placeholder]="'ADMIN_CHECKER.PHONE' | translate" />
              <input class="ah-input" type="password" name="newCheckerPassword" autocomplete="new-password" [(ngModel)]="checkerPassword" [placeholder]="'ADMIN_CHECKER.PASSWORD' | translate" />
              <select class="ah-input" name="newCheckerNeighborhood" [(ngModel)]="checkerNeighborhoodId">
                <option [ngValue]="null">{{ auth.currentLang() === 'am' ? 'ቦታ ይምረጡ (አማራጭ)' : 'Select Location (optional)' }}</option>
                @for (loc of locations(); track loc.id) {
                  <option [ngValue]="loc.id">{{ auth.currentLang() === 'am' ? loc.nameAm : loc.nameEn }}</option>
                }
              </select>
              <button class="ah-btn ah-btn-primary" type="button" (click)="createChecker()">{{ 'ADMIN_CHECKER.CREATE_BTN' | translate }}</button>
            </form>
          </section>

          <section class="ah-card queue-card">
            <h2>{{ auth.currentLang() === 'am' ? 'ተቆጣጣሪዎች' : 'Checkers' }}</h2>
            @if (workload().length === 0) {
              <p class="muted">{{ auth.currentLang() === 'am' ? 'እስካሁን ምንም ተቆጣጣሪ አልተፈጠረም።' : 'No checker accounts created yet.' }}</p>
            } @else {
              <div class="table-wrap">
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
                    @for (c of filteredWorkload(); track c.id) {
                      <tr>
                        <td>
                          <button type="button" class="link-btn" style="padding:0;font-weight:700;color:var(--ah-primary);background:none;border:none;cursor:pointer;" (click)="openCheckerDetail(c.id)">{{ c.fullName }}</button>
                          @if (c.isActive === false && c.openCount > 0) {
                            <div class="muted" style="color: var(--ah-warning, #8a5a12); font-size: 0.78rem; font-weight: 600;">
                              {{ auth.currentLang() === 'am' ? 'ማስጠንቀቂያ፡ የሚጠብቁ ቤቶች አሉት — ሌላ አረጋጋጭ ይመድቡ።' : 'Warning: has waiting houses — assign another checker.' }}
                            </div>
                          }
                        </td>
                        <td>{{ c.email }}</td>
                        <td>{{ c.phone || '—' }}</td>
                        <td>
                          <select class="ah-input" style="width:auto;padding:4px 8px;" [ngModel]="c.neighborhoodId ?? null" (ngModelChange)="updateCheckerLocation(c.id, $event)" aria-label="Checker location">
                            <option [ngValue]="null">{{ auth.currentLang() === 'am' ? 'ያልተመደበ' : 'Unassigned' }}</option>
                            @for (loc of locations(); track loc.id) {
                              <option [ngValue]="loc.id">{{ auth.currentLang() === 'am' ? loc.nameAm : loc.nameEn }}</option>
                            }
                          </select>
                        </td>
                        <td>{{ c.openCount }} / {{ c.completedCount }} / {{ c.rejectedCount }}</td>
                        <td><span class="ah-badge">{{ c.isActive !== false ? (auth.currentLang() === 'am' ? 'ንቁ' : 'Active') : (auth.currentLang() === 'am' ? 'ንቁ ያልሆነ' : 'Not active') }}</span></td>
                        <td>
                          <button class="ah-btn ah-btn-outline" type="button" (click)="toggleCheckerActive(c)">{{ c.isActive !== false ? (auth.currentLang() === 'am' ? 'አጥፋ' : 'Turn off') : (auth.currentLang() === 'am' ? 'አብራ' : 'Turn on') }}</button>
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
          </section>

          @if (selectedCheckerDetail(); as cd) {
            <section class="ah-card queue-card" style="margin-top: var(--ah-space-4); border: 2px solid var(--ah-accent, #C5A46D);">
              <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;">
                <h2 style="margin:0;">{{ cd.fullName }}</h2>
                <button type="button" class="ah-btn ah-btn-outline" (click)="selectedCheckerDetail.set(null)">{{ auth.currentLang() === 'am' ? 'ተመለስ' : 'Back' }}</button>
              </div>
              <p class="muted" style="margin:6px 0 12px;">
                {{ cd.email }} · {{ cd.phone || '—' }} · {{ (auth.currentLang() === 'am' ? cd.neighborhoodNameAm : cd.neighborhoodNameEn) || 'Unassigned' }}
                · <span class="ah-badge">{{ cd.isActive ? (auth.currentLang() === 'am' ? 'ንቁ' : 'Active') : (auth.currentLang() === 'am' ? 'ንቁ ያልሆነ' : 'Not active') }}</span>
                · {{ auth.currentLang() === 'am' ? 'በመጠባበቅ' : 'Waiting' }}: {{ cd.openCount }}
                · {{ auth.currentLang() === 'am' ? 'ጸድቋል' : 'Approved' }}: {{ cd.completedCount }}
                · {{ auth.currentLang() === 'am' ? 'ውድቅ' : 'Rejected' }}: {{ cd.rejectedCount }}
              </p>
              @if (cd.assignments.length === 0) {
                <p class="muted">{{ auth.currentLang() === 'am' ? 'የተመደቡ ቤቶች የሉም።' : 'No assigned houses yet.' }}</p>
              } @else {
                <div class="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>{{ auth.currentLang() === 'am' ? 'ቤት' : 'House' }}</th>
                        <th>{{ auth.currentLang() === 'am' ? 'ቦታ' : 'Location' }}</th>
                        <th>{{ auth.currentLang() === 'am' ? 'ሁኔታ' : 'Status' }}</th>
                        <th>{{ auth.currentLang() === 'am' ? 'ቀን' : 'Date' }}</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (a of cd.assignments; track a.listingId + a.visitDate) {
                        <tr>
                          <td>{{ a.title }}</td>
                          <td>{{ a.neighborhood }}</td>
                          <td><span class="ah-badge">{{ a.status }}</span></td>
                          <td>{{ a.visitDate }}</td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              }
            </section>
          }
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
  protected readonly auth = inject(AuthService);
  private readonly adminService = inject(AdminService);
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  readonly section = signal<AdminSection>('overview');
  readonly sectionTitle = computed(() => {
    const am = this.auth.currentLang() === 'am';
    switch (this.section()) {
      case 'listings': return am ? 'ዝርዝሮች እና ማተም' : 'Listings & Publish';
      case 'checkers': return am ? 'ተቆጣጣሪዎችን አስተዳድር' : 'Manage Checkers';
      case 'reports': return am ? 'ቅሬታዎች' : 'Complaints';
      case 'verifications': return am ? 'ማረጋገጫዎች' : 'Verifications';
      case 'users': return am ? 'ተጠቃሚዎች' : 'Users';
      case 'fees': return am ? 'ክፍያዎች እና ዋጋ' : 'Fees & Pricing';
      case 'messages': return am ? 'መልዕክቶች' : 'Messages';
      default: return am ? 'ዳሽቦርድ' : 'Dashboard';
    }
  });
  readonly sectionSubtitle = computed(() => {
    const am = this.auth.currentLang() === 'am';
    switch (this.section()) {
      case 'listings': return am ? 'ቤቶችን ይገምግሙ፣ ያትሙ ወይም ያቁሙ።' : 'Review, publish, reject, or stop showing listings.';
      case 'checkers': return am ? 'የተቆጣጣሪ መለያዎችን ይፍጠሩ እና ያስተዳድሩ።' : 'Create checker accounts and turn them on or off.';
      case 'reports': return am ? 'የቀረቡ ቅሬታዎችን ይመልከቱ እና ሁኔታቸውን ያዘምኑ።' : 'Review seeker complaints and update their status.';
      case 'verifications': return am ? 'የተጠቃሚ ማንነት ማረጋገጫ ጥያቄዎችን ይገምግሙ።' : 'Approve or reject user identity verification requests.';
      case 'users': return am ? 'የተጠቃሚ መለያዎችን ያስተዳድሩ።' : 'Manage user accounts on the platform.';
      case 'fees': return am ? 'የማስታወቂያ ክፍያዎችን እና የዋጋ ገደቦችን ያዘጋጁ።' : 'Update posting fees and price check limits.';
      default: return am ? 'የአዲስ ሀውሲንግ እንቅስቃሴን ይከታተሉ እና ትኩረት የሚሹ ስራዎችን ያስተዳድሩ።' : 'Monitor Addis Housing activity and manage tasks that need your attention.';
    }
  });
  private readonly route = inject(ActivatedRoute);
  readonly dashboard = signal<AdminDashboard | null>(null);
  formatActivityAction(action: string): string {
    const am = this.auth.currentLang() === 'am';
    switch (action) {
      case 'RegistryRejected': return am ? 'የመዝገብ ማረጋገጫ ውድቅ ተደርጓል' : 'Registry verification rejected';
      case 'CreateChecker': return am ? 'አዲስ የተቆጣጣሪ መለያ ተፈጥሯል' : 'New checker account created';
      case 'AssignChecker':
      case 'CheckerAssigned': return am ? 'ተቆጣጣሪ ለቤት ተመድቧል' : 'Checker assigned to property';
      case 'InspectionApproved': return am ? 'የቤት ምርመራ ጸድቋል' : 'Property inspection approved';
      case 'InspectionRejected': return am ? 'የቤት ምርመራ ውድቅ ተደርጓል' : 'Property inspection rejected';
      case 'ListingPublished':
      case 'ApproveListing': return am ? 'ቤት ታትሟል' : 'Property published';
      case 'ListingRejected':
      case 'RejectListing': return am ? 'ቤት ውድቅ ተደርጓል' : 'Property rejected';
      case 'SuspendListing': return am ? 'ቤት ታግዷል' : 'Property suspended';
      case 'RestoreListing': return am ? 'ቤት ተመልሷል' : 'Property restored';
      case 'ApproveVerification':
      case 'VerificationApproved': return am ? 'የተጠቃሚ ማረጋገጫ ጸድቋል' : 'User verification approved';
      case 'RejectVerification': return am ? 'የተጠቃሚ ማረጋገጫ ውድቅ ተደርጓል' : 'User verification rejected';
      case 'PriceFlagged': return am ? 'ዋጋ ለግምገማ ተለይቷል' : 'Price flagged for review';
      default: return action;
    }
  }

  readonly recentActivity = signal<Array<{ id: string; createdAtUtc: string; actorName: string; action: string; reason?: string | null }>>([]);
  readonly priorityTasks = computed(() => {
    const d = this.dashboard();
    if (!d) return [];
    const am = this.auth.currentLang() === 'am';
    const tasks: Array<{ label: string; count: number; route: string; queryParams?: Record<string, string> }> = [];
    if ((d.pendingRegistryChecksCount ?? 0) > 0)
      tasks.push({ label: am ? 'የመዝገብ ምርመራ የሚጠብቁ' : 'Registry checks awaiting action', count: d.pendingRegistryChecksCount!, route: '/admin/registry' });
    if ((d.waitingForCheckerAssignmentCount ?? 0) > 0)
      tasks.push({ label: am ? 'ተቆጣጣሪ ምደባ የሚጠብቁ' : 'Waiting for checker assignment', count: d.waitingForCheckerAssignmentCount!, route: '/admin/assign-checker' });
    if ((d.inspectionsAwaitingApprovalCount ?? 0) > 0)
      tasks.push({ label: am ? 'የመጨረሻ ማጽደቅ የሚጠብቁ' : 'Completed inspections awaiting approval', count: d.inspectionsAwaitingApprovalCount!, route: '/admin/listings' });
    if (d.pendingVerificationsCount > 0)
      tasks.push({ label: am ? 'የማንነት ማረጋገጫ የሚጠብቁ' : 'Pending identity verifications', count: d.pendingVerificationsCount, route: '/admin/verifications' });
    if (d.openReportsCount > 0)
      tasks.push({ label: am ? 'ክፍት ቅሬታዎች' : 'Open complaints', count: d.openReportsCount, route: '/admin/reports' });
    return tasks;
  });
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
  readonly locations = signal<Array<{ id: number; nameEn: string; nameAm: string }>>([]);
  readonly checkerFilter = signal<'all' | 'active' | 'inactive' | 'waiting'>('all');
  readonly selectedCheckerDetail = signal<{
    id: string;
    fullName: string;
    email: string;
    phone?: string | null;
    isActive: boolean;
    neighborhoodNameEn?: string | null;
    neighborhoodNameAm?: string | null;
    openCount: number;
    completedCount: number;
    rejectedCount: number;
    assignments: Array<{ listingId: string; title: string; neighborhood: string; status: string; visitDate: string }>;
  } | null>(null);
  readonly workload = signal<Array<{ id: string; fullName: string; email: string; phone?: string | null; isActive?: boolean; neighborhoodId?: number | null; neighborhoodNameEn?: string | null; neighborhoodNameAm?: string | null; openCount: number; completedCount: number; rejectedCount: number }>>([]);
  readonly activeCheckersCount = computed(() => this.workload().filter((c) => c.isActive !== false).length);
  readonly inactiveCheckersCount = computed(() => this.workload().filter((c) => c.isActive === false).length);
  readonly totalWaitingHouses = computed(() => this.workload().reduce((sum, c) => sum + (c.openCount ?? 0), 0));
  readonly filteredWorkload = computed(() => {
    const f = this.checkerFilter();
    if (f === 'active') return this.workload().filter((c) => c.isActive !== false);
    if (f === 'inactive') return this.workload().filter((c) => c.isActive === false);
    if (f === 'waiting') return this.workload().filter((c) => (c.openCount ?? 0) > 0);
    return this.workload();
  });

  openCheckerDetail(checkerId: string): void {
    this.err.set('');
    this.http.get<{
      id: string;
      fullName: string;
      email: string;
      phone?: string | null;
      isActive: boolean;
      neighborhoodNameEn?: string | null;
      neighborhoodNameAm?: string | null;
      openCount: number;
      completedCount: number;
      rejectedCount: number;
      assignments: Array<{ listingId: string; title: string; neighborhood: string; status: string; visitDate: string }>;
    }>(`${this.base}/api/admin/checkers/${checkerId}/assignments`).subscribe({
      next: (d) => this.selectedCheckerDetail.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load checker details.')
    });
  }
  checkerNeighborhoodId: number | null = null;

  updateCheckerLocation(checkerId: string, neighborhoodId: number | null): void {
    this.msg.set('');
    this.err.set('');
    this.http.patch(`${this.base}/api/admin/checkers/${checkerId}/location`, { neighborhoodId }).subscribe({
      next: () => {
        this.msg.set(this.auth.currentLang() === 'am' ? 'የተቆጣጣሪው ቦታ ተዘምኗል።' : 'Checker location updated.');
        this.loadDashboard();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not update checker location.')
    });
  }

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
    this.http.get<Array<{ id: number; nameEn: string; nameAm: string }>>(`${this.base}/api/reference-data/neighborhoods`).subscribe({
      next: (locs) => this.locations.set(locs),
      error: () => {}
    });
    this.route.queryParamMap.subscribe((qp) => this.statusFilter.set(qp.get('status') ?? ''));
    this.loadDashboard();
    this.http.get<{ items: Array<{ id: string; createdAtUtc: string; actorName: string; action: string; reason?: string | null }> }>(`${this.base}/api/admin/audit-logs?page=1`).subscribe({
      next: (res) => this.recentActivity.set((res.items ?? []).slice(0, 6)),
      error: () => this.recentActivity.set([])
    });
  }

  quickModerate(id: string, action: 'Approve' | 'Reject' | 'Suspend' | 'Restore'): void {
    let reason: string | undefined;
    if (action === 'Reject' || action === 'Suspend') {
      const promptText = action === 'Reject' ? 'Reason for rejecting:' : 'Reason for stopping this listing:';
      const entered = prompt(promptText);
      if (!entered || !entered.trim()) return;
      reason = entered.trim();
    }
    this.msg.set('');
    this.err.set('');
    this.adminService.moderateListing(id, action, reason).subscribe({
      next: () => {
        this.msg.set(`Listing updated (${action}).`);
        this.loadDashboard();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not update listing.')
    });
  }

  changeRowTier(id: string, tier: 'Free' | 'Featured' | 'Premium'): void {
    this.msg.set('');
    this.err.set('');
    this.adminService.assignTier(id, tier).subscribe({
      next: () => {
        this.msg.set(`Tier updated to ${tier}.`);
        this.loadDashboard();
      },
      error: (e: { error?: { detail?: string } }) => this.err.set(e?.error?.detail || 'Could not update tier.')
    });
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
