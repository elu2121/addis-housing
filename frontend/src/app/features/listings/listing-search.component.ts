import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSearchParams, ListingSummary, ReferenceItem } from '../../core/models/listing.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';

@Component({
  selector: 'app-listing-search',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="search-header">
      <h1>{{ 'PAGES.HOME_TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'PAGES.HOME_DESC' | translate }}</p>
    </section>

    <form class="ah-card filters-card" (ngSubmit)="search()">
      <div class="filters-grid">
        <label class="field">
          <span>{{ 'LISTINGS.PURPOSE' | translate }}</span>
          <select class="ah-input" name="purpose" [(ngModel)]="purpose">
            <option value="">{{ 'COMMON.ALL' | translate }}</option>
            <option value="ForRent">{{ 'LISTINGS.FOR_RENT' | translate }}</option>
            <option value="ForSale">{{ 'LISTINGS.FOR_SALE' | translate }}</option>
          </select>
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.PROPERTY_TYPE' | translate }}</span>
          <select class="ah-input" name="propertyTypeId" [(ngModel)]="propertyTypeId">
            <option [ngValue]="null">{{ 'COMMON.ALL' | translate }}</option>
            @for (pt of propertyTypes(); track pt.id) {
              <option [ngValue]="pt.id">{{ auth.currentLang() === 'am' ? pt.nameAm : pt.nameEn }}</option>
            }
          </select>
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.NEIGHBORHOOD' | translate }}</span>
          <select class="ah-input" name="neighborhoodId" [(ngModel)]="neighborhoodId">
            <option [ngValue]="null">{{ 'COMMON.ALL' | translate }}</option>
            @for (n of neighborhoods(); track n.id) {
              <option [ngValue]="n.id">{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
            }
          </select>
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.MIN_BEDROOMS' | translate }}</span>
          <input class="ah-input" type="number" min="0" name="minBedrooms" [(ngModel)]="minBedrooms" />
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.MIN_PRICE' | translate }}</span>
          <input class="ah-input" type="number" min="0" name="minPriceEtb" [(ngModel)]="minPriceEtb" />
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.MAX_PRICE' | translate }}</span>
          <input class="ah-input" type="number" min="0" name="maxPriceEtb" [(ngModel)]="maxPriceEtb" />
        </label>
      </div>

      <div class="facilities-row">
        <span class="fac-label">{{ 'LISTINGS.FACILITIES' | translate }}:</span>
        @for (f of facilities(); track f.id) {
          <label class="fac-chip">
            <input type="checkbox" [checked]="selectedFacilities().includes(f.id)" (change)="toggleFacility(f.id)" />
            <span>{{ auth.currentLang() === 'am' ? f.nameAm : f.nameEn }}</span>
          </label>
        }
      </div>

      <div class="filter-actions">
        <button class="ah-btn ah-btn-primary" type="submit">{{ 'LISTINGS.SEARCH' | translate }}</button>
        <button class="ah-btn ah-btn-outline" type="button" (click)="reset()">{{ 'COMMON.RESET' | translate }}</button>
      </div>
    </form>

    @if (loading()) {
      <p class="status-msg">{{ 'COMMON.LOADING' | translate }}</p>
    } @else if (listings().length === 0) {
      <div class="ah-card status-msg">{{ 'LISTINGS.NO_RESULTS' | translate }}</div>
    } @else {
      <div class="listings-grid">
        @for (item of listings(); track item.id) {
          <a class="ah-card listing-card" [routerLink]="['/listings', item.id]">
            <div class="thumb-wrap">
              @if (item.primaryPhotoUrl) {
                <img [src]="listingService.photoUrl(item.primaryPhotoUrl)" [alt]="item.title" />
              } @else {
                <div class="thumb-placeholder">{{ 'LISTINGS.NO_PHOTO' | translate }}</div>
              }
              <span class="ah-badge tier-badge" [attr.data-tier]="item.tier">
                {{ ('TIER.' + item.tier.toUpperCase()) | translate }}
              </span>
            </div>
            <div class="card-body">
              <h3>{{ item.title }}</h3>
              <p class="meta">{{ auth.currentLang() === 'am' ? (item.neighborhoodNameAm || item.neighborhood) : item.neighborhood }} · {{ auth.currentLang() === 'am' ? (item.propertyTypeNameAm || item.propertyType) : item.propertyType }} · {{ item.bedrooms }} {{ 'LISTINGS.BEDS' | translate }}</p>
              <p class="price">{{ item.priceEtb.toLocaleString() }} ETB <span class="price-type">/ {{ ('PRICE_TYPE.' + item.priceType) | translate }}</span></p>
            </div>
          </a>
        }
      </div>
    }
  `,
  styles: [`
    .search-header { margin: var(--ah-space-4) 0; }
    .subtitle { color: var(--ah-text-muted); margin: 0; }
    .filters-card { margin-bottom: var(--ah-space-5); display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .filters-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .facilities-row { display: flex; flex-wrap: wrap; align-items: center; gap: var(--ah-space-2); }
    .fac-label { font-size: 0.875rem; font-weight: 600; }
    .fac-chip { display: inline-flex; align-items: center; gap: var(--ah-space-1); padding: var(--ah-space-1) var(--ah-space-2); border: 1px solid var(--ah-border); border-radius: var(--ah-radius-sm); font-size: 0.8125rem; cursor: pointer; }
    .filter-actions { display: flex; gap: var(--ah-space-2); }
    .listings-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(280px, 1fr)); gap: var(--ah-space-4); }
    .listing-card { padding: 0; overflow: hidden; text-decoration: none; color: inherit; display: flex; flex-direction: column; transition: box-shadow 0.15s ease; }
    .listing-card:hover { box-shadow: var(--ah-shadow-md); }
    .thumb-wrap { position: relative; height: 180px; background: var(--ah-bg); }
    .thumb-wrap img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .thumb-placeholder { height: 100%; display: flex; align-items: center; justify-content: center; color: var(--ah-text-muted); font-size: 0.875rem; }
    .tier-badge { position: absolute; top: var(--ah-space-2); left: var(--ah-space-2); background: var(--ah-surface); color: var(--ah-text); border: 1px solid var(--ah-border); }
    .tier-badge[data-tier='Premium'] { background: var(--ah-primary); color: var(--ah-on-primary); border-color: var(--ah-primary); }
    .tier-badge[data-tier='Featured'] { background: var(--ah-accent); color: var(--ah-primary-dark); border-color: var(--ah-accent); }
    .card-body { padding: var(--ah-space-4); display: flex; flex-direction: column; gap: var(--ah-space-1); }
    .card-body h3 { margin: 0; font-size: 1.0625rem; }
    .meta { margin: 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .price { margin: var(--ah-space-2) 0 0; font-weight: 700; color: var(--ah-primary); }
    .price-type { font-weight: 400; font-size: 0.8125rem; color: var(--ah-text-muted); }
    .status-msg { text-align: center; color: var(--ah-text-muted); padding: var(--ah-space-5); }
  `]
})
export class ListingSearchComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly listingService = inject(ListingService);

  readonly propertyTypes = signal<ReferenceItem[]>([]);
  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly facilities = signal<ReferenceItem[]>([]);
  readonly listings = signal<ListingSummary[]>([]);
  readonly selectedFacilities = signal<number[]>([]);
  readonly loading = signal(false);

  purpose = '';
  propertyTypeId: number | null = null;
  neighborhoodId: number | null = null;
  minBedrooms: number | null = null;
  minPriceEtb: number | null = null;
  maxPriceEtb: number | null = null;

  ngOnInit(): void {
    this.listingService.getPropertyTypes().subscribe((d) => this.propertyTypes.set(d));
    this.listingService.getNeighborhoods().subscribe((d) => this.neighborhoods.set(d));
    this.listingService.getFacilities().subscribe((d) => this.facilities.set(d));
    this.search();
  }

  toggleFacility(id: number): void {
    this.selectedFacilities.update((list) =>
      list.includes(id) ? list.filter((x) => x !== id) : [...list, id]
    );
  }

  search(): void {
    this.loading.set(true);
    const params: ListingSearchParams = {
      purpose: this.purpose || undefined,
      propertyTypeId: this.propertyTypeId ?? undefined,
      neighborhoodId: this.neighborhoodId ?? undefined,
      minBedrooms: this.minBedrooms ?? undefined,
      minPriceEtb: this.minPriceEtb ?? undefined,
      maxPriceEtb: this.maxPriceEtb ?? undefined,
      facilityIds: this.selectedFacilities()
    };
    this.listingService.searchListings(params).subscribe({
      next: (data) => {
        this.listings.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  reset(): void {
    this.purpose = '';
    this.propertyTypeId = null;
    this.neighborhoodId = null;
    this.minBedrooms = null;
    this.minPriceEtb = null;
    this.maxPriceEtb = null;
    this.selectedFacilities.set([]);
    this.search();
  }
}
