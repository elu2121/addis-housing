import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingDetail } from '../../core/models/listing.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';
import { NeighborhoodMapComponent } from '../../shared/components/neighborhood-map.component';

@Component({
  selector: 'app-listing-detail',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, TranslatePipe, NeighborhoodMapComponent],
  template: `
    @if (loading()) {
      <p class="status-msg">{{ 'COMMON.LOADING' | translate }}</p>
    } @else if (listing(); as item) {
      <div class="detail-layout">
        <section class="ah-card main-col">
          <div class="detail-top">
            <span class="ah-badge tier-badge" [attr.data-tier]="item.tier">
              {{ ('TIER.' + item.tier.toUpperCase()) | translate }}
            </span>
            <span class="ah-badge">{{ item.posterType }}</span>
            <span class="ah-badge" [class.verified]="item.ownerVerified">
              {{ (item.ownerVerified ? 'LISTINGS.VERIFIED' : 'LISTINGS.NOT_VERIFIED') | translate }}
            </span>
          </div>

          <h1>{{ item.title }}</h1>
          <p class="meta">{{ auth.currentLang() === 'am' ? (item.neighborhoodNameAm || item.neighborhood) : item.neighborhood }} · {{ auth.currentLang() === 'am' ? (item.propertyTypeNameAm || item.propertyType) : item.propertyType }} · {{ item.bedrooms }} {{ 'LISTINGS.BEDS' | translate }}@if (item.bathrooms != null) { · {{ item.bathrooms }} {{ 'LISTINGS.BATHS' | translate }} }@if (item.areaSqm) { · {{ item.areaSqm }} {{ 'LISTINGS.SQM_UNIT' | translate }} }</p>
          <p class="price">{{ item.priceEtb.toLocaleString() }} ETB <span>/ {{ ('PRICE_TYPE.' + item.priceType) | translate }}</span></p>
          @if (item.landAreaSqm || item.buildingAreaSqm) {
            <p class="meta">
              @if (item.landAreaSqm) { {{ 'LISTINGS.LAND_AREA_SQM' | translate }}: <strong>{{ item.landAreaSqm }} {{ 'LISTINGS.SQM_UNIT' | translate }}</strong> }
              @if (item.landAreaSqm && item.buildingAreaSqm) { · }
              @if (item.buildingAreaSqm) { {{ 'LISTINGS.BUILDING_AREA_SQM' | translate }}: <strong>{{ item.buildingAreaSqm }} {{ 'LISTINGS.SQM_UNIT' | translate }}</strong> }
            </p>
          }
          @if (item.availabilityConfirmedAtUtc) {
            <p class="meta">{{ 'LISTINGS.AVAILABILITY_CONFIRMED_ON' | translate }}: {{ item.availabilityConfirmedAtUtc | date:'mediumDate' }}</p>
          }
          @if (item.priceUpdatedAtUtc) {
            <p class="meta">{{ 'LISTINGS.PRICE_UPDATED_ON' | translate }}: {{ item.priceUpdatedAtUtc | date:'mediumDate' }}</p>
          }

          @if (item.photoUrls.length > 0) {
            <div class="gallery">
              @for (url of item.photoUrls; track url) {
                <img [src]="galleryPhoto(item, url, $index)" [alt]="item.title" />
              }
            </div>
          }

          <h2>{{ 'LISTINGS.DESCRIPTION' | translate }}</h2>
          <p class="desc">{{ item.description }}</p>

          @if (item.facilities.length > 0) {
            <h2>{{ 'LISTINGS.FACILITIES' | translate }}</h2>
            <div class="fac-list">
              @for (f of item.facilities; track f.id) {
                <span class="ah-badge fac-item">{{ auth.currentLang() === 'am' ? f.nameAm : f.nameEn }}</span>
              }
            </div>
          }

          <app-neighborhood-map [neighborhood]="item.neighborhood" />

          <div class="safety-notice">
            <strong>{{ 'LISTINGS.SAFETY_TITLE' | translate }}:</strong>
            {{ auth.currentLang() === 'am' ? item.safetyNoticeAm : item.safetyNoticeEn }}
            @if (auth.isSeeker()) {
              <div style="margin-top: var(--ah-space-2);">
                <span>{{ 'SEEKER_CHECK.PROMPT' | translate }}</span>
                <button type="button" class="ah-btn ah-btn-outline" style="margin-inline-start: 8px;" (click)="requestSeekerCheck()">
                  {{ 'SEEKER_CHECK.BTN' | translate }}
                </button>
              </div>
            }
          </div>
        </section>

        <aside class="side-col">
          <div class="ah-card side-card">
            <h3>{{ 'LISTINGS.CONTACT_OWNER' | translate }}</h3>
            @if (auth.isAuthenticated()) {
              <p class="phone">{{ item.ownerPhone || '—' }}</p>
            } @else {
              <p class="muted">{{ 'LISTINGS.LOGIN_FOR_CONTACT' | translate }}</p>
              <a class="ah-btn ah-btn-primary" routerLink="/login">{{ 'NAV.LOGIN' | translate }}</a>
            }

            @if (auth.isAuthenticated()) {
              <div class="action-row">
                <button
                  class="ah-btn ah-btn-outline fav-btn"
                  [class.fav-active]="isFavorited()"
                  type="button"
                  (click)="toggleFavorite()"
                  [attr.aria-label]="(isFavorited() ? 'LISTINGS.UNFAVORITE' : 'LISTINGS.FAVORITE') | translate"
                  [title]="(isFavorited() ? 'LISTINGS.UNFAVORITE' : 'LISTINGS.FAVORITE') | translate">
                  <span class="heart" aria-hidden="true">{{ isFavorited() ? '♥' : '♡' }}</span>
                </button>
                <button class="ah-btn ah-btn-outline" type="button" (click)="showReport.set(!showReport())">
                  {{ 'LISTINGS.REPORT' | translate }}
                </button>
              </div>
            }
          </div>

          @if (showReport()) {
            <form class="ah-card side-card" (ngSubmit)="submitReport()">
              <h3>{{ 'LISTINGS.REPORT_TITLE' | translate }}</h3>
              @if (reportMsg()) { <p class="ok-msg">{{ reportMsg() }}</p> }
              @if (reportErr()) { <p class="err-msg">{{ reportErr() }}</p> }
              <select class="ah-input" name="reportReason" [(ngModel)]="reportReason">
                <option [ngValue]="1">Suspicious price</option>
                <option [ngValue]="2">Fake or stolen photos</option>
                <option [ngValue]="3">Already rented</option>
                <option [ngValue]="4">Asks for money before viewing</option>
                <option [ngValue]="5">Other</option>
              </select>
              <textarea class="ah-input" name="reportNote" [(ngModel)]="reportNote" rows="2" placeholder="Optional note"></textarea>
              <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SUBMIT' | translate }}</button>
            </form>
          }

          @if (auth.isSeeker()) {
            <form class="ah-card side-card" (ngSubmit)="submitInquiry()">
              <h3>{{ 'INQUIRY.TITLE' | translate }}</h3>
              @if (inqMsg()) { <p class="ok-msg">{{ inqMsg() }}</p> }
              @if (inqErr()) { <p class="err-msg">{{ inqErr() }}</p> }

              <label class="field">
                <span>{{ 'INQUIRY.MOVE_IN_DATE' | translate }}</span>
                <input class="ah-input" type="date" name="moveInDate" [(ngModel)]="moveInDate" required />
              </label>

              <label class="field">
                <span>{{ 'INQUIRY.OCCUPANTS' | translate }}</span>
                <input class="ah-input" type="number" min="1" name="occupantsCount" [(ngModel)]="occupantsCount" required />
              </label>

              <label class="field">
                <span>{{ 'INQUIRY.DURATION' | translate }}</span>
                <input class="ah-input" type="text" name="intendedDuration" [(ngModel)]="intendedDuration" required />
              </label>

              <label class="check">
                <input type="checkbox" name="budgetConfirmed" [(ngModel)]="budgetConfirmed" />
                <span>{{ 'INQUIRY.BUDGET_CONFIRMED' | translate }}</span>
              </label>

              <textarea class="ah-input" name="inqMessage" [(ngModel)]="inqMessage" rows="3"></textarea>
              <button class="ah-btn ah-btn-primary" type="submit">{{ 'INQUIRY.SUBMIT' | translate }}</button>
            </form>
          }
        </aside>
      </div>
    }
  `,
  styles: [`
    .detail-layout { display: grid; grid-template-columns: 2fr 1fr; gap: var(--ah-space-5); margin: var(--ah-space-5) 0; }
    .detail-top { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; margin-bottom: var(--ah-space-3); }
    .verified { background: var(--ah-success-bg); color: var(--ah-success); }
    .meta { color: var(--ah-text-muted); }
    .price { font-size: 1.5rem; font-weight: 700; color: var(--ah-primary); }
    .price span { font-size: 0.9rem; font-weight: 400; color: var(--ah-text-muted); }
    .gallery { display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: var(--ah-space-2); margin: var(--ah-space-4) 0; }
    .gallery img { width: 100%; height: 150px; object-fit: cover; border-radius: var(--ah-radius-sm); }
    .desc { white-space: pre-line; margin-bottom: var(--ah-space-4); }
    .fac-list { display: flex; flex-wrap: wrap; gap: var(--ah-space-2); margin-bottom: var(--ah-space-4); }
    .fac-item { background: var(--ah-bg); border: 1px solid var(--ah-border); }
    .safety-notice { background: var(--ah-warning-bg); color: var(--ah-warning); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-top: var(--ah-space-4); }
    .side-col { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .side-card { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .action-row { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .fav-btn { display: inline-flex; align-items: center; gap: 6px; }
    .fav-btn .heart { font-size: 1.15rem; line-height: 1; }
    .fav-btn.fav-active .heart { color: #e11d48; }
    .fav-btn.fav-active { border-color: #e11d48; color: #e11d48; }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .check { display: inline-flex; align-items: center; gap: var(--ah-space-2); }
    .ok-msg { color: var(--ah-success); margin: 0; }
    .err-msg { color: var(--ah-error); margin: 0; }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .phone { font-size: 1.125rem; font-weight: 700; margin: 0; }
    @media (max-width: 900px) { .detail-layout { grid-template-columns: 1fr; } }
  `]
})
export class ListingDetailComponent implements OnInit {
  readonly id = input.required<string>();

  protected readonly auth = inject(AuthService);
  protected readonly listingService = inject(ListingService);

  readonly listing = signal<ListingDetail | null>(null);
  readonly loading = signal(true);
  readonly isFavorited = signal(false);
  readonly showReport = signal(false);

  reportReason: number | string = 1;
  reportNote = '';
  readonly reportMsg = signal('');
  readonly reportErr = signal('');

  moveInDate = '';
  occupantsCount = 1;
  intendedDuration = '6 months';
  budgetConfirmed = true;
  inqMessage = '';
  readonly inqMsg = signal('');
  readonly inqErr = signal('');

  ngOnInit(): void {
    this.listingService.getListingDetail(this.id()).subscribe({
      next: (data) => {
        this.listing.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });

    if (this.auth.isAuthenticated()) {
      this.listingService.getFavorites().subscribe({
        next: (favs) => this.isFavorited.set(favs.some((f) => f.id === this.id()))
      });
    }
  }

  private readonly demoGalleryFallback = [
    '/demo-photos/luxury-villa.jpg',
    '/demo-photos/furnished-house-1.jpg',
    '/demo-photos/furnished-house-2.jpg',
    '/demo-photos/apartment-2bed.jpg',
    '/demo-photos/apartment-1bed.jpg',
    '/demo-photos/compound-residence.jpg'
  ];

  galleryPhoto(item: ListingDetail, url: string, index: number): string {
    if (!item.title.startsWith('[Demo]')) {
      return this.listingService.photoUrl(url);
    }
    const t = (item.title + ' ' + item.propertyType).toLowerCase();
    if (index === 0) {
      if (t.includes('villa')) return '/demo-photos/luxury-villa.jpg';
      if (t.includes('g+2') || t.includes('compound')) return '/demo-photos/compound-residence.jpg';
      if (t.includes('penthouse')) return '/demo-photos/penthouse.jpg';
      if (t.includes('townhouse')) return '/demo-photos/townhouse.jpg';
      if (t.includes('duplex')) return '/demo-photos/duplex.jpg';
      if (t.includes('condo')) return '/demo-photos/condominium.jpg';
      if (t.includes('1br') || t.includes('studio')) return '/demo-photos/apartment-1bed.jpg';
      if (t.includes('2br')) return '/demo-photos/apartment-2bed.jpg';
    }
    return this.demoGalleryFallback[index % this.demoGalleryFallback.length];
  }

  toggleFavorite(): void {
    const id = this.id();
    this.reportErr.set('');
    if (this.isFavorited()) {
      this.listingService.removeFavorite(id).subscribe({
        next: () => this.isFavorited.set(false),
        error: (err) => this.reportErr.set(err?.error?.detail || 'Could not remove favorite.')
      });
    } else {
      this.listingService.addFavorite(id).subscribe({
        next: () => this.isFavorited.set(true),
        error: (err) => this.reportErr.set(err?.error?.detail || 'Could not save favorite.')
      });
    }
  }

  submitReport(): void {
    this.reportMsg.set('');
    this.reportErr.set('');
    this.listingService.reportListing(this.id(), { reason: Number(this.reportReason) as unknown as string, note: this.reportNote || undefined }).subscribe({
      next: () => this.reportMsg.set('Report submitted.'),
      error: (err) => this.reportErr.set(err?.error?.detail || 'Could not submit report.')
    });
  }

  submitInquiry(): void {
    this.inqMsg.set('');
    this.inqErr.set('');
    this.listingService.submitInquiry({
      listingId: this.id(),
      intendedMoveInDate: this.moveInDate,
      budgetConfirmed: this.budgetConfirmed,
      occupantsCount: this.occupantsCount,
      intendedDuration: this.intendedDuration,
      message: this.inqMessage || undefined
    }).subscribe({
      next: () => this.inqMsg.set('Inquiry sent.'),
      error: (err) => this.inqErr.set(err?.error?.detail || 'Could not send inquiry.')
    });
  }

  requestSeekerCheck(): void {
    this.reportErr.set('');
    this.reportMsg.set('');
    const returnUrl = encodeURIComponent(`${window.location.origin}/payments/verify`);
    fetch(`${this.listingService.photoUrl('/api/seeker-checks/listings/' + this.id())}?returnUrl=${returnUrl}`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${this.auth.getToken() || ''}` }
    })
      .then(async (r) => {
        const body = await r.json().catch(() => ({}));
        if (!r.ok) throw new Error(body?.detail || 'Could not start availability check.');
        if (body?.checkoutUrl) window.location.href = body.checkoutUrl;
      })
      .catch((e) => this.reportErr.set(e?.message || 'Could not start availability check.'));
  }
}
