import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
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
          @if (item.latitude != null && item.longitude != null) {
            <div class="ah-card side-card">
              <button class="ah-btn ah-btn-outline" type="button" (click)="loadNearby(item)" [disabled]="nearbyLoading()">
                {{ (nearbyLoading() ? 'COMMON.LOADING' : 'NEARBY.SHOW') | translate }}
              </button>
              @if (nearbyErr()) { <p class="err-msg" style="margin-top: 8px;">{{ nearbyErr() }}</p> }
              @if (nearbyData(); as nb) {
                @if (nb.schools.length === 0 && nb.health.length === 0 && nb.transport.length === 0) {
                  <p class="meta" style="margin-top: 8px;">{{ 'NEARBY.EMPTY' | translate }}</p>
                } @else {
                  @if (nb.schools.length) {
                    <p style="margin: 8px 0 2px; font-weight: 600;">{{ 'NEARBY.SCHOOLS' | translate }}</p>
                    <ul style="margin: 0; padding-left: 1.1rem; font-size: 0.85rem;">@for (n of nb.schools; track n) { <li>{{ n }}</li> }</ul>
                  }
                  @if (nb.health.length) {
                    <p style="margin: 8px 0 2px; font-weight: 600;">{{ 'NEARBY.HEALTH' | translate }}</p>
                    <ul style="margin: 0; padding-left: 1.1rem; font-size: 0.85rem;">@for (n of nb.health; track n) { <li>{{ n }}</li> }</ul>
                  }
                  @if (nb.transport.length) {
                    <p style="margin: 8px 0 2px; font-weight: 600;">{{ 'NEARBY.TRANSPORT' | translate }}</p>
                    <ul style="margin: 0; padding-left: 1.1rem; font-size: 0.85rem;">@for (n of nb.transport; track n) { <li>{{ n }}</li> }</ul>
                  }
                }
                <p class="meta" style="margin-top: 8px; font-size: 0.75rem;">{{ 'NEARBY.ATTRIBUTION' | translate }}</p>
              }
            </div>
          }

          @if (isShortTerm(item)) {
            <div class="ah-card side-card">
              <h3>{{ 'STAY.REQUEST_TITLE' | translate }}</h3>
              @if (!auth.isAuthenticated()) {
                <p class="meta">{{ 'STAY.LOGIN_PROMPT' | translate }}</p>
                <a class="ah-btn ah-btn-primary" routerLink="/login">{{ 'NAV.LOGIN' | translate }}</a>
              } @else {
                @if (stayMsg()) {
                  <p class="ok-msg">{{ stayMsg() }} <a routerLink="/seeker/stay-requests">{{ 'STAY.MY_REQUESTS' | translate }}</a></p>
                }
                @if (stayErr()) { <p class="err-msg">{{ stayErr() }}</p> }
                <form (ngSubmit)="submitStayRequest()" novalidate style="display: flex; flex-direction: column; gap: var(--ah-space-2);">
                  <label class="field">
                    <span>{{ 'SHORT_TERM.CHECK_IN' | translate }}</span>
                    <input class="ah-input" type="date" name="stayCheckIn" [(ngModel)]="stayCheckIn" required />
                  </label>
                  <label class="field">
                    <span>{{ 'SHORT_TERM.CHECK_OUT' | translate }}</span>
                    <input class="ah-input" type="date" name="stayCheckOut" [(ngModel)]="stayCheckOut" required />
                  </label>
                  <label class="field">
                    <span>{{ 'SHORT_TERM.PEOPLE' | translate }}</span>
                    <input class="ah-input" type="number" min="1" name="stayPeople" [(ngModel)]="stayPeople" required />
                  </label>
                  <textarea class="ah-input" name="stayMessage" [(ngModel)]="stayMessage" rows="2" placeholder="Optional message"></textarea>
                  <button class="ah-btn ah-btn-primary" type="submit" [disabled]="staySending()">
                    {{ (staySending() ? 'COMMON.LOADING' : 'STAY.SUBMIT') | translate }}
                  </button>
                </form>
              }
            </div>
          }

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
                <a class="ah-btn ah-btn-primary" href="#ask-request-form" (click)="scrollToAskRequest($event)">
                  {{ 'INQUIRY.TITLE' | translate }}
                </a>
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
              <select class="ah-input" name="reportReason" [(ngModel)]="reportReason" required>
                <option [ngValue]="6">{{ auth.currentLang() === 'am' ? 'ሐሰተኛ ወይም አሳሳች ማስታወቂያ' : 'Fake or misleading listing' }}</option>
                <option [ngValue]="7">{{ auth.currentLang() === 'am' ? 'ቤቱ የለም / አይገኝም' : 'Property does not exist' }}</option>
                <option [ngValue]="2">{{ auth.currentLang() === 'am' ? 'ሐሰተኛ ወይም የተሳሳቱ ፎቶዎች' : 'Incorrect photos' }}</option>
                <option [ngValue]="1">{{ auth.currentLang() === 'am' ? 'አጠራጣሪ ዋጋ ወይም መረጃ' : 'Incorrect price or property information' }}</option>
                <option [ngValue]="4">{{ auth.currentLang() === 'am' ? 'አጠራጣሪ ባለቤት ወይም ደላላ' : 'Suspicious owner or agent' }}</option>
                <option [ngValue]="3">{{ auth.currentLang() === 'am' ? 'ቤቱ አስቀድሞ ተከራይቷል ወይም ተሽጧል' : 'Property is already rented or sold' }}</option>
                <option [ngValue]="5">{{ auth.currentLang() === 'am' ? 'ሌላ' : 'Other' }}</option>
              </select>
              <textarea class="ah-input" name="reportNote" [(ngModel)]="reportNote" rows="2" required [placeholder]="auth.currentLang() === 'am' ? 'ተጨማሪ ማብራሪያ (ግዴታ)' : 'Additional explanation (required)'"></textarea>
              <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SUBMIT' | translate }}</button>
            </form>
          }

          @if (isShortTerm(item)) {
            <div class="ah-card side-card">
              <h3>{{ 'STAY.REQUEST_TITLE' | translate }}</h3>
              @if (!auth.isAuthenticated()) {
                <p class="meta">{{ 'STAY.LOGIN_PROMPT' | translate }}</p>
                <a class="ah-btn ah-btn-primary" routerLink="/login">{{ 'NAV.LOGIN' | translate }}</a>
              } @else {
                @if (stayMsg()) {
                  <p class="ok-msg">{{ stayMsg() }} <a routerLink="/seeker/stay-requests">{{ 'STAY.MY_REQUESTS' | translate }}</a></p>
                }
                @if (stayErr()) { <p class="err-msg">{{ stayErr() }}</p> }
                <form (ngSubmit)="submitStayRequest()" novalidate style="display: flex; flex-direction: column; gap: var(--ah-space-2);">
                  <label class="field">
                    <span>{{ 'SHORT_TERM.CHECK_IN' | translate }}</span>
                    <input class="ah-input" type="date" name="stayCheckIn" [(ngModel)]="stayCheckIn" required />
                  </label>
                  <label class="field">
                    <span>{{ 'SHORT_TERM.CHECK_OUT' | translate }}</span>
                    <input class="ah-input" type="date" name="stayCheckOut" [(ngModel)]="stayCheckOut" required />
                  </label>
                  <label class="field">
                    <span>{{ 'SHORT_TERM.PEOPLE' | translate }}</span>
                    <input class="ah-input" type="number" min="1" name="stayPeople" [(ngModel)]="stayPeople" required />
                  </label>
                  <textarea class="ah-input" name="stayMessage" [(ngModel)]="stayMessage" rows="2" placeholder="Optional message"></textarea>
                  <button class="ah-btn ah-btn-primary" type="submit" [disabled]="staySending()">
                    {{ (staySending() ? 'COMMON.LOADING' : 'STAY.SUBMIT') | translate }}
                  </button>
                </form>
              }
            </div>
          }

          @if (auth.isSeeker()) {
            <form id="ask-request-form" class="ah-card side-card" (ngSubmit)="submitInquiry()">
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
  private readonly router = inject(Router);
  protected readonly listingService = inject(ListingService);
  private readonly http = inject(HttpClient);
  private readonly translate = inject(TranslateService);

  stayCheckIn = '';
  stayCheckOut = '';
  stayPeople = 1;
  stayMessage = '';
  readonly staySending = signal(false);
  readonly stayMsg = signal('');
  readonly stayErr = signal('');

  readonly nearbyLoading = signal(false);
  readonly nearbyErr = signal('');
  readonly nearbyData = signal<{ schools: string[]; health: string[]; transport: string[] } | null>(null);
  private readonly nearbyCache = new Map<string, { schools: string[]; health: string[]; transport: string[] }>();

  loadNearby(item: ListingDetail): void {
    const cached = this.nearbyCache.get(item.id);
    if (cached) {
      this.nearbyData.set(cached);
      return;
    }
    if (item.latitude == null || item.longitude == null) return;
    this.nearbyLoading.set(true);
    this.nearbyErr.set('');
    const q = `[out:json][timeout:10];(node(around:1000,${item.latitude},${item.longitude})[amenity=school];node(around:1000,${item.latitude},${item.longitude})[amenity~"hospital|clinic|doctors"];node(around:1000,${item.latitude},${item.longitude})[highway=bus_stop];);out 30;`;
    this.http.get<{ elements?: Array<{ tags?: Record<string, string> }> }>(`https://overpass-api.de/api/interpreter?data=${encodeURIComponent(q)}`).subscribe({
      next: (res) => {
        const schools: string[] = [];
        const health: string[] = [];
        const transport: string[] = [];
        for (const el of res.elements ?? []) {
          const name = el.tags?.['name'];
          if (!name) continue;
          const amenity = el.tags?.['amenity'] ?? '';
          if (amenity === 'school') schools.push(name);
          else if (['hospital', 'clinic', 'doctors'].includes(amenity)) health.push(name);
          else transport.push(name);
        }
        const parsed = { schools: [...new Set(schools)], health: [...new Set(health)], transport: [...new Set(transport)] };
        this.nearbyCache.set(item.id, parsed);
        this.nearbyData.set(parsed);
        this.nearbyLoading.set(false);
      },
      error: () => {
        this.nearbyLoading.set(false);
        this.nearbyErr.set(this.translate.instant('NEARBY.ERROR'));
      }
    });
  }

  isShortTerm(item: ListingDetail): boolean {
    return item.status === 'Approved' && (item.priceType === 'PerDay' || item.priceType === 'PerWeek' || !!item.isDorm);
  }

  submitStayRequest(): void {
    if (this.staySending()) return;
    this.stayMsg.set('');
    this.stayErr.set('');
    if (!this.stayCheckIn || !this.stayCheckOut || this.stayCheckOut <= this.stayCheckIn) {
      this.stayErr.set(this.translate.instant('STAY.INVALID_DATES'));
      return;
    }
    if (!this.stayPeople || this.stayPeople < 1) {
      this.stayErr.set(this.translate.instant('STAY.PEOPLE_MIN'));
      return;
    }
    this.staySending.set(true);
    this.http.post(`${API_CONFIG.baseUrl}/api/stay-requests`, {
      listingId: this.id(),
      checkIn: this.stayCheckIn,
      checkOut: this.stayCheckOut,
      people: this.stayPeople,
      message: this.stayMessage.trim() || null
    }).subscribe({
      next: () => {
        this.staySending.set(false);
        this.stayMessage = '';
        this.stayMsg.set(this.translate.instant('STAY.SENT'));
      },
      error: (err) => {
        this.staySending.set(false);
        this.stayErr.set(err?.error?.detail || this.translate.instant('STAY.INVALID_DATES'));
      }
    });
  }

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

  scrollToAskRequest(event: Event): void {
    event.preventDefault();
    document.getElementById('ask-request-form')?.scrollIntoView({ behavior: 'smooth', block: 'center' });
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
        next: () => {
          this.isFavorited.set(true);
          this.router.navigate(['/seeker/favorites']);
        },
        error: (err) => this.reportErr.set(err?.error?.detail || 'Could not save favorite.')
      });
    }
  }

  submitReport(): void {
    this.reportMsg.set('');
    this.reportErr.set('');
    if (!this.reportNote.trim()) {
      this.reportErr.set(this.auth.currentLang() === 'am' ? 'እባክዎ ተጨማሪ ማብራሪያ ያስገቡ።' : 'Please enter an explanation for your report.');
      return;
    }
    this.listingService.reportListing(this.id(), { reason: Number(this.reportReason) as unknown as string, note: this.reportNote.trim() }).subscribe({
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
