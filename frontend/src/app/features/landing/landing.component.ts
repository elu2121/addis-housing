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
      <div class="hero-sidebar">
        <span class="ah-badge hero-badge">{{ 'APP.TAGLINE' | translate }}</span>
        <h1>{{ 'LANDING.HERO_TITLE' | translate }}</h1>
        <p class="hero-sub">{{ 'LANDING.HERO_SUB' | translate }}</p>
        <blockquote class="hero-quote">"{{ 'LANDING.QUOTE' | translate }}"</blockquote>
      </div>
      <div class="hero-media">
        <img src="/demo-photos/hero.jpg" alt="Addis Housing luxury residence" />
      </div>
      <form class="hero-search" (ngSubmit)="goSearch()">
        <select class="ah-input" name="purpose" [(ngModel)]="purpose" [attr.aria-label]="'LANDING.LOOKING_TO' | translate">
          <option value="">{{ 'LANDING.LOOKING_TO' | translate }}</option>
          <option value="ForRent">{{ 'LISTINGS.FOR_RENT' | translate }}</option>
          <option value="ForSale">{{ 'LISTINGS.FOR_SALE' | translate }}</option>
          <option value="ShortTerm">{{ 'LISTINGS.SHORT_TERM' | translate }}</option>
          <option value="Guesthouse">{{ 'LISTINGS.GUESTHOUSE' | translate }}</option>
        </select>
        <select class="ah-input" name="neighborhoodId" [(ngModel)]="neighborhoodId" aria-label="Neighborhood">
          <option [ngValue]="null">{{ 'LISTINGS.NEIGHBORHOOD' | translate }}</option>
          @for (n of neighborhoods(); track n.id) {
            <option [ngValue]="n.id">{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
          }
        </select>
        <button class="ah-btn ah-btn-primary" type="submit">{{ 'LISTINGS.SEARCH' | translate }}</button>
      </form>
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
                <img [src]="demoPhoto(item, $index)" [alt]="item.title" />
                <span class="ah-badge tier-badge">{{ ('TIER.' + item.tier.toUpperCase()) | translate }}</span>
              </div>
              <div class="preview-body">
                <h3>{{ item.title }}</h3>
                <p class="meta">
                  {{ auth.currentLang() === 'am' ? (item.neighborhoodNameAm || item.neighborhood) : item.neighborhood }}
                  · {{ auth.currentLang() === 'am' ? (item.propertyTypeNameAm || item.propertyType) : item.propertyType }}
                  @if (item.areaSqm) { · {{ item.areaSqm }} {{ 'LISTINGS.SQM_UNIT' | translate }} }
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

    @if (propertyTypes().length > 0) {
      <section class="section-block">
        <div class="section-head">
          <h2>{{ 'LANDING.BROWSE_TYPES' | translate }}</h2>
        </div>
        <div class="chip-grid">
          @for (pt of propertyTypes(); track pt.id) {
            <a class="ah-card chip-card" [routerLink]="['/listings']" [queryParams]="{ propertyTypeId: pt.id }">
              {{ auth.currentLang() === 'am' ? pt.nameAm : pt.nameEn }}
            </a>
          }
        </div>
      </section>
    }

    @if (neighborhoods().length > 0) {
      <section class="section-block">
        <div class="section-head">
          <h2>{{ 'LANDING.NEIGHBORHOODS_TITLE' | translate }}</h2>
        </div>
        <div class="chip-grid">
          @for (n of neighborhoods(); track n.id) {
            <a class="ah-card chip-card" [routerLink]="['/listings']" [queryParams]="{ neighborhoodId: n.id }">
              <strong>{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</strong>
              @if (n.subCity) {
                <span class="chip-sub">{{ n.subCity }}</span>
              }
            </a>
          }
        </div>
      </section>
    }

    <section class="ah-card cta-band">
      <div>
        <h2>{{ 'LANDING.CTA_TITLE' | translate }}</h2>
        <p>{{ 'LANDING.CTA_DESC' | translate }}</p>
      </div>
      <div class="hero-ctas">
        <a class="ah-btn ah-btn-primary" routerLink="/listings">{{ 'LANDING.BROWSE_LISTINGS' | translate }}</a>
        @if (!auth.isAuthenticated()) {
          <a class="ah-btn ah-btn-outline" routerLink="/register">{{ 'NAV.REGISTER' | translate }}</a>
        }
      </div>
    </section>

    <footer class="site-footer">
      <div class="footer-inner">
        <div>
          <strong>{{ 'APP.NAME' | translate }}</strong>
          <p class="footer-muted">{{ 'APP.TAGLINE' | translate }}</p>
        </div>
        <nav class="footer-links">
          <a routerLink="/listings">{{ 'NAV.HOME' | translate }}</a>
          <a routerLink="/check">{{ 'CHECK_PAGE.TITLE' | translate }}</a>
          <a routerLink="/about">{{ 'NAV.ABOUT' | translate }}</a>
          <a routerLink="/contact">{{ 'NAV.CONTACT' | translate }}</a>
        </nav>
      </div>
    </footer>
  `,
  styles: [`
    .hero { margin: 0 0 var(--ah-space-5); padding: 0; border-radius: 0 0 var(--ah-radius-lg) var(--ah-radius-lg); overflow: hidden; display: grid; grid-template-columns: minmax(340px, 460px) 1fr; min-height: 500px; border: 1px solid var(--ah-border); border-top: none; box-shadow: var(--ah-shadow-md); position: relative; background: var(--ah-surface); }
    .hero-sidebar { position: relative; z-index: 2; padding: var(--ah-space-6) var(--ah-space-6) var(--ah-space-6) var(--ah-space-5); display: flex; flex-direction: column; justify-content: flex-start; gap: var(--ah-space-4); background: var(--ah-surface); color: var(--ah-text); border-inline-end: 2px solid var(--ah-gold); border-start-end-radius: 50% 100%; border-end-end-radius: 50% 100%; margin-inline-end: -70px; }
    .hero-badge { align-self: flex-start; background: var(--ah-accent); color: var(--ah-primary); border: 1px solid var(--ah-gold); letter-spacing: 0.03em; font-size: 0.72rem; padding: 5px 12px; }
    .hero h1 { font-size: clamp(2.1rem, 3.8vw, 3rem); letter-spacing: -0.015em; margin: 0; line-height: 1.12; color: var(--ah-text); max-width: 88%; }
    .hero-sub { font-size: 1.02rem; margin: 0; line-height: 1.6; color: var(--ah-text-muted); max-width: 86%; }
    .hero-quote { margin: 0; padding-inline-start: var(--ah-space-3); border-inline-start: 3px solid var(--ah-gold); font-style: italic; color: var(--ah-gold-text); font-size: 0.98rem; max-width: 86%; }
    .hero-search { position: absolute; z-index: 3; right: var(--ah-space-5); bottom: var(--ah-space-4); width: min(620px, calc(100% - 420px)); display: grid; grid-template-columns: 1fr 1fr auto; gap: var(--ah-space-2); padding: var(--ah-space-2); background: rgba(16, 26, 21, 0.72); backdrop-filter: blur(10px); border: 1px solid var(--ah-gold); border-radius: var(--ah-radius-md); }
    .hero-ctas { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .hero-media { position: relative; min-height: 360px; background: var(--ah-bg); overflow: hidden; }
    .hero-media img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .hero-secondary-btn { background: var(--ah-surface); color: var(--ah-text); border: 1px solid var(--ah-border); }
    .hero-secondary-btn:hover { background: var(--ah-accent); }
    .highlights-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-4); margin-bottom: var(--ah-space-6); }
    .highlight-card p { margin: 0; color: var(--ah-text-muted); font-size: 0.9375rem; }
    .section-block { margin-bottom: var(--ah-space-6); }
    .section-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: var(--ah-space-3); }
    .section-head a { color: var(--ah-primary); font-weight: 600; text-decoration: none; }
    .preview-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: var(--ah-space-4); }
    .preview-card { padding: 0; overflow: hidden; text-decoration: none; color: inherit; display: flex; flex-direction: column; transition: transform 0.15s ease, box-shadow 0.15s ease, border-color 0.15s ease; }
    .preview-card:hover { transform: translateY(-2px); box-shadow: var(--ah-shadow-md); border-color: var(--ah-primary); }
    .preview-thumb { position: relative; height: 220px; background: var(--ah-bg); }
    .preview-thumb img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .thumb-placeholder { height: 100%; display: flex; align-items: center; justify-content: center; color: var(--ah-text-muted); }
    .tier-badge { position: absolute; top: var(--ah-space-2); left: var(--ah-space-2); background: var(--ah-primary); color: var(--ah-on-primary); }
    .preview-body { padding: var(--ah-space-4); display: flex; flex-direction: column; gap: var(--ah-space-1); }
    .preview-body h3 { margin: 0; }
    .meta { margin: 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .price { margin: var(--ah-space-1) 0 0; font-weight: 700; color: var(--ah-primary); }
    .price-type { font-weight: 400; font-size: 0.8125rem; color: var(--ah-text-muted); }
    .chip-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(170px, 1fr)); gap: var(--ah-space-3); }
    .chip-card { text-decoration: none; color: inherit; padding: var(--ah-space-3); display: flex; flex-direction: column; gap: 2px; transition: border-color 0.15s ease; }
    .chip-card:hover { border-color: var(--ah-primary); }
    .chip-sub { font-size: 0.8rem; color: var(--ah-text-muted); }
    .cta-band { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-4); flex-wrap: wrap; padding: var(--ah-space-5); margin-bottom: var(--ah-space-6); }
    .cta-band h2 { margin: 0 0 var(--ah-space-1); }
    .cta-band p { margin: 0; color: var(--ah-text-muted); }
    .site-footer { border-top: 1px solid var(--ah-border); padding: var(--ah-space-5) 0; margin-top: var(--ah-space-5); }
    .footer-inner { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-4); flex-wrap: wrap; }
    .footer-muted { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .footer-links { display: flex; gap: var(--ah-space-4); flex-wrap: wrap; }
    .footer-links a { color: var(--ah-text-muted); text-decoration: none; font-size: 0.9rem; }
    .footer-links a:hover { color: var(--ah-primary); }
    @media (max-width: 860px) { .hero { grid-template-columns: 1fr; } .hero-sidebar { border-inline-end: none; border-radius: 0; margin-inline-end: 0; padding: var(--ah-space-5) var(--ah-space-4); border-bottom: 2px solid var(--ah-gold); } .hero-media { min-height: 280px; } .hero-search { position: static; width: auto; margin: var(--ah-space-3); grid-template-columns: 1fr; background: var(--ah-surface); } }
  `]
})
export class LandingComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly listingService = inject(ListingService);
  private readonly router = inject(Router);

  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly propertyTypes = signal<ReferenceItem[]>([]);
  readonly topListings = signal<ListingSummary[]>([]);

  purpose = '';
  neighborhoodId: number | null = null;

  ngOnInit(): void {
    this.listingService.getNeighborhoods().subscribe((d) => this.neighborhoods.set(d));
    this.listingService.getPropertyTypes().subscribe((d) => this.propertyTypes.set(d));
    this.listingService.searchListings({}).subscribe({
      next: (items) => this.topListings.set(items.slice(0, 6)),
      error: () => {}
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

  goSearch(): void {
    this.router.navigate(['/listings'], {
      queryParams: {
        purpose: this.purpose || undefined,
        neighborhoodId: this.neighborhoodId ?? undefined
      }
    });
  }
}
