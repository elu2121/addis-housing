import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary } from '../../core/models/listing.models';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-listings',
  standalone: true,
  imports: [DatePipe, RouterLink, TranslatePipe],
  template: `
    <div class="hub-header">
      <div>
        <h1>{{ 'PAGES.OWNER_TITLE' | translate }}</h1>
        <p class="subtitle">{{ 'PAGES.OWNER_DESC' | translate }}</p>
      </div>
      <a class="ah-btn ah-btn-primary" routerLink="/owner/listings/new">{{ 'OWNER.NEW_LISTING' | translate }}</a>
    </div>

    @if (err()) { <div class="err-msg" role="alert">{{ err() }}</div> }

    <div class="tabs" role="tablist">
      <button type="button" class="ah-btn" [class.ah-btn-primary]="activeTab() === 'active'" [class.ah-btn-outline]="activeTab() !== 'active'" (click)="activeTab.set('active')">
        Active ({{ activeListings().length }})
      </button>
      <button type="button" class="ah-btn" [class.ah-btn-primary]="activeTab() === 'review'" [class.ah-btn-outline]="activeTab() !== 'review'" (click)="activeTab.set('review')">
        Unpaid / Under Review ({{ reviewListings().length }})
      </button>
      <button type="button" class="ah-btn" [class.ah-btn-primary]="activeTab() === 'history'" [class.ah-btn-outline]="activeTab() !== 'history'" (click)="activeTab.set('history')">
        {{ 'OWNER_FLOW.TAB_HISTORY' | translate }} ({{ historyListings().length }})
      </button>
    </div>

    @if (visibleListings().length === 0) {
      <div class="ah-card empty">{{ (activeTab() === 'history' ? 'OWNER_FLOW.EMPTY_HISTORY' : 'LISTINGS.NO_RESULTS') | translate }}</div>
    } @else {
      <div class="list">
        @for (item of visibleListings(); track item.id) {
          <article class="ah-card item-card">
            <div>
              <strong>{{ item.title }}</strong>
              <p class="meta">
                {{ item.neighborhood }} · {{ item.priceEtb.toLocaleString() }} ETB · {{ item.status }} · {{ item.tier }}
                @if (item.approvedAtUtc) { · {{ item.approvedAtUtc | date:'mediumDate' }} }
              </p>
            </div>
            <div class="actions">
              <a class="ah-btn ah-btn-outline" [routerLink]="['/owner/listings', item.id, 'edit']">{{ 'COMMON.EDIT' | translate }}</a>
              <a class="ah-btn ah-btn-outline" [routerLink]="['/owner/listings', item.id, 'inquiries']">{{ 'OWNER.INQUIRIES' | translate }}</a>
              @if (activeTab() === 'active') {
                @if (item.purpose !== 'ForSale') {
                  <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item, 'Rented')">{{ 'OWNER_FLOW.MARK_RENTED' | translate }}</button>
                } @else {
                  <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item, 'Sold')">{{ 'OWNER_FLOW.MARK_SOLD' | translate }}</button>
                }
                <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item, 'Inactive')">Pause</button>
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
    .tabs { display: flex; gap: var(--ah-space-2); margin-bottom: var(--ah-space-4); flex-wrap: wrap; }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .item-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: var(--ah-space-1) 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .actions { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .empty { color: var(--ah-text-muted); text-align: center; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class OwnerListingsComponent implements OnInit {
  private readonly ownerService = inject(OwnerService);
  readonly listings = signal<ListingSummary[]>([]);
  readonly activeTab = signal<'active' | 'review' | 'history'>('active');
  readonly err = signal('');

  private isExpired(x: ListingSummary): boolean {
    const exp = (x as { expiresAtUtc?: string | null }).expiresAtUtc;
    return x.status === 'Expired' || (!!exp && new Date(exp).getTime() <= Date.now());
  }

  readonly historyListings = computed(() =>
    this.listings().filter((x) => x.status === 'Rented' || x.status === 'Sold' || x.status === 'Inactive' || this.isExpired(x)));

  readonly activeListings = computed(() =>
    this.listings().filter((x) => x.status === 'Approved' && !this.isExpired(x)));

  readonly reviewListings = computed(() =>
    this.listings().filter((x) => x.status !== 'Approved' && x.status !== 'Rented' && x.status !== 'Sold' && x.status !== 'Inactive' && !this.isExpired(x)));

  readonly visibleListings = computed(() => {
    const tab = this.activeTab();
    if (tab === 'history') return this.historyListings();
    if (tab === 'review') return this.reviewListings();
    return this.activeListings();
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
