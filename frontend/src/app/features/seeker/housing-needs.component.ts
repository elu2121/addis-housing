import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ReferenceItem } from '../../core/models/listing.models';
import { FacilityPreference, HousingNeed } from '../../core/models/seeker-owner.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';
import { SeekerService } from '../../core/services/seeker.service';

@Component({
  selector: 'app-housing-needs',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <div class="hub-header">
      <h1>{{ 'PAGES.NEEDS_TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'PAGES.NEEDS_DESC' | translate }}</p>
    </div>

    <form class="ah-card form-card" (ngSubmit)="save()">
      <h2>{{ (editingId() ? 'SEEKER.EDIT_NEED' : 'SEEKER.NEW_NEED') | translate }}</h2>
      @if (msg()) { <p class="ok-msg">{{ msg() }}</p> }
      @if (err()) { <p class="err-msg">{{ err() }}</p> }

      <div class="grid-3">
        <label class="field">
          <span>{{ 'LISTINGS.PURPOSE' | translate }}</span>
          <select class="ah-input" name="purpose" [(ngModel)]="purpose">
            <option value="">{{ 'COMMON.ALL' | translate }}</option>
            <option value="ForRent">{{ 'LISTINGS.FOR_RENT' | translate }}</option>
            <option value="ForSale">{{ 'LISTINGS.FOR_SALE' | translate }}</option>
          </select>
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.MIN_BEDROOMS' | translate }}</span>
          <input class="ah-input" type="number" min="0" name="minBedrooms" [(ngModel)]="minBedrooms" />
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.MIN_PRICE' | translate }}</span>
          <input class="ah-input" type="number" min="0" name="minBudgetEtb" [(ngModel)]="minBudgetEtb" />
        </label>

        <label class="field">
          <span>{{ 'LISTINGS.MAX_PRICE' | translate }}</span>
          <input class="ah-input" type="number" min="0" name="maxBudgetEtb" [(ngModel)]="maxBudgetEtb" />
        </label>
      </div>

      <div class="group-block">
        <span class="group-label">{{ 'LISTINGS.PROPERTY_TYPE' | translate }}</span>
        <div class="chips">
          @for (pt of propertyTypes(); track pt.id) {
            <label class="chip">
              <input type="checkbox" [checked]="selectedPropertyTypes().includes(pt.id)" (change)="toggleId(selectedPropertyTypes, pt.id)" />
              <span>{{ auth.currentLang() === 'am' ? pt.nameAm : pt.nameEn }}</span>
            </label>
          }
        </div>
      </div>

      <div class="group-block">
        <span class="group-label">{{ 'LISTINGS.NEIGHBORHOOD' | translate }}</span>
        <div class="chips">
          @for (n of neighborhoods(); track n.id) {
            <label class="chip">
              <input type="checkbox" [checked]="selectedNeighborhoods().includes(n.id)" (change)="toggleId(selectedNeighborhoods, n.id)" />
              <span>{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</span>
            </label>
          }
        </div>
      </div>

      <div class="group-block">
        <span class="group-label">{{ 'LISTINGS.FACILITIES' | translate }}</span>
        <div class="chips">
          @for (f of facilities(); track f.id) {
            <div class="fac-pref">
              <label class="chip">
                <input type="checkbox" [checked]="hasFacility(f.id)" (change)="toggleFacility(f.id)" />
                <span>{{ auth.currentLang() === 'am' ? f.nameAm : f.nameEn }}</span>
              </label>
              @if (hasFacility(f.id)) {
                <button type="button" class="req-toggle" (click)="toggleRequired(f.id)">
                  {{ (isFacilityRequired(f.id) ? 'SEEKER.REQUIRED' : 'SEEKER.PREFERRED') | translate }}
                </button>
              }
            </div>
          }
        </div>
      </div>

      <div class="actions">
        <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SAVE' | translate }}</button>
        @if (editingId()) {
          <button class="ah-btn ah-btn-outline" type="button" (click)="resetForm()">{{ 'COMMON.RESET' | translate }}</button>
        }
      </div>
    </form>

    <div class="needs-list">
      @for (need of needs(); track need.id) {
        <article class="ah-card need-card">
          <div class="need-top">
            <div>
              <strong>{{ need.purpose || ('COMMON.ALL' | translate) }}</strong>
              @if (need.maxBudgetEtb) { · ≤ {{ need.maxBudgetEtb.toLocaleString() }} ETB }
              @if (need.minBedrooms != null) { · {{ need.minBedrooms }}+ {{ 'LISTINGS.BEDS' | translate }} }
            </div>
            <div class="badges">
              <span class="ah-badge" [class.active-badge]="need.isActive">
                {{ (need.isActive ? 'SEEKER.ACTIVE' : 'SEEKER.PAUSED') | translate }}
              </span>
              @if (!need.isCompleteForMatching) {
                <span class="ah-badge warn-badge">{{ 'SEEKER.INCOMPLETE' | translate }}</span>
              }
            </div>
          </div>
          <div class="need-actions">
            <button class="ah-btn ah-btn-outline" type="button" (click)="edit(need)">{{ 'COMMON.EDIT' | translate }}</button>
            <button class="ah-btn ah-btn-outline" type="button" (click)="toggleActive(need)">
              {{ (need.isActive ? 'SEEKER.PAUSE' : 'SEEKER.RESUME') | translate }}
            </button>
            <button class="ah-btn ah-btn-outline" type="button" (click)="remove(need.id)">{{ 'COMMON.DELETE' | translate }}</button>
          </div>
        </article>
      }
    </div>
  `,
  styles: [`
    .hub-header { margin: var(--ah-space-4) 0; }
    .subtitle { color: var(--ah-text-muted); margin: 0; }
    .form-card { display: flex; flex-direction: column; gap: var(--ah-space-4); margin-bottom: var(--ah-space-5); }
    .grid-3 { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .group-block { display: flex; flex-direction: column; gap: var(--ah-space-2); }
    .group-label { font-size: 0.875rem; font-weight: 600; }
    .chips { display: flex; flex-wrap: wrap; gap: var(--ah-space-2); }
    .chip { display: inline-flex; align-items: center; gap: var(--ah-space-1); padding: var(--ah-space-1) var(--ah-space-2); border: 1px solid var(--ah-border); border-radius: var(--ah-radius-sm); font-size: 0.8125rem; cursor: pointer; }
    .fac-pref { display: inline-flex; align-items: center; gap: var(--ah-space-1); }
    .req-toggle { background: var(--ah-bg); border: 1px solid var(--ah-border); color: var(--ah-text); border-radius: var(--ah-radius-sm); padding: 2px var(--ah-space-2); font-size: 0.75rem; cursor: pointer; }
    .actions, .need-actions { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .needs-list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .need-card { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .need-top { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: var(--ah-space-2); }
    .badges { display: flex; gap: var(--ah-space-2); }
    .active-badge { background: var(--ah-success-bg); color: var(--ah-success); }
    .warn-badge { background: var(--ah-warning-bg); color: var(--ah-warning); }
    .ok-msg { color: var(--ah-success); margin: 0; }
    .err-msg { color: var(--ah-error); margin: 0; }
  `]
})
export class HousingNeedsComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly listingService = inject(ListingService);
  private readonly seekerService = inject(SeekerService);

  readonly propertyTypes = signal<ReferenceItem[]>([]);
  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly facilities = signal<ReferenceItem[]>([]);
  readonly needs = signal<HousingNeed[]>([]);

  readonly selectedPropertyTypes = signal<number[]>([]);
  readonly selectedNeighborhoods = signal<number[]>([]);
  readonly selectedFacilities = signal<FacilityPreference[]>([]);
  readonly editingId = signal<string | null>(null);
  readonly msg = signal('');
  readonly err = signal('');

  purpose = '';
  minBedrooms: number | null = null;
  minBudgetEtb: number | null = null;
  maxBudgetEtb: number | null = null;

  ngOnInit(): void {
    this.listingService.getPropertyTypes().subscribe((d) => this.propertyTypes.set(d));
    this.listingService.getNeighborhoods().subscribe((d) => this.neighborhoods.set(d));
    this.listingService.getFacilities().subscribe((d) => this.facilities.set(d));
    this.loadNeeds();
  }

  loadNeeds(): void {
    this.seekerService.getMyNeeds().subscribe((d) => this.needs.set(d));
  }

  toggleId(sig: ReturnType<typeof signal<number[]>>, id: number): void {
    sig.update((list) => (list.includes(id) ? list.filter((x) => x !== id) : [...list, id]));
  }

  hasFacility(id: number): boolean {
    return this.selectedFacilities().some((f) => f.facilityId === id);
  }

  isFacilityRequired(id: number): boolean {
    return this.selectedFacilities().find((f) => f.facilityId === id)?.isRequired ?? false;
  }

  toggleFacility(id: number): void {
    this.selectedFacilities.update((list) =>
      list.some((f) => f.facilityId === id)
        ? list.filter((f) => f.facilityId !== id)
        : [...list, { facilityId: id, isRequired: true }]
    );
  }

  toggleRequired(id: number): void {
    this.selectedFacilities.update((list) =>
      list.map((f) => (f.facilityId === id ? { ...f, isRequired: !f.isRequired } : f))
    );
  }

  save(): void {
    this.msg.set('');
    this.err.set('');
    const payload = {
      purpose: this.purpose || null,
      minBedrooms: this.minBedrooms,
      minBudgetEtb: this.minBudgetEtb,
      maxBudgetEtb: this.maxBudgetEtb,
      isActive: true,
      propertyTypeIds: this.selectedPropertyTypes(),
      neighborhoodIds: this.selectedNeighborhoods(),
      facilities: this.selectedFacilities()
    };

    const id = this.editingId();
    const req$ = id ? this.seekerService.updateNeed(id, payload) : this.seekerService.createNeed(payload);
    req$.subscribe({
      next: () => {
        this.msg.set('Saved.');
        this.resetForm();
        this.loadNeeds();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Save failed.')
    });
  }

  edit(need: HousingNeed): void {
    this.editingId.set(need.id);
    this.purpose = need.purpose ?? '';
    this.minBedrooms = need.minBedrooms ?? null;
    this.minBudgetEtb = need.minBudgetEtb ?? null;
    this.maxBudgetEtb = need.maxBudgetEtb ?? null;
    this.selectedPropertyTypes.set([...need.propertyTypeIds]);
    this.selectedNeighborhoods.set([...need.neighborhoodIds]);
    this.selectedFacilities.set(need.facilities.map((f) => ({ ...f })));
  }

  toggleActive(need: HousingNeed): void {
    const req$ = need.isActive ? this.seekerService.pauseNeed(need.id) : this.seekerService.resumeNeed(need.id);
    req$.subscribe({ next: () => this.loadNeeds() });
  }

  remove(id: string): void {
    this.seekerService.deleteNeed(id).subscribe({ next: () => this.loadNeeds() });
  }

  resetForm(): void {
    this.editingId.set(null);
    this.purpose = '';
    this.minBedrooms = null;
    this.minBudgetEtb = null;
    this.maxBudgetEtb = null;
    this.selectedPropertyTypes.set([]);
    this.selectedNeighborhoods.set([]);
    this.selectedFacilities.set([]);
  }
}
