import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { ListingDetail, ReferenceItem } from '../../core/models/listing.models';
import { FeeQuote } from '../../core/models/verification-admin.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-listing-editor',
  standalone: true,
  imports: [DatePipe, FormsModule, TranslatePipe],
  template: `
    <section class="ah-card editor-card">
      <h1>{{ (id() ? 'OWNER.EDIT_LISTING' : 'OWNER.NEW_LISTING') | translate }}</h1>
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (id() && loadingListing()) {
        <div class="loading-box" role="status">{{ 'COMMON.LOADING' | translate }}</div>
      } @else if (id() && loadErr()) {
        <div class="err-msg" role="alert">
          {{ loadErr() }}
          <button class="ah-btn ah-btn-outline" type="button" style="margin-left: 12px;" (click)="retryLoad()">Retry</button>
        </div>
      } @else {
        @if (id() && listing(); as item) {
          <div class="flow-section flow-section-top">
            <div class="stepper" aria-label="Listing status stepper">
              <span class="step done">{{ 'OWNER_FLOW.STEP_SAVED' | translate }}</span>
              <span class="step" [class.done]="item.status !== 'Draft'">{{ 'OWNER_FLOW.STEP_PAYMENT' | translate }}</span>
              <span class="step" [class.done]="item.status === 'Approved'">{{ 'OWNER_FLOW.STEP_INSPECTION' | translate }}</span>
              <span class="step" [class.done]="item.status === 'Approved'">{{ 'OWNER_FLOW.STEP_REVIEW' | translate }}</span>
              <span class="step" [class.done]="item.status === 'Approved'">{{ 'OWNER_FLOW.STEP_PUBLISHED' | translate }}</span>
            </div>
            <h2>{{ 'PAYMENT.TITLE' | translate }}</h2>
            @if (flowMsg()) { <div class="ok-msg">{{ flowMsg() }}</div> }

            <div class="status-meta">
              <span class="ah-badge">{{ item.status }}</span>
              @if (item.expiresAtUtc) {
                <span>{{ 'OWNER_FLOW.EXPIRES_ON' | translate }}: <strong>{{ item.expiresAtUtc | date:'mediumDate' }}</strong></span>
              }
              @if (item.resubmitDeadlineUtc) {
                <span>{{ 'OWNER_FLOW.RESUBMIT_DEADLINE' | translate }}: <strong>{{ item.resubmitDeadlineUtc | date:'mediumDate' }}</strong></span>
              }
              @if (item.availabilityConfirmedAtUtc) {
                <span>{{ 'LISTINGS.AVAILABILITY_CONFIRMED_ON' | translate }}: <strong>{{ item.availabilityConfirmedAtUtc | date:'mediumDate' }}</strong></span>
              }
            </div>

            @if (item.rejectionReason || item.status === 'Rejected') {
              <div class="err-msg" style="margin: 10px 0; display:flex; justify-content:space-between; align-items:center; gap:12px; flex-wrap:wrap;">
                <div>
                  <strong>{{ auth.currentLang() === 'am' ? 'ውድቅ የተደረገበት ምክንያት' : 'Rejection Reason' }}:</strong>
                  {{ item.rejectionReason || '—' }}
                </div>
                <button type="button" class="ah-btn ah-btn-primary" (click)="resubmitListing(item.id)">
                  {{ auth.currentLang() === 'am' ? 'እንደገና አስገባ' : 'Resubmit' }}
                </button>
              </div>
            }

            <div class="fee-row">
              <label class="field">
                <span>{{ 'PAYMENT.PERIOD' | translate }}</span>
                <select class="ah-input" name="periodDays" [(ngModel)]="periodDays" (ngModelChange)="loadQuote()">
                  <option [ngValue]="15">15 {{ 'PAYMENT.DAYS' | translate }}</option>
                </select>
              </label>
              <label class="field">
                <span>{{ 'PAYMENT.TIER_ADDON' | translate }}</span>
                <select class="ah-input" name="selectedTier" [(ngModel)]="selectedTier" (ngModelChange)="loadQuote()">
                  <option value="Free">Free</option>
                  <option value="Featured">Featured</option>
                  <option value="Premium">Premium</option>
                </select>
              </label>
              <label style="display: inline-flex; align-items: center; gap: 6px; font-size: 0.9rem; cursor: pointer;">
                <input type="checkbox" name="isExpress" [(ngModel)]="isExpress" (ngModelChange)="loadQuote()" />
                <span>{{ 'PAYMENT.EXPRESS_LABEL' | translate }}</span>
              </label>
              @if (feeQuote(); as q) {
                <div class="quote-box">
                  <div>{{ 'PAYMENT.BASE_FEE' | translate }}: <strong>{{ q.baseAmountEtb.toLocaleString() }} {{ q.currency }}</strong></div>
                  @if (q.isBaseFeeDoubled) {
                    <div style="color: #8a5a12; font-weight: 600;">{{ 'PAYMENT.BASE_DOUBLED' | translate }}</div>
                  }
                  <div>{{ 'PAYMENT.TIER_ADDON' | translate }}: <strong>{{ q.tierAddOnAmountEtb.toLocaleString() }} {{ q.currency }}</strong></div>
                  <div>{{ 'PAYMENT.DISCOUNT' | translate }}: <strong>{{ q.discountPercent }}%</strong></div>
                  @if (q.expressAddOnAmountEtb > 0) {
                    <div>{{ 'PAYMENT.URGENT_BADGE' | translate }}: <strong>{{ q.expressAddOnAmountEtb.toLocaleString() }} {{ q.currency }}</strong></div>
                  }
                  <div>{{ 'PAYMENT.FINAL_FEE' | translate }}: <strong>{{ q.finalAmountEtb.toLocaleString() }} {{ q.currency }}</strong></div>
                </div>
              }
            </div>

            <p class="ah-muted" style="margin: 0;">{{ 'PAYMENT.TARGET_PUBLICATION' | translate }}</p>
            <div class="action-bar">
              <button class="ah-btn ah-btn-primary" type="button" (click)="pay(item.status === 'Approved')">
                {{ (item.status === 'Approved' ? 'PAYMENT.RENEW_PAY' : 'PAYMENT.PAY_CHAPA') | translate }}
              </button>
              @if (item.status === 'Approved') {
                <button class="ah-btn ah-btn-outline" type="button" (click)="confirmAvail()">
                  {{ 'OWNER_FLOW.CONFIRM_AVAILABILITY' | translate }}
                </button>
                <button class="ah-btn ah-btn-outline" type="button" (click)="markStatus('Rented')">
                  {{ 'OWNER_FLOW.MARK_RENTED' | translate }}
                </button>
                <button class="ah-btn ah-btn-outline" type="button" (click)="markStatus('Sold')">
                  {{ 'OWNER_FLOW.MARK_SOLD' | translate }}
                </button>
              }
            </div>
          </div>
        }

      <form (ngSubmit)="submit()" novalidate class="form-stack">
        <label class="field">
          <span>{{ 'OWNER.TITLE' | translate }}</span>
          <input class="ah-input" [class.is-invalid]="showError('title')" type="text" name="title" [(ngModel)]="title" (blur)="touch('title')" required />
          @if (showError('title'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.DESCRIPTION' | translate }}</span>
          <textarea class="ah-input" [class.is-invalid]="showError('description')" name="description" [(ngModel)]="description" (blur)="touch('description')" rows="4" required></textarea>
          @if (showError('description'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
        </label>

        <div class="grid-3">
          <label class="field">
            <span>{{ 'LISTINGS.PURPOSE' | translate }}</span>
            <select class="ah-input" name="purpose" [(ngModel)]="purpose" (ngModelChange)="onPurposeChange($event)">
              <option value="ForRent">{{ 'LISTINGS.FOR_RENT' | translate }}</option>
              <option value="ForSale">{{ 'LISTINGS.FOR_SALE' | translate }}</option>
              <option value="ShortTerm">{{ 'LISTINGS.SHORT_TERM' | translate }}</option>
            </select>
          </label>

          <label class="field">
            <span>{{ 'LISTINGS.PROPERTY_TYPE' | translate }}</span>
            <select class="ah-input" name="propertyTypeId" [(ngModel)]="propertyTypeId">
              @for (pt of propertyTypes(); track pt.id) {
                <option [ngValue]="pt.id">{{ auth.currentLang() === 'am' ? pt.nameAm : pt.nameEn }}</option>
              }
            </select>
          </label>

          <label class="field">
            <span>{{ 'LISTINGS.NEIGHBORHOOD' | translate }}</span>
            <select class="ah-input" [class.is-invalid]="showError('neighborhoodId')" name="neighborhoodId" [(ngModel)]="neighborhoodId" (blur)="touch('neighborhoodId')">
              <option [ngValue]="0">—</option>
              @for (n of neighborhoods(); track n.id) {
                <option [ngValue]="n.id">{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
              }
            </select>
            @if (showError('neighborhoodId'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
          </label>

          <label class="field">
            <span>{{ 'OWNER.PRICE_ETB' | translate }}</span>
            <input class="ah-input" [class.is-invalid]="showError('priceEtb')" type="text" inputmode="numeric" name="priceEtb" [ngModel]="priceInput" (input)="onPriceInput($event)" (blur)="touch('priceEtb'); runPriceCheck()" placeholder="25,000" required />
            @if (showError('priceEtb'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
            @if (priceCheckNote()) { <small style="color: #8a5a12; font-size: 0.8rem;">{{ priceCheckNote() }}</small> }
          </label>

          <label class="field">
            <span>{{ 'OWNER.PRICE_TYPE' | translate }}</span>
            <select class="ah-input" name="priceType" [(ngModel)]="priceType">
              <option value="PerMonth">PerMonth</option>
              <option value="PerWeek">PerWeek</option>
              <option value="PerDay">PerDay</option>
              <option value="TotalForSale">TotalForSale</option>
            </select>
          </label>

          <label class="field">
            <span>{{ 'LISTINGS.BEDS' | translate }}</span>
            <input class="ah-input" [class.is-invalid]="showError('bedrooms')" type="number" min="0" step="1" name="bedrooms" [(ngModel)]="bedrooms" (blur)="touch('bedrooms')" required />
            @if (showError('bedrooms'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
          </label>

          <label class="field">
            <span>{{ 'LISTINGS.BATHS' | translate }}</span>
            <input class="ah-input" [class.is-invalid]="showError('bathrooms')" type="number" min="0" max="20" step="1" name="bathrooms" [(ngModel)]="bathrooms" (blur)="touch('bathrooms')" required />
            @if (showError('bathrooms'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
          </label>

          <label class="field">
            <span>{{ 'LISTINGS.AREA_SQM' | translate }}</span>
            <input class="ah-input" [class.is-invalid]="showError('areaSqm')" type="number" min="0.01" step="0.01" name="areaSqm" [(ngModel)]="areaSqm" (blur)="touch('areaSqm')" required />
            @if (showError('areaSqm'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
          </label>

          <label class="field">
            <span>{{ 'LISTINGS.LAND_AREA_SQM' | translate }}</span>
            <input class="ah-input" [class.is-invalid]="showError('landAreaSqm')" type="number" min="0.01" step="0.01" name="landAreaSqm" [(ngModel)]="landAreaSqm" (blur)="touch('landAreaSqm')" />
            @if (showError('landAreaSqm'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
          </label>

          <label class="field">
            <span>{{ 'LISTINGS.BUILDING_AREA_SQM' | translate }}</span>
            <input class="ah-input" [class.is-invalid]="showError('buildingAreaSqm')" type="number" min="0.01" step="0.01" name="buildingAreaSqm" [(ngModel)]="buildingAreaSqm" (blur)="touch('buildingAreaSqm')" />
            @if (showError('buildingAreaSqm'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
          </label>

          <label class="field">
            <span>{{ 'OWNER.AVAILABLE_FROM' | translate }}</span>
            <input class="ah-input" type="date" name="availableFrom" [(ngModel)]="availableFrom" required />
          </label>

          @if (purpose === 'ShortTerm') {
            <label class="field">
              <span>{{ 'VALIDATION.AVAILABLE_UNTIL' | translate }}</span>
              <input class="ah-input" [class.is-invalid]="showError('availableUntil')" type="date" name="availableUntil" [(ngModel)]="availableUntil" (blur)="touch('availableUntil')" />
              @if (showError('availableUntil'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
            </label>

            <label class="field">
              <span>{{ 'VALIDATION.CAPACITY' | translate }}</span>
              <input class="ah-input" [class.is-invalid]="showError('capacity')" type="number" min="1" step="1" name="capacity" [(ngModel)]="capacity" (blur)="touch('capacity')" />
              @if (showError('capacity'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
            </label>

            <label class="field">
              <span>{{ 'VALIDATION.MIN_STAY_DAYS' | translate }}</span>
              <input class="ah-input" [class.is-invalid]="showError('minimumStayDays')" type="number" min="1" step="1" name="minimumStayDays" [(ngModel)]="minimumStayDays" (blur)="touch('minimumStayDays')" />
              @if (showError('minimumStayDays'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
            </label>
          }

          <label class="field">
            <span>{{ 'OWNER.POSTER_TYPE' | translate }}</span>
            <select class="ah-input" name="posterType" [(ngModel)]="posterType">
              <option value="Owner">Owner</option>
              <option value="Agent">Agent</option>
            </select>
          </label>
        </div>

        @if (!id()) {
          <label class="field">
            <span>{{ 'OWNER.PHOTOS' | translate }}</span>
            <input class="ah-input" [class.is-invalid]="showError('photos')" type="file" multiple accept=".jpg,.jpeg,.png,.webp" (change)="onFiles($event)" />
            @if (showError('photos'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
          </label>
        } @else {
          <div class="field">
            <span>{{ 'OWNER.PHOTOS' | translate }} ({{ existingPhotos().length }}/10)</span>
            <div class="photo-grid">
              @for (url of existingPhotos(); track url) {
                <div class="photo-tile">
                  <img [src]="listingService.photoUrl(url)" alt="Listing photo" />
                  <button class="ah-btn ah-btn-outline" type="button" [disabled]="existingPhotos().length <= 1" (click)="removePhoto(url)">
                    {{ 'COMMON.DELETE' | translate }}
                  </button>
                </div>
              }
            </div>
            <input class="ah-input" [class.is-invalid]="showError('photos')" type="file" multiple accept=".jpg,.jpeg,.png,.webp" (change)="uploadMorePhotos($event)" />
            @if (showError('photos'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
          </div>
        }

        <label class="field">
          <span>{{ 'VALIDATION.CONTACT_PHONE_LABEL' | translate }}</span>
          <input class="ah-input" [class.is-invalid]="showError('phone')" type="tel" name="contactPhone" [(ngModel)]="contactPhone" (blur)="touch('phone')" placeholder="0912345678" />
          @if (showError('phone'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
        </label>

        <div class="grid-3">
          @if (posterType !== 'Agent') {
            <label class="field">
              <span>{{ 'REGISTRY.OWNER_FULL_NAME' | translate }}</span>
              <input class="ah-input" type="text" name="ownerFullName" [(ngModel)]="ownerFullName" />
            </label>
            <label class="field">
              <span>{{ 'REGISTRY.FAKE_ID_LABEL' | translate }}</span>
              <input class="ah-input" type="text" name="ownerNationalId" [(ngModel)]="ownerNationalId" placeholder="FAKE-1000-0001" />
            </label>
          }
          <label class="field">
            <span>{{ 'REGISTRY.HOUSE_NUMBER' | translate }}</span>
            <input class="ah-input" type="text" name="houseNumber" [(ngModel)]="houseNumber" placeholder="H-101" />
          </label>
        </div>

        <div class="field">
          <label class="consent-row" [class.is-invalid]="showError('consent')">
            <input type="checkbox" name="consentAccepted" [(ngModel)]="consentAccepted" (change)="touch('consent')" />
            <span>{{ posterType === 'Agent' ? (auth.currentLang() === 'am' ? 'ይህን ቤት ለመለጠፍ የባለቤቱ ፈቃድ አለኝ' : "I have the owner's permission to post this house") : ('VALIDATION.CONSENT_LABEL' | translate) }}</span>
          </label>
          @if (showError('consent'); as e) { <small class="field-err" data-field-error>{{ e }}</small> }
        </div>

        @if (validationSummary().length > 0) {
          <div class="err-msg" role="alert">
            <ul style="margin: 0; padding-left: 1.25rem;">
              @for (item of validationSummary(); track item) {
                <li>{{ item }}</li>
              }
            </ul>
          </div>
        }

        <button class="ah-btn ah-btn-primary" type="submit" [disabled]="saving()">
          {{ (saving() ? 'COMMON.LOADING' : 'COMMON.SAVE') | translate }}
        </button>
      </form>
      }
    </section>
  `,
  styles: [`
    .editor-card { max-width: 820px; margin: var(--ah-space-5) auto; }
    .form-stack { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .grid-3 { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: var(--ah-space-3); }
    .flow-section-top { margin-top: 0; margin-bottom: var(--ah-space-5); padding-top: 0; padding-bottom: var(--ah-space-4); border-top: none; border-bottom: 1px solid var(--ah-border); }
    .loading-box { padding: var(--ah-space-5); text-align: center; color: var(--ah-text-muted); }
    .flow-section { margin-top: var(--ah-space-5); padding-top: var(--ah-space-4); border-top: 1px solid var(--ah-border); display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .stepper { display: flex; flex-wrap: wrap; gap: var(--ah-space-2); font-size: 0.8rem; }
    .step { padding: 4px 10px; border-radius: var(--ah-radius-sm); border: 1px solid var(--ah-border); color: var(--ah-text-muted); }
    .step.done { background: var(--ah-success-bg); color: var(--ah-success); border-color: var(--ah-success); font-weight: 600; }
    .status-meta { display: flex; flex-wrap: wrap; gap: var(--ah-space-3); align-items: center; font-size: 0.9rem; }
    .fee-row { display: flex; flex-wrap: wrap; gap: var(--ah-space-4); align-items: flex-end; }
    .quote-box { padding: var(--ah-space-3); border: 1px solid var(--ah-border); border-radius: var(--ah-radius-sm); font-size: 0.9rem; display: flex; gap: var(--ah-space-4); flex-wrap: wrap; }
    .action-bar { display: flex; flex-wrap: wrap; gap: var(--ah-space-2); }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .is-invalid { border-color: var(--ah-error) !important; outline: 1px solid var(--ah-error); }
    .field-err { color: var(--ah-error); font-size: 0.8rem; font-weight: 400; }
    .consent-row { display: inline-flex; align-items: center; gap: 8px; cursor: pointer; padding: 4px 6px; border-radius: var(--ah-radius-sm); border: 1px solid transparent; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    .photo-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(140px, 1fr)); gap: var(--ah-space-2); margin: var(--ah-space-2) 0; }
    .photo-tile { display: flex; flex-direction: column; gap: var(--ah-space-1); }
    .photo-tile img { width: 100%; height: 100px; object-fit: cover; border-radius: var(--ah-radius-sm); }
  `]
})
export class OwnerListingEditorComponent implements OnInit {
  readonly id = input<string>();

  protected readonly auth = inject(AuthService);
  protected readonly listingService = inject(ListingService);
  private readonly ownerService = inject(OwnerService);
  private readonly router = inject(Router);
  private readonly translate = inject(TranslateService);
  private readonly http = inject(HttpClient);
  readonly priceCheckNote = signal('');

  runPriceCheck(): void {
    const raw = Number(this.priceInput.replace(/,/g, '').trim());
    if (!raw || raw <= 0) {
      this.priceCheckNote.set('');
      return;
    }
    const listingId = this.id();
    const req$ = listingId
      ? this.http.get<{ comparisonStatus: string; warnings: string[] }>(`${API_CONFIG.baseUrl}/api/listings/${listingId}/price-check?proposedPrice=${raw}`)
      : this.http.post<{ comparisonStatus: string; warnings: string[] }>(`${API_CONFIG.baseUrl}/api/listings/price-check`, {
          purpose: this.purpose,
          priceType: this.priceType,
          neighborhoodId: this.neighborhoodId,
          propertyTypeId: this.propertyTypeId,
          bedrooms: this.bedrooms,
          proposedPrice: raw
        });
    req$.subscribe({
      next: (res) => {
        if (res.warnings?.length) this.priceCheckNote.set(res.warnings.join(' '));
        else if (res.comparisonStatus === 'Not enough data') this.priceCheckNote.set(this.translate.instant('ANALYTICS.NOT_ENOUGH'));
        else this.priceCheckNote.set('');
      },
      error: () => this.priceCheckNote.set('')
    });
  }

  readonly propertyTypes = signal<ReferenceItem[]>([]);
  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly existingPhotos = signal<string[]>([]);
  readonly listing = signal<ListingDetail | null>(null);
  readonly feeQuote = signal<FeeQuote | null>(null);
  readonly loadingListing = signal(false);
  readonly loadErr = signal('');
  readonly flowMsg = signal('');
  readonly err = signal('');
  readonly saving = signal(false);
  readonly validationSummary = signal<string[]>([]);
  private lastLoadedId: string | null = null;

  constructor() {
    effect(() => {
      const listingId = this.id() ?? null;
      if (listingId && listingId !== this.lastLoadedId) {
        this.loadListing(listingId);
      }
      if (!listingId) {
        this.lastLoadedId = null;
        this.loadErr.set('');
        this.loadingListing.set(false);
      }
    });
  }

  periodDays = 15;
  selectedTier: 'Free' | 'Featured' | 'Premium' = 'Free';
  isExpress = false;

  title = '';
  description = '';
  purpose = 'ForRent';
  propertyTypeId = 1;
  neighborhoodId = 1;
  priceEtb = 0;
  priceInput = '';
  priceType = 'PerMonth';
  bedrooms = 1;
  bathrooms = 1;
  areaSqm = 80;
  landAreaSqm: number | null = null;
  buildingAreaSqm: number | null = null;
  availableFrom = new Date().toISOString().slice(0, 10);
  availableUntil = '';
  capacity: number | null = null;
  minimumStayDays: number | null = null;
  posterType = 'Owner';
  contactPhone = '';
  ownerFullName = '';
  ownerNationalId = '';
  houseNumber = '';
  consentAccepted = false;
  selectedFiles: File[] = [];

  onPurposeChange(p: string): void {
    if (p === 'ShortTerm') this.priceType = 'PerDay';
    else if (p === 'ForSale') this.priceType = 'TotalForSale';
    else if (this.priceType === 'TotalForSale' || this.priceType === 'PerDay') this.priceType = 'PerMonth';
  }

  private readonly touched = signal<Record<string, boolean>>({});
  private readonly submitted = signal(false);

  touch(field: string): void {
    this.touched.update((t) => ({ ...t, [field]: true }));
  }

  formatPriceWithCommas(raw: string | number): string {
    const cleaned = String(raw).replace(/,/g, '').replace(/[^0-9.]/g, '');
    if (!cleaned) return '';
    const dotIndex = cleaned.indexOf('.');
    const intPart = dotIndex >= 0 ? cleaned.slice(0, dotIndex) : cleaned;
    const decPart = dotIndex >= 0 ? cleaned.slice(dotIndex + 1).replace(/\./g, '') : null;
    const formattedInt = intPart.replace(/\B(?=(\d{3})+(?!\d))/g, ',');
    return decPart !== null ? `${formattedInt}.${decPart}` : formattedInt;
  }

  onPriceInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const prevValue = input.value;
    const cursorPos = input.selectionStart ?? prevValue.length;
    const digitsBeforeCursor = prevValue.slice(0, cursorPos).replace(/[^0-9.]/g, '').length;

    const formatted = this.formatPriceWithCommas(prevValue);
    this.priceInput = formatted;
    input.value = formatted;

    // Restore cursor after the same number of digits/decimals
    let newPos = 0;
    let seen = 0;
    while (newPos < formatted.length && seen < digitsBeforeCursor) {
      if (/[0-9.]/.test(formatted[newPos])) seen++;
      newPos++;
    }
    input.setSelectionRange(newPos, newPos);
  }

  private fieldError(field: string): string {
    switch (field) {
      case 'title':
        return this.title.trim() ? '' : this.translate.instant('VALIDATION.TITLE_REQUIRED');
      case 'description':
        return this.description.trim() ? '' : this.translate.instant('VALIDATION.DESCRIPTION_REQUIRED');
      case 'neighborhoodId':
        return this.neighborhoodId && this.neighborhoodId > 0 ? '' : this.translate.instant('VALIDATION.NEIGHBORHOOD_REQUIRED');
      case 'priceEtb': {
        const raw = this.priceInput.replace(/,/g, '').trim();
        if (!/^\d+(\.\d+)?$/.test(raw)) {
          return this.translate.instant('VALIDATION.PRICE_NUMERIC');
        }
        const num = Number(raw);
        const min = this.purpose === 'ForSale' ? 3000000 : (this.purpose === 'ShortTerm' ? 500 : 3000);
        if (num < min) {
          return this.translate.instant('VALIDATION.PRICE_MIN', { min: min.toLocaleString() });
        }
        return '';
      }
      case 'areaSqm':
        return Number(this.areaSqm) > 0 ? '' : this.translate.instant('VALIDATION.AREA_POSITIVE');
      case 'landAreaSqm':
        return this.landAreaSqm == null || Number(this.landAreaSqm) > 0 ? '' : this.translate.instant('VALIDATION.AREA_POSITIVE');
      case 'buildingAreaSqm':
        return this.buildingAreaSqm == null || Number(this.buildingAreaSqm) > 0 ? '' : this.translate.instant('VALIDATION.AREA_POSITIVE');
      case 'bedrooms':
        return Number.isInteger(Number(this.bedrooms)) && Number(this.bedrooms) >= 0 ? '' : this.translate.instant('VALIDATION.WHOLE_NUMBER_MIN_0');
      case 'bathrooms':
        return Number.isInteger(Number(this.bathrooms)) && Number(this.bathrooms) >= 0 && Number(this.bathrooms) <= 20 ? '' : this.translate.instant('VALIDATION.WHOLE_NUMBER_MIN_0');
      case 'photos': {
        const count = this.id() ? this.existingPhotos().length : this.selectedFiles.length;
        return count >= 1 && count <= 10 ? '' : this.translate.instant('VALIDATION.PHOTOS_RANGE');
      }
      case 'phone': {
        const p = this.contactPhone.trim();
        return /^(\+251|0)[79]\d{8}$/.test(p) ? '' : this.translate.instant('VALIDATION.PHONE_INVALID');
      }
      case 'availableUntil':
        return !this.availableUntil || this.availableUntil >= this.availableFrom ? '' : this.translate.instant('VALIDATION.AVAILABLE_UNTIL_AFTER_FROM');
      case 'capacity':
        return this.capacity == null || (Number.isInteger(Number(this.capacity)) && Number(this.capacity) >= 1) ? '' : this.translate.instant('VALIDATION.CAPACITY_POSITIVE');
      case 'minimumStayDays':
        return this.minimumStayDays == null || (Number.isInteger(Number(this.minimumStayDays)) && Number(this.minimumStayDays) >= 1) ? '' : this.translate.instant('VALIDATION.MIN_STAY_POSITIVE');
      case 'consent':
        return this.consentAccepted ? '' : this.translate.instant('VALIDATION.CONSENT_REQUIRED');
      default:
        return '';
    }
  }

  showError(field: string): string {
    if (!this.submitted() && !this.touched()[field]) return '';
    return this.fieldError(field);
  }

  private validateAll(): string[] {
    const fields = ['title', 'description', 'neighborhoodId', 'priceEtb', 'bedrooms', 'bathrooms', 'areaSqm', 'landAreaSqm', 'buildingAreaSqm', 'photos', 'phone', 'availableUntil', 'capacity', 'minimumStayDays', 'consent'];
    return fields.map((f) => this.fieldError(f)).filter((e) => e.length > 0);
  }

  ngOnInit(): void {
    this.listingService.getPropertyTypes().subscribe((d) => this.propertyTypes.set(d));
    this.listingService.getNeighborhoods().subscribe((d) => this.neighborhoods.set(d));
  }

  retryLoad(): void {
    const listingId = this.id();
    if (listingId) {
      this.lastLoadedId = null;
      this.loadListing(listingId);
    }
  }

  loadListing(listingId: string): void {
    this.lastLoadedId = listingId;
    this.loadingListing.set(true);
    this.loadErr.set('');
    this.ownerService.getListing(listingId).subscribe({
      next: (d) => {
        this.loadingListing.set(false);
        this.listing.set(d);
        this.existingPhotos.set(d.photoUrls ?? []);
        this.title = d.title;
        this.description = d.description;
        this.purpose = d.purpose;
        this.priceEtb = d.priceEtb;
        this.priceInput = this.formatPriceWithCommas(d.priceEtb);
        this.priceType = d.priceType;
        this.bedrooms = d.bedrooms;
        this.bathrooms = d.bathrooms ?? 1;
        this.areaSqm = d.areaSqm ?? 80;
        this.landAreaSqm = d.landAreaSqm ?? null;
        this.buildingAreaSqm = d.buildingAreaSqm ?? null;
        this.availableFrom = d.availableFrom;
        this.availableUntil = d.availableUntil ?? '';
        this.capacity = d.capacity ?? null;
        this.minimumStayDays = d.minimumStayDays ?? null;
        this.posterType = d.posterType;
      },
      error: (e) => {
        this.loadingListing.set(false);
        this.listing.set(null);
        this.loadErr.set(e?.error?.detail || 'Could not load listing details. Please try again.');
      }
    });
    this.loadQuote();
  }

  resubmitListing(id: string): void {
    this.err.set('');
    this.flowMsg.set('');
    this.http.post<ListingDetail>(`${API_CONFIG.baseUrl}/api/listings/${id}/resubmit`, {}).subscribe({
      next: (updated) => {
        this.listing.set(updated);
        this.flowMsg.set(
          this.auth.currentLang() === 'am'
            ? 'ማስታወቂያው እንደገና ገብቷል እና ለአስተዳዳሪው ተመልሷል።'
            : 'Listing resubmitted and returned to Admin for review.'
        );
      },
      error: (e: any) => this.err.set(e?.error?.detail || 'Could not resubmit listing.')
    });
  }

  loadQuote(): void {
    const listingId = this.id();
    if (!listingId) return;
    this.ownerService.getFeeQuote(listingId, this.periodDays, this.selectedTier, this.isExpress).subscribe({
      next: (q) => this.feeQuote.set(q),
      error: () => this.feeQuote.set(null)
    });
  }

  pay(isRenewal: boolean): void {
    const listingId = this.id();
    if (!listingId) return;
    this.err.set('');
    this.flowMsg.set('');
    const returnUrl = `${window.location.origin}/payments/verify`;
    this.ownerService.initializePayment(listingId, this.periodDays, isRenewal, returnUrl, this.selectedTier, this.isExpress).subscribe({
      next: (res) => {
        if (res.checkoutUrl) {
          window.location.href = res.checkoutUrl;
        } else {
          this.flowMsg.set(`Payment initialized: ${res.txRef}`);
        }
      },
      error: (e) => this.err.set(e?.error?.detail || 'Payment initialization failed.')
    });
  }

  confirmAvail(): void {
    const listingId = this.id();
    if (!listingId) return;
    this.err.set('');
    this.flowMsg.set('');
    this.ownerService.confirmAvailability(listingId).subscribe({
      next: (d) => {
        this.listing.set(d);
        this.flowMsg.set('Availability confirmed.');
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not confirm availability.')
    });
  }

  markStatus(status: 'Rented' | 'Sold'): void {
    const listingId = this.id();
    if (!listingId) return;
    this.err.set('');
    this.flowMsg.set('');
    this.ownerService.setStatus(listingId, status).subscribe({
      next: (d) => {
        this.listing.set(d);
        this.flowMsg.set(`Marked as ${status}.`);
      },
      error: (e) => this.err.set(e?.error?.detail || `Could not mark as ${status}.`)
    });
  }

  uploadMorePhotos(event: Event): void {
    const listingId = this.id();
    const input = event.target as HTMLInputElement;
    const files = input.files ? Array.from(input.files) : [];
    if (!listingId || files.length === 0) return;
    this.err.set('');
    this.ownerService.addPhotos(listingId, files).subscribe({
      next: (d) => {
        this.existingPhotos.set(d.photoUrls ?? []);
        input.value = '';
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not upload photos.')
    });
  }

  removePhoto(url: string): void {
    const listingId = this.id();
    const photoId = url.split('/').pop();
    if (!listingId || !photoId) return;
    this.err.set('');
    this.ownerService.deletePhoto(listingId, photoId).subscribe({
      next: (d) => this.existingPhotos.set(d.photoUrls ?? []),
      error: (e) => this.err.set(e?.error?.detail || 'Could not remove photo.')
    });
  }

  onFiles(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFiles = input.files ? Array.from(input.files) : [];
    this.touch('photos');
  }

  submit(): void {
    if (this.saving()) return;
    this.err.set('');
    this.submitted.set(true);
    const errors = this.validateAll();
    this.validationSummary.set(errors);
    if (errors.length > 0) {
      setTimeout(() => {
        const el = document.querySelector('.is-invalid, [data-field-error]');
        el?.scrollIntoView({ behavior: 'smooth', block: 'center' });
        if (el instanceof HTMLElement && 'focus' in el) el.focus();
      });
      return;
    }
    this.priceEtb = Number(this.priceInput.replace(/,/g, '').trim());
    this.saving.set(true);
    const listingId = this.id();

    if (listingId) {
      this.ownerService.updateListing(listingId, {
        title: this.title,
        description: this.description,
        purpose: this.purpose,
        propertyTypeId: this.propertyTypeId,
        neighborhoodId: this.neighborhoodId,
        priceEtb: this.priceEtb,
        priceType: this.priceType,
        bedrooms: this.bedrooms,
        bathrooms: this.bathrooms,
        areaSqm: this.areaSqm,
        landAreaSqm: this.landAreaSqm ?? null,
        buildingAreaSqm: this.buildingAreaSqm ?? null,
        availableFrom: this.availableFrom,
        availableUntil: this.availableUntil || null,
        capacity: this.capacity ?? null,
        minimumStayDays: this.minimumStayDays ?? null,
        posterType: this.posterType,
        ownerFullName: this.ownerFullName || null,
        ownerNationalId: this.ownerNationalId || null,
        houseNumber: this.houseNumber || null,
        ownerConsentAccepted: this.consentAccepted,
        facilityIds: []
      }).subscribe({
        next: (updated) => {
          this.saving.set(false);
          this.listing.set(updated);
          this.flowMsg.set('Listing saved.');
        },
        error: (e) => {
          this.saving.set(false);
          this.err.set(e?.error?.detail || 'Update failed.');
        }
      });
      return;
    }

    const formData = new FormData();
    formData.append('Title', this.title);
    formData.append('Description', this.description);
    formData.append('Purpose', this.purpose);
    formData.append('PropertyTypeId', String(this.propertyTypeId));
    formData.append('NeighborhoodId', String(this.neighborhoodId));
    formData.append('PriceEtb', String(this.priceEtb));
    formData.append('PriceType', this.priceType);
    formData.append('Bedrooms', String(this.bedrooms));
    formData.append('Bathrooms', String(this.bathrooms));
    formData.append('AreaSqm', String(this.areaSqm));
    if (this.landAreaSqm != null) formData.append('LandAreaSqm', String(this.landAreaSqm));
    if (this.buildingAreaSqm != null) formData.append('BuildingAreaSqm', String(this.buildingAreaSqm));
    formData.append('AvailableFrom', this.availableFrom);
    if (this.availableUntil) formData.append('AvailableUntil', this.availableUntil);
    if (this.capacity != null) formData.append('Capacity', String(this.capacity));
    if (this.minimumStayDays != null) formData.append('MinimumStayDays', String(this.minimumStayDays));
    formData.append('PosterType', this.posterType);
    if (this.ownerFullName) formData.append('OwnerFullName', this.ownerFullName);
    if (this.ownerNationalId) formData.append('OwnerNationalId', this.ownerNationalId);
    if (this.houseNumber) formData.append('HouseNumber', this.houseNumber);
    formData.append('OwnerConsentAccepted', String(this.consentAccepted));
    for (const file of this.selectedFiles) {
      formData.append('photos', file);
    }

    this.ownerService.createListing(formData).subscribe({
      next: (created) => {
        this.saving.set(false);
        this.router.navigate(['/owner/listings', created.id, 'pay']);
      },
      error: (e) => {
        this.saving.set(false);
        this.err.set(e?.error?.detail || 'Creation failed.');
      }
    });
  }
}
