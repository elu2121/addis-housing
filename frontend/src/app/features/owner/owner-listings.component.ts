import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary } from '../../core/models/listing.models';
import { AuthService } from '../../core/services/auth.service';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-listings',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, TranslatePipe],
  template: `
    <div class="hub-header">
      <div>
        <h1>{{ 'OWNER_NAV.MY_LISTINGS' | translate }}</h1>
        <p class="subtitle">{{ 'PAGES.OWNER_DESC' | translate }}</p>
      </div>
      <a class="ah-btn ah-btn-primary" routerLink="/owner/listings/new">{{ 'OWNER.NEW_LISTING' | translate }}</a>
    </div>

    @if (err()) { <div class="err-msg" role="alert">{{ err() }}</div> }

    <div class="summary-bar">
      <span class="ah-badge">All: <strong>{{ listings().length }}</strong></span>
      <span class="ah-badge">Active: <strong>{{ activeCount() }}</strong></span>
      <span class="ah-badge">Unpaid / Review: <strong>{{ reviewCount() }}</strong></span>
      <span class="ah-badge">Expired: <strong>{{ expiredCount() }}</strong></span>
      <span class="ah-badge">Rented / Sold: <strong>{{ closedCount() }}</strong></span>
    </div>

    <div class="ah-card filters-bar">
      <div class="purpose-group" role="group" aria-label="Filter by type">
        <button type="button" class="ah-btn" [class.ah-btn-primary]="purposeFilter() === 'all'" [class.ah-btn-outline]="purposeFilter() !== 'all'" (click)="purposeFilter.set('all')">
          {{ 'COMMON.ALL' | translate }}
        </button>
        <button type="button" class="ah-btn" [class.ah-btn-primary]="purposeFilter() === 'ForRent'" [class.ah-btn-outline]="purposeFilter() !== 'ForRent'" (click)="purposeFilter.set('ForRent')">
          {{ 'LISTINGS.FOR_RENT' | translate }}
        </button>
        <button type="button" class="ah-btn" [class.ah-btn-primary]="purposeFilter() === 'ForSale'" [class.ah-btn-outline]="purposeFilter() !== 'ForSale'" (click)="purposeFilter.set('ForSale')">
          {{ 'LISTINGS.FOR_SALE' | translate }}
        </button>
        <button type="button" class="ah-btn" [class.ah-btn-primary]="purposeFilter() === 'ShortTerm'" [class.ah-btn-outline]="purposeFilter() !== 'ShortTerm'" (click)="purposeFilter.set('ShortTerm')">
          {{ 'LISTINGS.SHORT_TERM' | translate }}
        </button>
      </div>

      <label class="status-filter">
        <span>Status:</span>
        <select class="ah-input" [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event)">
          <option value="all">All statuses</option>
          <option value="Draft">Draft / Unpaid</option>
          <option value="PendingPayment">Pending Payment</option>
          <option value="PendingInspection">Under Review / Inspection</option>
          <option value="PendingApproval">Awaiting Approval</option>
          <option value="Approved">Published (Active)</option>
          <option value="Expired">Expired</option>
          <option value="Rented">Rented</option>
          <option value="Sold">Sold</option>
          <option value="Inactive">Paused (Inactive)</option>
        </select>
      </label>
    </div>

    @if (visibleListings().length === 0) {
      <div class="ah-card empty">{{ 'LISTINGS.NO_RESULTS' | translate }}</div>
    } @else {
      <div class="list">
        @for (item of visibleListings(); track item.id) {
          <article class="ah-card item-card">
            <div>
              <div class="title-row">
                <strong>{{ item.title }}</strong>
                <span class="ah-badge type-badge">{{ purposeLabel(item.purpose) }}</span>
                <span class="ah-badge">{{ isExpired(item) ? 'Expired' : item.status }}</span>
              </div>
              <p class="meta">
                {{ item.neighborhood }} · {{ item.priceEtb.toLocaleString() }} ETB · {{ item.tier }}
                @if (item.approvedAtUtc) { · {{ item.approvedAtUtc | date:'mediumDate' }} }
              </p>
              @if (item.status === 'PendingInspection' || item.status === 'PendingApproval') {
                <p class="expired-badge">{{ reviewNoteKey(item) | translate }}</p>
              }
              @if (isExpired(item)) {
                <p class="expired-badge">{{ 'OWNER_NAV.EXPIRED_BADGE' | translate }}</p>
              }
            </div>
            <div class="actions">
              @if (item.status === 'Draft' || item.status === 'PendingPayment') {
                <a class="ah-btn ah-btn-primary" [routerLink]="['/owner/listings', item.id, 'pay']">Continue payment</a>
              }
              <a class="ah-btn ah-btn-outline" [routerLink]="['/owner/listings', item.id, 'edit']">{{ 'COMMON.EDIT' | translate }}</a>
              <a class="ah-btn ah-btn-outline" [routerLink]="['/owner/listings', item.id, 'inquiries']">{{ 'OWNER.INQUIRIES' | translate }}</a>
              @if (canMarkRented(item)) {
                <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item, 'Rented')">{{ 'OWNER_FLOW.MARK_RENTED' | translate }}</button>
              }
              @if (canMarkSold(item)) {
                <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item, 'Sold')">{{ 'OWNER_FLOW.MARK_SOLD' | translate }}</button>
              }
              @if (isExpired(item) && item.status !== 'Sold') {
                <a class="ah-btn ah-btn-primary" [routerLink]="['/owner/listings', item.id, 'edit']">{{ 'OWNER_NAV.CONFIRM_AND_RENEW' | translate }}</a>
              }
            </div>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .hub-header { display: flex; justify-content: space-between; align-items: center; margin: var(--ah-space-4) 0; flex-wrap: wrap; gap: var(--ah-space-3); }
    .subtitle { color: var(--ah-text-muted); margin: 0; }
    .summary-bar { display: flex; flex-wrap: wrap; gap: var(--ah-space-2); margin-bottom: var(--ah-space-3); }
    .filters-bar { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: var(--ah-space-3); margin-bottom: var(--ah-space-4); }
    .purpose-group { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .status-filter { display: inline-flex; align-items: center; gap: var(--ah-space-2); font-size: 0.9rem; }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .item-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .title-row { display: flex; align-items: center; gap: var(--ah-space-2); flex-wrap: wrap; }
    .type-badge { background: var(--ah-accent, #C5A46D); color: var(--ah-primary-dark, #2E1D14); }
    .meta { margin: var(--ah-space-1) 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .expired-badge { margin: 6px 0 0; font-size: 0.82rem; font-weight: 600; color: #8a5a12; }
    .actions { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .empty { color: var(--ah-text-muted); text-align: center; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class OwnerListingsComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly ownerService = inject(OwnerService);

  reviewNoteKey(item: ListingSummary): string {
    const user = this.auth.currentUser() as { isTrustedOrganization?: boolean } | null;
    if (user?.isTrustedOrganization) return 'OWNER_NAV.UNDER_REVIEW_TRUSTED_NOTE';
    const insp = (item as { inspectionStatus?: string }).inspectionStatus;
    if (insp === 'Assigned') return 'OWNER_NAV.CHECKER_ASSIGNED_NOTE';
    return 'OWNER_NAV.UNDER_REVIEW_NOTE';
  }
  readonly listings = signal<ListingSummary[]>([]);
  readonly purposeFilter = signal<'all' | 'ForRent' | 'ForSale' | 'ShortTerm'>('all');
  readonly statusFilter = signal<string>('all');
  readonly err = signal('');

  isExpired(x: ListingSummary): boolean {
    const exp = (x as { expiresAtUtc?: string | null }).expiresAtUtc;
    return x.status === 'Expired' || (!!exp && new Date(exp).getTime() <= Date.now());
  }

  purposeLabel(purpose: string): string {
    if (purpose === 'ForSale') return 'Sale';
    if (purpose === 'ShortTerm') return 'Short-term';
    return 'Rent';
  }

  canMarkRented(item: ListingSummary): boolean {
    return item.purpose !== 'ForSale' && item.status === 'Approved' && !this.isExpired(item);
  }

  canMarkSold(item: ListingSummary): boolean {
    return item.purpose === 'ForSale' && item.status === 'Approved' && !this.isExpired(item);
  }

  readonly activeCount = computed(() =>
    this.listings().filter((x) => x.status === 'Approved' && !this.isExpired(x)).length);

  readonly reviewCount = computed(() =>
    this.listings().filter((x) => x.status !== 'Approved' && x.status !== 'Rented' && x.status !== 'Sold' && x.status !== 'Inactive' && !this.isExpired(x)).length);

  readonly expiredCount = computed(() =>
    this.listings().filter((x) => this.isExpired(x)).length);

  readonly closedCount = computed(() =>
    this.listings().filter((x) => x.status === 'Rented' || x.status === 'Sold').length);

  readonly visibleListings = computed(() => {
    const p = this.purposeFilter();
    const s = this.statusFilter();
    return this.listings().filter((x) => {
      if (p !== 'all' && x.purpose !== p) return false;
      if (s === 'all') return true;
      if (s === 'Expired') return this.isExpired(x);
      if (s === 'Approved') return x.status === 'Approved' && !this.isExpired(x);
      return x.status === s;
    });
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.err.set('');
    this.ownerService.getListings().subscribe({
      next: (d) => this.listings.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load listings.')
    });
  }

  setStatus(item: ListingSummary, status: string): void {
    if (!confirm(`Mark "${item.title}" as ${status}?`)) return;
    this.err.set('');
    this.ownerService.setStatus(item.id, status).subscribe({
      next: () => this.load(),
      error: (e) => this.err.set(e?.error?.detail || `Could not update status to ${status}.`)
    });
  }
}
