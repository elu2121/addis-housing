import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary } from '../../core/models/listing.models';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-listings',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <div class="hub-header">
      <div>
        <h1>{{ 'PAGES.OWNER_TITLE' | translate }}</h1>
        <p class="subtitle">{{ 'PAGES.OWNER_DESC' | translate }}</p>
      </div>
      <a class="ah-btn ah-btn-primary" routerLink="/owner/listings/new">{{ 'OWNER.NEW_LISTING' | translate }}</a>
    </div>

    @if (listings().length === 0) {
      <div class="ah-card empty">{{ 'LISTINGS.NO_RESULTS' | translate }}</div>
    } @else {
      <div class="list">
        @for (item of listings(); track item.id) {
          <article class="ah-card item-card">
            <div>
              <strong>{{ item.title }}</strong>
              <p class="meta">{{ item.neighborhood }} · {{ item.priceEtb.toLocaleString() }} ETB · {{ item.status }} · {{ item.tier }}</p>
            </div>
            <div class="actions">
              <a class="ah-btn ah-btn-outline" [routerLink]="['/owner/listings', item.id, 'edit']">{{ 'COMMON.EDIT' | translate }}</a>
              <a class="ah-btn ah-btn-outline" [routerLink]="['/owner/listings', item.id, 'inquiries']">{{ 'OWNER.INQUIRIES' | translate }}</a>
              <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item.id, 'Rented')">Rented</button>
              <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item.id, 'Sold')">Sold</button>
              <button class="ah-btn ah-btn-outline" type="button" (click)="setStatus(item.id, 'Inactive')">Pause</button>
            </div>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .hub-header { display: flex; justify-content: space-between; align-items: center; margin: var(--ah-space-4) 0; flex-wrap: wrap; gap: var(--ah-space-3); }
    .subtitle { color: var(--ah-text-muted); margin: 0; }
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
