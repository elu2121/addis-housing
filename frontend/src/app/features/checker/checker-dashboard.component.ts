import { HttpClient } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { CheckerService } from '../../core/services/checker.service';
import { CheckerAssignment } from '../../core/models/verification-admin.models';

interface CheckerListingDetail {
  id: string;
  title: string;
  description: string;
  bedrooms: number;
  bathrooms: number;
  areaSqm: number;
  neighborhoodId: number;
  neighborhoodName: string;
  priceEtb: number;
  status: string;
  posterType: string;
  photos: Array<{ id: string; url: string }>;
}

@Component({
  selector: 'app-checker-dashboard',
  standalone: true,
  imports: [DatePipe, FormsModule, TranslatePipe],
  template: `
    <section class="ah-container checker-page">
      <h1 style="margin: 0 0 var(--ah-space-1);">{{ 'CHECKER.TITLE' | translate }}</h1>
      <p style="margin: 0 0 var(--ah-space-5); color: var(--ah-text-muted);">{{ 'CHECKER.SUBTITLE' | translate }}</p>

      <div class="stats-grid">
        <button type="button" class="ah-card stat-card" [class.active-card]="cardFilter() === 'assigned'" (click)="setCardFilter('assigned')">
          <span class="stat-label">{{ 'CHECKER.STAT_ASSIGNED' | translate }}</span>
          <strong class="stat-val">{{ assignedCount() }}</strong>
        </button>
        <button type="button" class="ah-card stat-card" [class.active-card]="cardFilter() === 'express'" (click)="setCardFilter('express')">
          <span class="stat-label">{{ 'CHECKER.STAT_EXPRESS' | translate }}</span>
          <strong class="stat-val">{{ expressCount() }}</strong>
        </button>
        <button type="button" class="ah-card stat-card" [class.active-card]="cardFilter() === 'completed'" (click)="setCardFilter('completed')">
          <span class="stat-label">{{ 'CHECKER.STAT_COMPLETED' | translate }}</span>
          <strong class="stat-val">{{ completedCount() }}</strong>
        </button>
        <button type="button" class="ah-card stat-card" [class.active-card]="cardFilter() === 'rejected'" (click)="setCardFilter('rejected')">
          <span class="stat-label">{{ 'CHECKER.STAT_REJECTED' | translate }}</span>
          <strong class="stat-val">{{ rejectedCount() }}</strong>
        </button>
      </div>

      <div class="toolbar">
        <div class="tabs">
          <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'active' && !cardFilter()" [class.ah-btn-outline]="tab() !== 'active' || !!cardFilter()" (click)="setTab('active')">{{ 'CHECKER.TAB_ACTIVE' | translate }}</button>
          <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'completed' && !cardFilter()" [class.ah-btn-outline]="tab() !== 'completed' || !!cardFilter()" (click)="setTab('completed')">{{ 'CHECKER.TAB_COMPLETED' | translate }}</button>
          <button type="button" class="ah-btn" [class.ah-btn-primary]="tab() === 'history' && !cardFilter()" [class.ah-btn-outline]="tab() !== 'history' || !!cardFilter()" (click)="setTab('history')">{{ 'CHECKER.TAB_HISTORY' | translate }}</button>
          @if (cardFilter()) {
            <button type="button" class="ah-btn ah-btn-outline" (click)="cardFilter.set(null)">{{ 'CHECKER.SHOW_ALL' | translate }}</button>
          }
        </div>
        <input class="ah-input search-input" type="text" [(ngModel)]="searchTerm" [placeholder]="'CHECKER.SEARCH_PLACEHOLDER' | translate" />
      </div>

      @if (message()) {
        <div class="ok-msg">{{ message() }}</div>
      }
      @if (error()) {
        <div class="err-msg">{{ error() }}</div>
      }

      @if (loading()) {
        <p style="color: var(--ah-text-muted);">{{ 'COMMON.LOADING' | translate }}</p>
      } @else if (!error() && filteredAssignments().length === 0) {
        <div class="ah-card empty-state">
          <p style="margin: 0; color: var(--ah-text-muted);">{{ emptyKey() | translate }}</p>
        </div>
      } @else if (!error()) {
        <div style="display: grid; gap: var(--ah-space-4);">
          @for (item of filteredAssignments(); track item.inspectionId) {
            <div class="ah-card" style="padding: var(--ah-space-5);">
              <div style="display: flex; justify-content: space-between; gap: var(--ah-space-4); flex-wrap: wrap;">
                <div>
                  <div style="display: flex; gap: 8px; align-items: center; flex-wrap: wrap;">
                    <h2 style="margin: 0;">{{ item.listingTitle }}</h2>
                    @if (item.posterType === 'Agent') {
                      <span class="ah-badge badge-agent">{{ 'CHECKER.POSTED_BY_AGENT' | translate }}</span>
                    }
                    @if (item.isExpress) {
                      <span class="ah-badge badge-express">{{ 'PAYMENT.URGENT_BADGE' | translate }}</span>
                    }
                    <span class="ah-badge" [class.badge-approved]="item.status === 'Approved'" [class.badge-rejected]="item.status === 'Rejected'" [class.badge-assigned]="item.status === 'Assigned' || item.status === 'PendingAssignment'">
                      {{ item.status }}
                    </span>
                  </div>
                  <p style="margin: 4px 0 0; color: var(--ah-text-muted);">
                    {{ item.neighborhood }} · {{ item.purpose }} · {{ item.priceEtb.toLocaleString() }} ETB
                    @if (item.areaSqm) { · {{ item.areaSqm }} {{ 'LISTINGS.SQM_UNIT' | translate }} }
                  </p>
                  @if (item.ownerName) {
                    <p style="margin: 4px 0 0; font-size: 0.9rem;">
                      <strong>{{ item.posterType || 'Owner' }}:</strong> {{ item.ownerName }}
                      @if (item.ownerPhone) { · {{ item.ownerPhone }} }
                    </p>
                  }
                  @if (item.isExpress && item.expressInspectionDeadlineUtc) {
                    <p style="margin: 4px 0 0; font-size: 0.85rem; color: var(--ah-warning);">
                      {{ 'CHECKER.DEADLINE' | translate }}: {{ item.expressInspectionDeadlineUtc | date:'medium' }}
                    </p>
                  }
                </div>
                <div style="display: flex; align-items: center; gap: var(--ah-space-3);">
                  <button type="button" class="ah-btn ah-btn-primary" (click)="select(item)">
                    {{ 'CHECKER.INSPECT_BTN' | translate }}
                  </button>
                </div>
              </div>

              @if (selectedListingId() === item.listingId) {
                @if (editDetail(); as ed) {
                  <section class="edit-panel">
                    <h3 style="margin:0;">{{ translate.currentLang() === 'am' ? 'የቤት መረጃ እና ፎቶዎች (አርትዕ)' : 'Edit Property Details & Photos' }}</h3>
                    <p class="readonly-note">
                      <strong>{{ translate.currentLang() === 'am' ? 'ዋጋ (መቀየር አይቻልም)' : 'Price (Read-only — cannot be changed)' }}:</strong>
                      {{ ed.priceEtb.toLocaleString() }} ETB
                    </p>

                    <div class="photo-grid">
                      @for (p of ed.photos; track p.id) {
                        <div class="photo-item">
                          <img [src]="photoFullUrl(p.url)" alt="Listing photo" />
                          <div style="display:flex;gap:4px;">
                            <label class="ah-btn ah-btn-outline photo-del" style="flex:1;text-align:center;cursor:pointer;">
                              {{ translate.currentLang() === 'am' ? 'ቀይር' : 'Replace' }}
                              <input type="file" accept="image/*" style="display:none;" [disabled]="editBusy()" (change)="replacePhoto($event, ed.id, p.id)" />
                            </label>
                            <button type="button" class="ah-btn ah-btn-outline photo-del" style="flex:1;" [disabled]="editBusy()" (click)="removePhoto(ed.id, p.id)">
                              {{ translate.currentLang() === 'am' ? 'አስወግድ' : 'Remove' }}
                            </button>
                          </div>
                        </div>
                      }
                    </div>

                    <label class="field">
                      {{ translate.currentLang() === 'am' ? 'ተጨማሪ ፎቶዎች ጨምር' : 'Add Photos' }}
                      <input type="file" multiple accept="image/*" class="ah-input" [disabled]="editBusy()" (change)="onFilesSelected($event, ed.id)" />
                    </label>

                    <label class="field">
                      {{ translate.currentLang() === 'am' ? 'መግለጫ' : 'Description' }}
                      <textarea class="ah-input" rows="3" [(ngModel)]="editDescription"></textarea>
                    </label>
                    <div class="edit-nums">
                      <label class="field">
                        {{ translate.currentLang() === 'am' ? 'መኝታ ቤቶች' : 'Bedrooms' }}
                        <input type="number" min="0" class="ah-input" [(ngModel)]="editBedrooms" />
                      </label>
                      <label class="field">
                        {{ translate.currentLang() === 'am' ? 'መታጠቢያ ቤቶች' : 'Bathrooms' }}
                        <input type="number" min="0" class="ah-input" [(ngModel)]="editBathrooms" />
                      </label>
                      <label class="field">
                        {{ translate.currentLang() === 'am' ? 'ስፋት (ካሬ)' : 'Area (m²)' }}
                        <input type="number" min="1" step="0.1" class="ah-input" [(ngModel)]="editAreaSqm" />
                      </label>
                    </div>
                    <label class="field">
                      {{ translate.currentLang() === 'am' ? 'ቦታ' : 'Location' }}
                      <select class="ah-input" [(ngModel)]="editNeighborhoodId">
                        @for (n of neighborhoods(); track n.id) {
                          <option [ngValue]="n.id">{{ translate.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
                        }
                      </select>
                    </label>
                    <div style="display:flex;gap:8px;flex-wrap:wrap;">
                      <button type="button" class="ah-btn ah-btn-primary" [disabled]="editBusy()" (click)="saveDetails(ed.id)">
                        {{ editBusy() ? (translate.currentLang() === 'am' ? 'በማስቀመጥ ላይ...' : 'Saving...') : (translate.currentLang() === 'am' ? 'ለውጦችን አስቀምጥ' : 'Save Changes') }}
                      </button>
                    </div>
                  </section>
                }
                <form (ngSubmit)="submit(item.listingId)" class="inspect-form">
                  <label class="field">
                    {{ 'CHECKER.VISIT_DATE' | translate }}
                    <input type="date" class="ah-input" name="visitDate" [(ngModel)]="visitDate" required />
                  </label>
                  <label class="check">
                    <input type="checkbox" name="availabilityConfirmed" [(ngModel)]="availabilityConfirmed" />
                    {{ 'CHECKER.AVAILABILITY_CONFIRMED' | translate }}
                  </label>
                  <label class="check">
                    <input type="checkbox" name="priceConfirmed" [(ngModel)]="priceConfirmed" />
                    {{ 'CHECKER.PRICE_CONFIRMED' | translate }}
                  </label>
                  <label class="check">
                    <input type="checkbox" name="rightToTransactConfirmed" [(ngModel)]="rightToTransactConfirmed" />
                    {{ 'CHECKER.RIGHT_TO_TRANSACT' | translate }}
                  </label>
                  @if (item.posterType === 'Agent' && approve) {
                    <label class="check">
                      <input type="checkbox" name="enteredHouseConfirmed" [(ngModel)]="enteredHouseConfirmed" />
                      {{ 'CHECKER.ENTERED_HOUSE' | translate }}
                    </label>
                    <label class="check">
                      <input type="checkbox" name="photosMatchConfirmed" [(ngModel)]="photosMatchConfirmed" />
                      {{ 'CHECKER.PHOTOS_MATCH' | translate }}
                    </label>
                  }
                  <label class="field">
                    {{ 'CHECKER.CORRECT_AREA' | translate }}
                    <input type="number" min="0.01" step="0.01" class="ah-input" name="correctedAreaSqm" [(ngModel)]="correctedAreaSqm" />
                  </label>
                  @if (correctedAreaSqm) {
                    <label class="field">
                      {{ 'CHECKER.CORRECTION_REASON' | translate }}
                      <input type="text" class="ah-input" name="correctionReason" [(ngModel)]="correctionReason" required />
                    </label>
                  }
                  <label class="field">
                    {{ 'CHECKER.NOTES' | translate }}
                    <textarea class="ah-input" name="notes" rows="3" [(ngModel)]="notes"></textarea>
                  </label>
                  <label class="field">
                    {{ 'CHECKER.DECISION' | translate }}
                    <select class="ah-input" name="approve" [(ngModel)]="approve">
                      <option [ngValue]="true">{{ 'CHECKER.APPROVE' | translate }}</option>
                      <option [ngValue]="false">{{ 'CHECKER.REJECT' | translate }}</option>
                    </select>
                  </label>
                  @if (!approve) {
                    <label class="field">
                      {{ 'CHECKER.REJECTION_REASON' | translate }}
                      <input type="text" class="ah-input" name="rejectionReason" [(ngModel)]="rejectionReason" required />
                    </label>
                  }
                  <div style="display: flex; gap: var(--ah-space-3); flex-wrap: wrap;">
                    <button type="submit" class="ah-btn ah-btn-primary" [disabled]="submitting()">
                      {{ 'CHECKER.SUBMIT' | translate }}
                    </button>
                    <button type="button" class="ah-btn ah-btn-outline" (click)="selectedListingId.set(null)">
                      {{ 'COMMON.CANCEL' | translate }}
                    </button>
                  </div>
                </form>
              }
            </div>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .checker-page { padding: var(--ah-space-5) var(--ah-space-4); }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: var(--ah-space-3); margin-bottom: var(--ah-space-4); }
    .stat-card { text-align: left; cursor: pointer; display: flex; flex-direction: column; gap: 4px; border: 1px solid var(--ah-border); }
    .stat-card:hover, .stat-card.active-card { border-color: var(--ah-accent, #C5A46D); }
    .stat-label { color: var(--ah-text-muted); font-size: 0.85rem; }
    .stat-val { font-size: 1.6rem; color: var(--ah-primary); }
    .toolbar { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; margin-bottom: var(--ah-space-4); }
    .tabs { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; }
    .search-input { max-width: 260px; width: 100%; }
    .empty-state { padding: var(--ah-space-5); text-align: center; }
    .badge-agent { background: var(--ah-accent, #C5A46D); color: var(--ah-primary-dark, #2E1D14); }
    .badge-express { background: var(--ah-primary); color: var(--ah-on-primary, #fff); }
    .badge-approved { background: var(--ah-success-bg); color: var(--ah-success); }
    .badge-rejected { background: var(--ah-error-bg); color: var(--ah-error); }
    .badge-assigned { background: var(--ah-surface-2, rgba(166,124,55,0.14)); color: var(--ah-text); }
    .inspect-form { margin-top: var(--ah-space-4); border-top: 1px solid var(--ah-border); padding-top: var(--ah-space-4); display: grid; gap: var(--ah-space-3); }
    .edit-panel { margin-top: var(--ah-space-4); border-top: 1px solid var(--ah-accent, #C5A46D); padding-top: var(--ah-space-4); display: grid; gap: var(--ah-space-3); }
    .readonly-note { margin: 0; padding: 8px 12px; background: var(--ah-surface-2, rgba(166,124,55,0.12)); border-radius: var(--ah-radius-sm); font-size: 0.9rem; }
    .photo-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(120px, 1fr)); gap: 10px; }
    .photo-item { display: flex; flex-direction: column; gap: 6px; }
    .photo-item img { width: 100%; height: 90px; object-fit: cover; border-radius: var(--ah-radius-sm); border: 1px solid var(--ah-border); }
    .photo-del { padding: 4px 8px; font-size: 0.8rem; }
    .edit-nums { display: grid; grid-template-columns: repeat(auto-fit, minmax(120px, 1fr)); gap: 10px; }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .check { display: flex; gap: 8px; align-items: center; font-size: 0.9rem; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    @media (max-width: 600px) { .search-input { max-width: 100%; } }
  `]
})
export class CheckerDashboardComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly checkerService = inject(CheckerService);
  protected readonly translate = inject(TranslateService);

  readonly editDetail = signal<CheckerListingDetail | null>(null);
  readonly editBusy = signal(false);
  readonly neighborhoods = signal<Array<{ id: number; nameEn: string; nameAm: string }>>([]);
  editDescription = '';
  editBedrooms = 0;
  editBathrooms = 0;
  editAreaSqm = 0;
  editNeighborhoodId = 0;

  readonly assignments = signal<CheckerAssignment[]>([]);
  readonly loading = signal(true);
  readonly submitting = signal(false);
  readonly selectedListingId = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly tab = signal<'active' | 'completed' | 'history'>('active');
  readonly cardFilter = signal<'assigned' | 'express' | 'completed' | 'rejected' | null>(null);
  searchTerm = '';

  readonly assignedCount = computed(() => this.assignments().filter((x) => x.status === 'Assigned' || x.status === 'PendingAssignment').length);
  readonly expressCount = computed(() => this.assignments().filter((x) => x.isExpress && x.status === 'Assigned').length);
  readonly completedCount = computed(() => this.assignments().filter((x) => x.status === 'Approved').length);
  readonly rejectedCount = computed(() => this.assignments().filter((x) => x.status === 'Rejected').length);

  readonly emptyKey = computed(() => {
    if (this.tab() === 'completed' || this.cardFilter() === 'completed') return 'CHECKER.EMPTY_COMPLETED';
    if (this.tab() === 'history' || this.cardFilter() === 'rejected') return 'CHECKER.EMPTY_HISTORY';
    return 'CHECKER.EMPTY_ACTIVE';
  });

  readonly filteredAssignments = computed(() => {
    const q = this.searchTerm.trim().toLowerCase();
    const cf = this.cardFilter();
    return this.assignments().filter((x) => {
      if (cf === 'assigned' && !(x.status === 'Assigned' || x.status === 'PendingAssignment')) return false;
      if (cf === 'express' && !(x.isExpress && x.status === 'Assigned')) return false;
      if (cf === 'completed' && x.status !== 'Approved') return false;
      if (cf === 'rejected' && x.status !== 'Rejected') return false;
      if (!cf) {
        const inTab = this.tab() === 'active'
          ? (x.status === 'Assigned' || x.status === 'PendingAssignment')
          : this.tab() === 'completed'
            ? x.status === 'Approved'
            : (x.status === 'Approved' || x.status === 'Rejected');
        if (!inTab) return false;
      }
      if (!q) return true;
      return x.listingTitle.toLowerCase().includes(q) || x.neighborhood.toLowerCase().includes(q);
    });
  });

  visitDate = new Date().toISOString().slice(0, 10);
  availabilityConfirmed = true;
  priceConfirmed = true;
  rightToTransactConfirmed = true;
  enteredHouseConfirmed = false;
  photosMatchConfirmed = false;
  notes = '';
  correctedAreaSqm: number | null = null;
  correctionReason = '';
  approve = true;
  rejectionReason = '';

  ngOnInit(): void {
    this.load();
    this.http.get<Array<{ id: number; nameEn: string; nameAm: string }>>(`${API_CONFIG.baseUrl}/api/reference/neighborhoods`).subscribe({
      next: (list) => this.neighborhoods.set(list),
      error: () => {}
    });
  }

  setTab(t: 'active' | 'completed' | 'history'): void {
    this.cardFilter.set(null);
    this.tab.set(t);
  }

  setCardFilter(f: 'assigned' | 'express' | 'completed' | 'rejected'): void {
    this.cardFilter.set(this.cardFilter() === f ? null : f);
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.checkerService.getAssignments().subscribe({
      next: (list) => {
        this.assignments.set(list);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.detail || this.translate.instant('CHECKER.LOAD_ERROR'));
        this.loading.set(false);
      }
    });
  }

  select(item: CheckerAssignment): void {
    this.selectedListingId.set(item.listingId);
    this.enteredHouseConfirmed = false;
    this.photosMatchConfirmed = false;
    this.message.set(null);
    this.error.set(null);
    this.loadEditDetail(item.listingId);
  }

  photoFullUrl(url: string): string {
    return url.startsWith('http') ? url : `${API_CONFIG.baseUrl}${url}`;
  }

  private loadEditDetail(listingId: string): void {
    this.editDetail.set(null);
    this.http.get<CheckerListingDetail>(`${API_CONFIG.baseUrl}/api/checker/listings/${listingId}/details`).subscribe({
      next: (d) => {
        this.editDetail.set(d);
        this.editDescription = d.description;
        this.editBedrooms = d.bedrooms;
        this.editBathrooms = d.bathrooms;
        this.editAreaSqm = d.areaSqm;
        this.editNeighborhoodId = d.neighborhoodId;
      },
      error: (err) => this.error.set(err?.error?.detail || 'Could not load listing details for editing.')
    });
  }

  saveDetails(listingId: string): void {
    this.editBusy.set(true);
    this.message.set(null);
    this.error.set(null);
    this.http.patch(`${API_CONFIG.baseUrl}/api/checker/listings/${listingId}/details`, {
      description: this.editDescription,
      bedrooms: this.editBedrooms,
      bathrooms: this.editBathrooms,
      areaSqm: this.editAreaSqm,
      neighborhoodId: this.editNeighborhoodId || null
    }).subscribe({
      next: () => {
        this.editBusy.set(false);
        this.message.set(this.translate.currentLang() === 'am' ? 'ለውጦች ተቀምጠዋል።' : 'Property details saved.');
        this.loadEditDetail(listingId);
        this.load();
      },
      error: (err) => {
        this.editBusy.set(false);
        this.error.set(err?.error?.detail || 'Could not save property details.');
      }
    });
  }

  onFilesSelected(event: Event, listingId: string): void {
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0) return;
    const form = new FormData();
    Array.from(input.files).forEach((f) => form.append('photos', f));
    this.editBusy.set(true);
    this.error.set(null);
    this.http.post(`${API_CONFIG.baseUrl}/api/checker/listings/${listingId}/photos`, form).subscribe({
      next: () => {
        this.editBusy.set(false);
        input.value = '';
        this.message.set(this.translate.currentLang() === 'am' ? 'ፎቶዎች ተጨምረዋል።' : 'Photos uploaded.');
        this.loadEditDetail(listingId);
      },
      error: (err) => {
        this.editBusy.set(false);
        this.error.set(err?.error?.detail || 'Could not upload photos.');
      }
    });
  }

  removePhoto(listingId: string, photoId: string): void {
    if (!confirm(this.translate.currentLang() === 'am' ? 'ይህን ፎቶ ማስወገድዎን እርግጠኛ ነዎት?' : 'Are you sure you want to remove this photo?')) return;
    this.editBusy.set(true);
    this.error.set(null);
    this.http.delete(`${API_CONFIG.baseUrl}/api/checker/listings/${listingId}/photos/${photoId}`).subscribe({
      next: () => {
        this.editBusy.set(false);
        this.message.set(this.translate.currentLang() === 'am' ? 'ፎቶው ተወግዷል።' : 'Photo removed.');
        this.loadEditDetail(listingId);
      },
      error: (err) => {
        this.editBusy.set(false);
        this.error.set(err?.error?.detail || 'Could not remove photo.');
      }
    });
  }

  replacePhoto(event: Event, listingId: string, oldPhotoId: string): void {
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0) return;
    const form = new FormData();
    form.append('photos', input.files[0]);
    this.editBusy.set(true);
    this.error.set(null);
    this.http.delete(`${API_CONFIG.baseUrl}/api/checker/listings/${listingId}/photos/${oldPhotoId}`).subscribe({
      next: () => {
        this.http.post(`${API_CONFIG.baseUrl}/api/checker/listings/${listingId}/photos`, form).subscribe({
          next: () => {
            this.editBusy.set(false);
            input.value = '';
            this.message.set(this.translate.currentLang() === 'am' ? 'ፎቶው ተቀይሯል።' : 'Photo replaced.');
            this.loadEditDetail(listingId);
          },
          error: (err) => {
            this.editBusy.set(false);
            this.error.set(err?.error?.detail || 'Old photo removed, but uploading replacement failed.');
            this.loadEditDetail(listingId);
          }
        });
      },
      error: (err) => {
        this.editBusy.set(false);
        this.error.set(err?.error?.detail || 'Could not replace photo.');
      }
    });
  }

  submit(listingId: string): void {
    if (this.submitting()) return;
    const item = this.assignments().find((x) => x.listingId === listingId);
    if (this.approve && item?.posterType === 'Agent' && (!this.enteredHouseConfirmed || !this.photosMatchConfirmed)) {
      this.error.set(this.translate.instant('CHECKER.AGENT_CHECKS_REQUIRED'));
      return;
    }
    if (!this.approve && !this.rejectionReason.trim()) {
      this.error.set(this.translate.instant('CHECKER.REASON_REQUIRED'));
      return;
    }

    const confirmText = this.approve
      ? this.translate.instant('CHECKER.CONFIRM_APPROVE')
      : `${this.translate.instant('CHECKER.CONFIRM_REJECT')} ${this.rejectionReason.trim()}`;
    if (!confirm(confirmText)) return;

    this.submitting.set(true);
    this.error.set(null);
    this.message.set(null);
    this.checkerService.submitInspection(listingId, {
      visitDate: this.visitDate,
      availabilityConfirmed: this.availabilityConfirmed,
      priceConfirmed: this.priceConfirmed,
      rightToTransactConfirmed: this.rightToTransactConfirmed,
      enteredHouseConfirmed: this.enteredHouseConfirmed,
      photosMatchConfirmed: this.photosMatchConfirmed,
      notes: this.notes || undefined,
      correctedAreaSqm: this.correctedAreaSqm ?? undefined,
      correctionReason: this.correctedAreaSqm ? (this.correctionReason || undefined) : undefined,
      approve: this.approve,
      rejectionReason: this.approve ? undefined : this.rejectionReason.trim()
    }).subscribe({
      next: () => {
        this.submitting.set(false);
        this.selectedListingId.set(null);
        this.message.set(this.translate.instant('CHECKER.SUBMITTED_OK'));
        this.load();
      },
      error: (err) => {
        this.submitting.set(false);
        this.error.set(err?.error?.detail || err?.error?.title || this.translate.instant('CHECKER.SUBMIT_ERROR'));
      }
    });
  }
}
