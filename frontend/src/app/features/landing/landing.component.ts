import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary } from '../../core/models/listing.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <section class="hero ah-card">
      <div class="hero-content">
        <span class="ah-badge hero-badge">{{ 'APP.TAGLINE' | translate }}</span>
        <h1>{{ 'LANDING.HERO_TITLE' | translate }}</h1>
        <p class="hero-sub">{{ 'LANDING.HERO_SUB' | translate }}</p>
        <div class="hero-ctas">
          <a class="ah-btn ah-btn-primary" routerLink="/listings">{{ 'LANDING.BROWSE_LISTINGS' | translate }}</a>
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

    <section class="section-block">
      <h2>{{ 'LANDING.NEIGHBORHOODS_TITLE' | translate }}</h2>
      <div class="hoods-grid">
        @for (hood of featuredNeighborhoods; track hood) {
          <a class="ah-card hood-card" routerLink="/listings" [queryParams]="{ neighborhood: hood }">
            <strong>{{ hood }}</strong>
            <span>{{ 'LANDING.EXPLORE' | translate }} →</span>
          </a>
        }
      </div>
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
              <span class="ah-badge tier-badge">{{ ('TIER.' + item.tier.toUpperCase()) | translate }}</span>
              <h3>{{ item.title }}</h3>
              <p class="meta">{{ item.neighborhood }} · {{ item.propertyType }}</p>
              <p class="price">{{ item.priceEtb.toLocaleString() }} ETB</p>
            </a>
          }
        </div>
      </section>
    }
  `,
  styles: [`
    .hero { margin: var(--ah-space-6) 0; padding: var(--ah-space-7) var(--ah-space-6); background: var(--ah-accent); border: 1px solid var(--ah-border); box-shadow: var(--ah-shadow-md); }
    .hero-content { max-width: 720px; display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .hero-badge { align-self: flex-start; background: var(--ah-surface); color: var(--ah-primary); border: 1px solid var(--ah-border); letter-spacing: 0.04em; text-transform: uppercase; }
    .hero h1 { font-size: 2.5rem; letter-spacing: -0.01em; }
    .hero-sub { color: var(--ah-text-muted); font-size: 1.0625rem; margin: 0; line-height: 1.6; }
    .hero-ctas { display: flex; gap: var(--ah-space-3); flex-wrap: wrap; margin-top: var(--ah-space-3); }
    .highlights-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-4); margin-bottom: var(--ah-space-6); }
    .highlight-card p { margin: 0; color: var(--ah-text-muted); font-size: 0.9375rem; }
    .section-block { margin-bottom: var(--ah-space-6); }
    .section-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: var(--ah-space-3); }
    .section-head a { color: var(--ah-primary); font-weight: 600; text-decoration: none; }
    .hoods-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: var(--ah-space-3); }
    .hood-card { text-decoration: none; color: inherit; display: flex; flex-direction: column; gap: var(--ah-space-1); padding: var(--ah-space-4); transition: box-shadow 0.15s ease, border-color 0.15s ease; }
    .hood-card:hover { box-shadow: var(--ah-shadow-md); border-color: var(--ah-primary); }
    .hood-card span { color: var(--ah-primary); font-size: 0.8125rem; font-weight: 600; }
    .preview-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: var(--ah-space-4); }
    .preview-card { text-decoration: none; color: inherit; display: flex; flex-direction: column; gap: var(--ah-space-2); }
    .tier-badge { align-self: flex-start; background: var(--ah-primary); color: var(--ah-on-primary); }
    .meta { margin: 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .price { margin: 0; font-weight: 700; color: var(--ah-primary); }
  `]
})
export class LandingComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly listingService = inject(ListingService);

  readonly featuredNeighborhoods = ['Bole', 'CMC', 'Kazanchis', 'Ayat', 'Sarbet', 'Old Airport'];
  readonly topListings = signal<ListingSummary[]>([]);

  ngOnInit(): void {
    this.listingService.searchListings({}).subscribe({
      next: (items) => this.topListings.set(items.slice(0, 3)),
      error: () => {}
    });
  }
}
