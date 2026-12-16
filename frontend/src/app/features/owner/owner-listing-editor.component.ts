import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ReferenceItem } from '../../core/models/listing.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-listing-editor',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="ah-card editor-card">
      <h1>{{ (id() ? 'OWNER.EDIT_LISTING' : 'OWNER.NEW_LISTING') | translate }}</h1>
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      <form (ngSubmit)="submit()" class="form-stack">
        <label class="field">
          <span>{{ 'OWNER.TITLE' | translate }}</span>
          <input class="ah-input" type="text" name="title" [(ngModel)]="title" required />
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.DESCRIPTION' | translate }}</span>
          <textarea class="ah-input" name="description" [(ngModel)]="description" rows="4" required></textarea>
        </label>

        <div class="grid-3">
          <label class="field">
            <span>{{ 'LISTINGS.PURPOSE' | translate }}</span>
            <select class="ah-input" name="purpose" [(ngModel)]="purpose">
              <option value="ForRent">{{ 'LISTINGS.FOR_RENT' | translate }}</option>
              <option value="ForSale">{{ 'LISTINGS.FOR_SALE' | translate }}</option>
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
            <select class="ah-input" name="neighborhoodId" [(ngModel)]="neighborhoodId">
              @for (n of neighborhoods(); track n.id) {
                <option [ngValue]="n.id">{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
              }
            </select>
          </label>

          <label class="field">
            <span>{{ 'OWNER.PRICE_ETB' | translate }}</span>
            <input class="ah-input" type="number" min="1" name="priceEtb" [(ngModel)]="priceEtb" required />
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
            <input class="ah-input" type="number" min="0" name="bedrooms" [(ngModel)]="bedrooms" required />
          </label>

          <label class="field">
            <span>{{ 'OWNER.AVAILABLE_FROM' | translate }}</span>
            <input class="ah-input" type="date" name="availableFrom" [(ngModel)]="availableFrom" required />
          </label>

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
            <input class="ah-input" type="file" multiple accept=".jpg,.jpeg,.png,.webp" (change)="onFiles($event)" />
          </label>
        }

        <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SAVE' | translate }}</button>
      </form>
    </section>
  `,
  styles: [`
    .editor-card { max-width: 820px; margin: var(--ah-space-5) auto; }
    .form-stack { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .grid-3 { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class OwnerListingEditorComponent implements OnInit {
  readonly id = input<string>();

  protected readonly auth = inject(AuthService);
  private readonly listingService = inject(ListingService);
  private readonly ownerService = inject(OwnerService);
  private readonly router = inject(Router);

  readonly propertyTypes = signal<ReferenceItem[]>([]);
  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly err = signal('');

  title = '';
  description = '';
  purpose = 'ForRent';
  propertyTypeId = 1;
  neighborhoodId = 1;
  priceEtb = 20000;
  priceType = 'PerMonth';
  bedrooms = 1;
  availableFrom = new Date().toISOString().slice(0, 10);
  posterType = 'Owner';
  selectedFiles: File[] = [];

  ngOnInit(): void {
    this.listingService.getPropertyTypes().subscribe((d) => this.propertyTypes.set(d));
    this.listingService.getNeighborhoods().subscribe((d) => this.neighborhoods.set(d));
  }

  onFiles(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFiles = input.files ? Array.from(input.files) : [];
  }

  submit(): void {
    this.err.set('');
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
        availableFrom: this.availableFrom,
        posterType: this.posterType,
        facilityIds: []
      }).subscribe({
        next: () => this.router.navigate(['/owner/listings']),
        error: (e) => this.err.set(e?.error?.detail || 'Update failed.')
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
    formData.append('AvailableFrom', this.availableFrom);
    formData.append('PosterType', this.posterType);
    for (const file of this.selectedFiles) {
      formData.append('photos', file);
    }

    this.ownerService.createListing(formData).subscribe({
      next: () => this.router.navigate(['/owner/listings']),
      error: (e) => this.err.set(e?.error?.detail || 'Creation failed.')
    });
  }
}
