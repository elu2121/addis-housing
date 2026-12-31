import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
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
      <h1>{{ pageTitle() }}</h1>
      <p class="subtitle">{{ 'PAGES.HOME_DESC' | translate }}</p>
    </section>

    <form class="ah-card filters-card" (ngSubmit)="search()">
      <div class="primary-row">
        <select class="ah-input" name="neighborhoodId" [(ngModel)]="neighborhoodId" aria-label="Neighborhood">
          <option [ngValue]="null">{{ 'LISTINGS.NEIGHBORHOOD' | translate }}: {{ 'COMMON.ALL' | translate }}</option>
          @for (n of neighborhoods(); track n.id) {
            <option [ngValue]="n.id">{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
          }
        </select>

        <select class="ah-input" name="propertyTypeId" [(ngModel)]="propertyTypeId" aria-label="Property type">
          <option [ngValue]="null">{{ 'LISTINGS.PROPERTY_TYPE' | translate }}: {{ 'COMMON.ALL' | translate }}</option>
          @for (pt of propertyTypes(); track pt.id) {
            <option [ngValue]="pt.id">{{ auth.currentLang() === 'am' ? pt.nameAm : pt.nameEn }}</option>
          }
        </select>

        <input class="ah-input" type="number" min="1" name="maxPriceEtb" [(ngModel)]="maxPriceEtb" [placeholder]="'LISTINGS.MAX_PRICE' | translate" />

        <button class="ah-btn ah-btn-outline" type="button" (click)="showMore.set(!showMore())">
          {{ showMore() ? (auth.currentLang() === 'am' ? 'ማጣሪያዎችን ደብቅ' : 'Hide filters') : (auth.currentLang() === 'am' ? 'ማጣሪያዎችን አሳይ' : 'Show filters') }}
        </button>

        <button class="ah-btn ah-btn-primary" type="submit">{{ 'LISTINGS.SEARCH' | translate }}</button>
      </div>

      @if (filterError()) {
        <div class="err-msg">{{ filterError() }}</div>
      }

      @if (showMore()) {
        <div class="more-panel">
          <div class="filters-grid">
            <label class="field">
              <span>{{ 'LISTINGS.MIN_BEDROOMS' | translate }}</span>
              <input class="ah-input" type="number" min="0" name="minBedrooms" [(ngModel)]="minBedrooms" />
            </label>

            <label class="field">
              <span>{{ 'LISTINGS.MIN_PRICE' | translate }}</span>
              <input class="ah-input" type="number" min="1" name="minPriceEtb" [(ngModel)]="minPriceEtb" />
            </label>

            <label class="field">
              <span>{{ 'LISTINGS.MIN_AREA' | translate }}</span>
              <input class="ah-input" type="number" min="1" name="minAreaSqm" [(ngModel)]="minAreaSqm" />
            </label>

            <label class="field">
              <span>{{ 'LISTINGS.MAX_AREA' | translate }}</span>
              <input class="ah-input" type="number" min="1" name="maxAreaSqm" [(ngModel)]="maxAreaSqm" />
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
        </div>
      }

      <div class="meta-row">
        <span class="result-count"><strong>{{ listings().length }}</strong> {{ listings().length === 1 ? 'listing' : 'listings' }}</span>
        @if (hasActiveFilters()) {
          <button class="ah-btn ah-btn-outline" type="button" (click)="reset()">{{ 'COMMON.RESET' | translate }}</button>
        }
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
              <img [src]="demoPhoto(item, $index)" [alt]="item.title" />
              <span class="ah-badge tier-badge" [attr.data-tier]="item.tier">
                {{ ('TIER.' + item.tier.toUpperCase()) | translate }}
              </span>
            </div>
            <div class="card-body">
              <h3>{{ item.title }}</h3>
              <p class="meta">
                {{ auth.currentLang() === 'am' ? (item.neighborhoodNameAm || item.neighborhood) : item.neighborhood }}
                · {{ auth.currentLang() === 'am' ? (item.propertyTypeNameAm || item.propertyType) : item.propertyType }}
                · {{ item.bedrooms }} {{ 'LISTINGS.BEDS' | translate }}
                @if (item.areaSqm) { · {{ item.areaSqm }} {{ 'LISTINGS.SQM_UNIT' | translate }} }
              </p>
              @if (item.posterType === 'Agent') {
                <span class="ah-badge">{{ auth.currentLang() === 'am' ? 'በደላላ የተለጠፈ' : 'Posted by agent' }}</span>
              }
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
    .filters-card { margin-bottom: var(--ah-space-5); display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .purpose-tabs { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .primary-row { display: grid; grid-template-columns: 1fr 1fr minmax(190px, 1fr) auto auto; gap: var(--ah-space-2); align-items: center; }
    .more-panel { padding-top: var(--ah-space-3); border-top: 1px solid var(--ah-border); display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .filters-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .facilities-row { display: flex; flex-wrap: wrap; align-items: center; gap: var(--ah-space-2); }
    .fac-label { font-size: 0.875rem; font-weight: 600; }
    .fac-chip { display: inline-flex; align-items: center; gap: var(--ah-space-1); padding: var(--ah-space-1) var(--ah-space-2); border: 1px solid var(--ah-border); border-radius: var(--ah-radius-sm); font-size: 0.8125rem; cursor: pointer; }
    .meta-row { display: flex; justify-content: space-between; align-items: center; font-size: 0.9rem; color: var(--ah-text-muted); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-2) var(--ah-space-3); border-radius: var(--ah-radius-sm); font-size: 0.875rem; }
    .listings-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(290px, 1fr)); gap: var(--ah-space-4); }
    .listing-card { padding: 0; overflow: hidden; text-decoration: none; color: inherit; display: flex; flex-direction: column; transition: transform 0.15s ease, box-shadow 0.15s ease; }
    .listing-card:hover { transform: translateY(-2px); box-shadow: var(--ah-shadow-md); }
    .thumb-wrap { position: relative; height: 190px; background: var(--ah-bg); }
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
    @media (max-width: 820px) { .primary-row { grid-template-columns: 1fr; } }
  `]
})
export class ListingSearchComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly listingService = inject(ListingService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly propertyTypes = signal<ReferenceItem[]>([]);
  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly facilities = signal<ReferenceItem[]>([]);
  readonly listings = signal<ListingSummary[]>([]);
  readonly selectedFacilities = signal<number[]>([]);
  readonly loading = signal(false);
  readonly showMore = signal(false);
  readonly filterError = signal('');
  private routePurpose = '';

  readonly pageTitle = computed(() => {
    const am = this.auth.currentLang() === 'am';
    if (this.purpose === 'ForRent') return am ? 'የሚከራዩ ቤቶች' : 'Houses for rent';
    if (this.purpose === 'ForSale') return am ? 'የሚሸጡ ቤቶች' : 'Houses for sale';
    if (this.purpose === 'ShortTerm') return am ? 'አጭር ጊዜ ቆይታ' : 'Short-term stays';
    return am ? 'ሁሉም ቤቶች' : 'All listings';
  });

  purpose = '';
  propertyTypeId: number | null = null;
  neighborhoodId: number | null = null;
  minBedrooms: number | null = null;
  minPriceEtb: number | null = null;
  maxPriceEtb: number | null = null;
  minAreaSqm: number | null = null;
  maxAreaSqm: number | null = null;

  readonly hasActiveFilters = computed(() =>
    Boolean(this.purpose || this.propertyTypeId || this.neighborhoodId || this.minBedrooms || this.minPriceEtb || this.maxPriceEtb || this.minAreaSqm || this.maxAreaSqm || this.selectedFacilities().length)
  );

  ngOnInit(): void {
    this.listingService.getPropertyTypes().subscribe((d) => this.propertyTypes.set(d));
    this.listingService.getNeighborhoods().subscribe((d) => this.neighborhoods.set(d));
    this.listingService.getFacilities().subscribe((d) => this.facilities.set(d));

    this.route.data.subscribe((data) => {
      const nextPurpose = (data['purpose'] as string) || '';
      const purposeChanged = this.routePurpose !== nextPurpose;
      this.routePurpose = nextPurpose;
      const qp = this.route.snapshot.queryParamMap;
      if (purposeChanged) {
        this.propertyTypeId = null;
        this.neighborhoodId = null;
        this.minBedrooms = null;
        this.minPriceEtb = null;
        this.maxPriceEtb = null;
        this.minAreaSqm = null;
        this.maxAreaSqm = null;
        this.selectedFacilities.set([]);
        this.filterError.set('');
      }
      this.purpose = nextPurpose || qp.get('purpose') || '';
      if (!purposeChanged) {
        if (qp.get('propertyTypeId')) this.propertyTypeId = Number(qp.get('propertyTypeId'));
        if (qp.get('neighborhoodId')) this.neighborhoodId = Number(qp.get('neighborhoodId'));
        if (qp.get('minPriceEtb')) this.minPriceEtb = Number(qp.get('minPriceEtb'));
        if (qp.get('maxPriceEtb')) this.maxPriceEtb = Number(qp.get('maxPriceEtb'));
        if (qp.get('minBedrooms')) this.minBedrooms = Number(qp.get('minBedrooms'));
        if (qp.get('minAreaSqm')) this.minAreaSqm = Number(qp.get('minAreaSqm'));
        if (qp.get('maxAreaSqm')) this.maxAreaSqm = Number(qp.get('maxAreaSqm'));
      }
      this.search();
    });
  }

  setPurpose(p: string): void {
    this.purpose = p;
    this.search();
  }

  toggleFacility(id: number): void {
    this.selectedFacilities.update((list) =>
      list.includes(id) ? list.filter((x) => x !== id) : [...list, id]
    );
  }

  private toNum(v: unknown): number | null {
    if (v === null || v === undefined || v === '') return null;
    const n = Number(v);
    return Number.isFinite(n) ? n : null;
  }

  search(): void {
    this.filterError.set('');
    const minP = this.toNum(this.minPriceEtb);
    const maxP = this.toNum(this.maxPriceEtb);
    const minBeds = this.toNum(this.minBedrooms);
    const minA = this.toNum(this.minAreaSqm);
    const maxA = this.toNum(this.maxAreaSqm);

    if ((minP != null && minP <= 0) || (maxP != null && maxP <= 0)) {
      this.filterError.set('Price must be greater than 0.');
      return;
    }
    if (minP != null && maxP != null && minP >= maxP) {
      this.filterError.set('Min price must be less than max price.');
      return;
    }
    if (minA != null && maxA != null && minA >= maxA) {
      this.filterError.set('Min area must be less than max area.');
      return;
    }

    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        purpose: this.purpose || null,
        propertyTypeId: this.propertyTypeId,
        neighborhoodId: this.neighborhoodId,
        minPriceEtb: minP,
        maxPriceEtb: maxP,
        minBedrooms: minBeds,
        minAreaSqm: minA,
        maxAreaSqm: maxA
      },
      queryParamsHandling: 'merge'
    });

    this.loading.set(true);
    const params: ListingSearchParams = {
      purpose: this.purpose || undefined,
      propertyTypeId: this.propertyTypeId ?? undefined,
      neighborhoodId: this.neighborhoodId ?? undefined,
      minBedrooms: minBeds ?? undefined,
      minPriceEtb: minP ?? undefined,
      maxPriceEtb: maxP ?? undefined,
      minAreaSqm: minA ?? undefined,
      maxAreaSqm: maxA ?? undefined,
      facilityIds: this.selectedFacilities()
    };
    this.listingService.searchListings(params).subscribe({
      next: (data) => {
        this.listings.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.filterError.set(err?.error?.detail || 'Could not filter listings. Please check your inputs and try again.');
      }
    });
  }

  private readonly demoPhotos = [
    '/demo-photos/apartment-2bed.jpg',
    '/demo-photos/luxury-villa.jpg',
    '/demo-photos/compound-residence.jpg',
    '/demo-photos/apartment-1bed.jpg',
    '/demo-photos/penthouse.jpg',
    '/demo-photos/townhouse.jpg',
    '/demo-photos/duplex.jpg',
    '/demo-photos/furnished-house-1.jpg',
    '/demo-photos/condominium.jpg',
    '/demo-photos/house-with-parking.jpg',
    '/demo-photos/furnished-house-2.jpg',
    '/demo-photos/apartment.jpg',
    '/demo-photos/shop.jpg',
    '/demo-photos/event-hall.jpg',
    '/demo-photos/warehouse.jpg'
  ];

  demoPhoto(item: ListingSummary, index: number): string {
    if (item.primaryPhotoUrl && !item.title.startsWith('[Demo]')) {
      return this.listingService.photoUrl(item.primaryPhotoUrl);
    }
    const t = (item.title + ' ' + item.propertyType).toLowerCase();
    if (t.includes('villa')) return '/demo-photos/luxury-villa.jpg';
    if (t.includes('g+2') || t.includes('compound')) return '/demo-photos/compound-residence.jpg';
    if (t.includes('penthouse')) return '/demo-photos/penthouse.jpg';
    if (t.includes('townhouse')) return '/demo-photos/townhouse.jpg';
    if (t.includes('duplex')) return '/demo-photos/duplex.jpg';
    if (t.includes('condo')) return '/demo-photos/condominium.jpg';
    if (t.includes('furnished')) return '/demo-photos/furnished-house-1.jpg';
    if (t.includes('shop')) return '/demo-photos/shop.jpg';
    if (t.includes('hall')) return '/demo-photos/event-hall.jpg';
    if (t.includes('warehouse')) return '/demo-photos/warehouse.jpg';
    if (t.includes('1br') || t.includes('studio')) return '/demo-photos/apartment-1bed.jpg';
    if (t.includes('2br')) return '/demo-photos/apartment-2bed.jpg';
    return this.demoPhotos[index % this.demoPhotos.length];
  }

  reset(): void {
    this.purpose = this.routePurpose;
    this.propertyTypeId = null;
    this.neighborhoodId = null;
    this.minBedrooms = null;
    this.minPriceEtb = null;
    this.maxPriceEtb = null;
    this.minAreaSqm = null;
    this.maxAreaSqm = null;
    this.selectedFacilities.set([]);
    this.filterError.set('');
    this.search();
  }
}
