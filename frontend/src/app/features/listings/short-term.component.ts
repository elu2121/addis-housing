import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary, ReferenceItem } from '../../core/models/listing.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';

@Component({
  selector: 'app-short-term',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="st-hero ah-card">
      <h1>{{ 'SHORT_TERM.TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'SHORT_TERM.DESC' | translate }}</p>

      <form class="st-filters" (ngSubmit)="search()">
        <label class="field">
          <span>{{ 'LISTINGS.NEIGHBORHOOD' | translate }}</span>
          <select class="ah-input" name="neighborhoodId" [(ngModel)]="neighborhoodId">
            <option [ngValue]="0">{{ 'LISTINGS.ALL' | translate }}</option>
            @for (n of neighborhoods(); track n.id) {
              <option [ngValue]="n.id">{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
            }
          </select>
        </label>

        <label class="field">
          <span>{{ 'SHORT_TERM.CHECK_IN' | translate }}</span>
          <input class="ah-input" type="date" name="checkIn" [(ngModel)]="checkIn" />
        </label>

        <label class="field">
          <span>{{ 'SHORT_TERM.CHECK_OUT' | translate }}</span>
          <input class="ah-input" type="date" name="checkOut" [(ngModel)]="checkOut" />
        </label>

        <label class="field">
          <span>{{ 'SHORT_TERM.PEOPLE' | translate }}</span>
          <input class="ah-input" type="number" min="1" name="people" [(ngModel)]="people" />
        </label>

        <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SEARCH' | translate }}</button>
      </form>
    </section>

    @if (results().length === 0) {
      <div class="ah-card empty">{{ 'SHORT_TERM.NO_RESULTS' | translate }}</div>
    } @else {
      <div class="st-grid">
        @for (item of results(); track item.id) {
          <article class="ah-card st-card">
            @if (item.primaryPhotoUrl) {
              <img [src]="listingService.photoUrl(item.primaryPhotoUrl)" [alt]="item.title" class="thumb" />
            }
            <div class="body">
              <div class="badges">
                <span class="ah-badge">{{ ('PRICE_TYPE.' + item.priceType) | translate }}</span>
              </div>
              <h3>{{ item.title }}</h3>
              <p class="meta">{{ item.neighborhood }} · {{ item.propertyType }}</p>
              <p class="price">{{ item.priceEtb.toLocaleString() }} ETB / {{ ('PRICE_TYPE.' + item.priceType) | translate }}</p>
              <a class="ah-btn ah-btn-primary" [routerLink]="['/listings', item.id]">{{ 'LISTINGS.VIEW_DETAILS' | translate }}</a>
            </div>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .st-hero { margin: var(--ah-space-4) 0; }
    .subtitle { color: var(--ah-text-muted); margin-bottom: var(--ah-space-4); }
    .st-filters { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); align-items: end; }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .st-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); gap: var(--ah-space-4); margin-top: var(--ah-space-4); }
    .st-card { padding: 0; overflow: hidden; display: flex; flex-direction: column; }
    .thumb { width: 100%; height: 180px; object-fit: cover; }
    .body { padding: var(--ah-space-3); display: flex; flex-direction: column; gap: 6px; }
    .badges { display: flex; gap: 6px; flex-wrap: wrap; }
    .meta { margin: 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .price { margin: 0; font-weight: 700; color: var(--ah-primary); }
    .empty { color: var(--ah-text-muted); text-align: center; margin-top: var(--ah-space-4); }
  `]
})
export class ShortTermComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly listingService = inject(ListingService);

  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly results = signal<ListingSummary[]>([]);

  neighborhoodId = 0;
  checkIn = '';
  checkOut = '';
  people = 1;

  ngOnInit(): void {
    this.listingService.getNeighborhoods().subscribe({ next: (d) => this.neighborhoods.set(d) });
    this.search();
  }

  search(): void {
    this.listingService.searchListings({
      neighborhoodId: this.neighborhoodId > 0 ? this.neighborhoodId : undefined,
      purpose: 'ShortTerm',
      checkIn: this.checkIn || undefined,
      checkOut: this.checkOut || undefined,
      people: this.people > 0 ? this.people : undefined
    }).subscribe({
      next: (items: ListingSummary[]) => this.results.set(items)
    });
  }
}
