import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary } from '../../core/models/listing.models';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-history',
  standalone: true,
  imports: [DatePipe, RouterLink, TranslatePipe],
  template: `
    <h1>{{ 'OWNER_NAV.HISTORY' | translate }}</h1>

    @if (historyListings().length === 0) {
      <div class="ah-card empty">{{ 'OWNER_FLOW.EMPTY_HISTORY' | translate }}</div>
    } @else {
      <div class="list">
        @for (item of historyListings(); track item.id) {
          <article class="ah-card item-card">
            <div>
              <strong>{{ item.title }}</strong>
              <p class="meta">
                {{ item.neighborhood }} · {{ item.priceEtb.toLocaleString() }} ETB · <span class="ah-badge">{{ item.status }}</span>
                @if (item.approvedAtUtc) { · {{ item.approvedAtUtc | date:'mediumDate' }} }
              </p>
            </div>
            <div class="actions">
              @if (item.status !== 'Sold') {
                <a class="ah-btn ah-btn-primary" [routerLink]="['/owner/listings', item.id, 'edit']">{{ 'PAYMENT.RENEW_PAY' | translate }}</a>
              }
            </div>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); margin-top: var(--ah-space-4); }
    .item-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .actions { display: flex; gap: var(--ah-space-2); }
    .empty { color: var(--ah-text-muted); text-align: center; margin-top: var(--ah-space-4); }
  `]
})
export class OwnerHistoryComponent implements OnInit {
  private readonly ownerService = inject(OwnerService);
  readonly listings = signal<ListingSummary[]>([]);

  readonly historyListings = computed(() =>
    this.listings().filter((x) => x.status === 'Rented' || x.status === 'Sold' || x.status === 'Inactive'));

  ngOnInit(): void {
    this.ownerService.getListings().subscribe({ next: (d) => this.listings.set(d) });
  }
}
