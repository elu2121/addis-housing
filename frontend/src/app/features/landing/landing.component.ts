import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary, ReferenceItem } from '../../core/models/listing.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="hero ah-card">
      <div class="hero-content">
        <span class="ah-badge hero-badge">{{ 'APP.TAGLINE' | translate }}</span>
        <h1>{{ 'LANDING.HERO_TITLE' | translate }}</h1>
        <p class="hero-sub">{{ 'LANDING.HERO_SUB' | translate }}</p>

        <form class="hero-search" (ngSubmit)="goSearch()">
          <select class="ah-input" name="purpose" [(ngModel)]="purpose">
            <option value="">{{ 'COMMON.ALL' | translate }}</option>
            <option value="ForRent">{{ 'LISTINGS.FOR_RENT' | translate }}</option>
            <option value="ForSale">{{ 'LISTINGS.FOR_SALE' | translate }}</option>
          </select>
          <select class="ah-input" name="neighborhoodId" [(ngModel)]="neighborhoodId">
            <option [ngValue]="null">{{ 'LISTINGS.NEIGHBORHOOD' | translate }}</option>
            @for (n of neighborhoods(); track n.id) {
              <option [ngValue]="n.id">{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
            }
          </select>
          <button class="ah-btn ah-btn-primary" type="submit">{{ 'LISTINGS.SEARCH' | translate }}</button>
        </form>

        <div class="hero-ctas">
          <a class="ah-btn ah-btn-outline" routerLink="/listings">{{ 'LANDING.BROWSE_LISTINGS' | translate }}</a>
          @if (!auth.isAuthenticated()) {
            <a class="ah-btn ah-btn-outline" routerLink="/login">{{ 'NAV.LOGIN' | translate }}</a>
            <a class="ah-btn ah-btn-outline" routerLink="/register">{{ 'NAV.REGISTER' | translate }}</a>
          }
        </div>
      </div>
    </section>

    <section class="highlights-grid">
      <article class="ah-card highlight-card">
        <h3>{{ 'LANDING.TRUST_1_TITLE' | translate }}</h3>
        <p>{{ 'LANDING.TRUST_1_DESC' | translate }}</p>
      </article>
      <article class="ah-card highlight-card">
        <h3>{{ 'LANDING.TRUST_2_TITLE' | translate }}</h3>
        <p>{{ 'LANDING.TRUST_2_DESC' | translate }}</p>
      </article>
      <article class="ah-card highlight-card">
        <h3>{{ 'LANDING.TRUST_3_TITLE' | translate }}</h3>
        <p>{{ 'LANDING.TRUST_3_DESC' | translate }}</p>
      </article>
    </section>

    @if (topListings().length > 0) {
      <section class="section-block">
        <div class="section-head">
          <h2>{{ 'LANDING.FEATURED_LISTINGS' | translate }}</h2>
          <a routerLink="/listings">{{ 'LANDING.VIEW_ALL' | translate }} →</a>
        </div>
        <div class="preview-grid">
          @for (item of topListings(); track item.id) {
            <a class="ah-card preview-card" [routerLink]="['/listings', item.id]">
              <div class="preview-thumb">
                @if (item.primaryPhotoUrl) {
                  <img [src]="listingService.photoUrl(item.primaryPhotoUrl)" [alt]="item.title" />
                } @else {
                  <div class="thumb-placeholder">{{ 'LISTINGS.NO_PHOTO' | translate }}</div>
                }
                <span class="ah-badge tier-badge">{{ ('TIER.' + item.tier.toUpperCase()) | translate }}</span>
              </div>
              <div class="preview-body">
                <h3>{{ item.title }}</h3>
                <p class="meta">
                  {{ auth.currentLang() === 'am' ? (item.neighborhoodNameAm || item.neighborhood) : item.neighborhood }}
                  · {{ auth.currentLang() === 'am' ? (item.propertyTypeNameAm || item.propertyType) : item.propertyType }}
                </p>
                <p class="price">
                  {{ item.priceEtb.toLocaleString() }} ETB
                  <span class="price-type">/ {{ ('PRICE_TYPE.' + item.priceType) | translate }}</span>
                </p>
              </div>
            </a>
          }
        </div>
      </section>
    }
  `,
  styles: [`
    .hero { margin: var(--ah-space-5) 0; padding: var(--ah-space-7) var(--ah-space-5); background: var(--ah-accent); border: 1px solid var(--ah-border); box-shadow: var(--ah-shadow-md); }
    .hero-content { max-width: 780px; display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .hero-badge { align-self: flex-start; background: var(--ah-surface); color: var(--ah-primary); border: 1px solid var(--ah-border); }
    .hero h1 { font-size: clamp(1.9rem, 4vw, 2.75rem); letter-spacing: -0.01em; margin: 0; }
    .hero-sub { color: var(--ah-text-muted); font-size: 1.0625rem; margin: 0; line-height: 1.6; }
    .hero-search { display: grid; grid-template-columns: 1fr 1fr auto; gap: var(--ah-space-2); margin-top: var(--ah-space-2); }
    .hero-ctas { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; margin-top: var(--ah-space-2); }
    .highlights-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-4); margin-bottom: var(--ah-space-6); }
    .highlight-card p { margin: 0; color: var(--ah-text-muted); font-size: 0.9375rem; }
    .section-block { margin-bottom: var(--ah-space-6); }
    .section-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: var(--ah-space-3); }
    .section-head a { color: var(--ah-primary); font-weight: 600; text-decoration: none; }
    .preview-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: var(--ah-space-4); }
    .preview-card { padding: 0; overflow: hidden; text-decoration: none; color: inherit; display: flex; flex-direction: column; transition: box-shadow 0.15s ease, border-color 0.15s ease; }
    .preview-card:hover { box-shadow: var(--ah-shadow-md); border-color: var(--ah-primary); }
    .preview-thumb { position: relative; height: 220px; background: var(--ah-bg); }
    .preview-thumb img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .thumb-placeholder { height: 100%; display: flex; align-items: center; justify-content: center; color: var(--ah-text-muted); }
    .tier-badge { position: absolute; top: var(--ah-space-2); left: var(--ah-space-2); background: var(--ah-primary); color: var(--ah-on-primary); }
    .preview-body { padding: var(--ah-space-4); display: flex; flex-direction: column; gap: var(--ah-space-1); }
    .preview-body h3 { margin: 0; }
    .meta { margin: 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .price { margin: var(--ah-space-1) 0 0; font-weight: 700; color: var(--ah-primary); }
    .price-type { font-weight: 400; font-size: 0.8125rem; color: var(--ah-text-muted); }
    @media (max-width: 700px) { .hero-search { grid-template-columns: 1fr; } .hero { padding: var(--ah-space-5) var(--ah-space-4); } }
  `]
})
export class LandingComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly listingService = inject(ListingService);
  private readonly router = inject(Router);

  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly topListings = signal<ListingSummary[]>([]);

  purpose = '';
  neighborhoodId: number | null = null;

  ngOnInit(): void {
    this.listingService.getNeighborhoods().subscribe((d) => this.neighborhoods.set(d));
    this.listingService.searchListings({}).subscribe({
      next: (items) => this.topListings.set(items.slice(0, 4)),
      error: () => {}
    });
  }

  goSearch(): void {
    this.router.navigate(['/listings'], {
      queryParams: {
        purpose: this.purpose || undefined,
        neighborhoodId: this.neighborhoodId ?? undefined
      }
    });
  }
}
