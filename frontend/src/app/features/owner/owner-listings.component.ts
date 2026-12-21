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

    <div class="tabs" role="tablist">
      <button type="button" class="ah-btn" [class.ah-btn-primary]="activeTab() === 'active'" [class.ah-btn-outline]="activeTab() !== 'active'" (click)="activeTab.set('active')">
        {{ 'OWNER_FLOW.TAB_ACTIVE' | translate }} ({{ activeListings().length }})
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
                <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item.id, 'Rented')">{{ 'OWNER_FLOW.MARK_RENTED' | translate }}</button>
                <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item.id, 'Sold')">{{ 'OWNER_FLOW.MARK_SOLD' | translate }}</button>
                <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item.id, 'Inactive')">Pause</button>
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
    .tabs { display: flex; gap: var(--ah-space-2); margin-bottom: var(--ah-space-4); }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .item-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: var(--ah-space-1) 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .actions { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .empty { color: var(--ah-text-muted); text-align: center; }
  `]
})
export class OwnerListingsComponent implements OnInit {
  private readonly ownerService = inject(OwnerService);
  readonly listings = signal<ListingSummary[]>([]);
  readonly activeTab = signal<'active' | 'history'>('active');

  readonly historyListings = computed(() =>
    this.listings().filter((x) => x.status === 'Rented' || x.status === 'Sold' || x.status === 'Inactive'));

  readonly activeListings = computed(() =>
    this.listings().filter((x) => x.status !== 'Rented' && x.status !== 'Sold' && x.status !== 'Inactive'));

  readonly visibleListings = computed(() =>
    this.activeTab() === 'history' ? this.historyListings() : this.activeListings());

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.ownerService.getListings().subscribe((d) => this.listings.set(d));
  }

  setStatus(id: string, status: string): void {
    this.ownerService.setStatus(id, status).subscribe({ next: () => this.load() });
  }
}
