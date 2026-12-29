import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface GeneratedAgreement {
  type: 'LongTermRent' | 'ShortTermStay';
  disclaimerEn: string;
  disclaimerAm: string;
  ownerName: string;
  ownerAddress?: string;
  tenantName?: string;
  tenantAddress?: string;
  guestName?: string;
  houseAddress: string;
  houseCondition?: string;
  monthlyRentEtb?: number;
  startDate?: string;
  durationMonths?: number;
  advancePaymentEtb?: number;
  extraTerms?: string;
  checkIn?: string;
  checkOut?: string;
  people?: number;
  pricePerUnitEtb?: number;
  priceUnit?: string;
  totalEtb?: number;
  houseRules?: string;
  clauses?: string[];
  signatureLines: string[];
}

@Component({
  selector: 'app-agreement-print',
  standalone: true,
  imports: [DatePipe, FormsModule, TranslatePipe],
  template: `
    <section class="ah-card agreement-doc">
      <div class="disclaimer">
        <strong>Draft only. Not legal advice and not a registered agreement.</strong>
        <p>ረቂቅ ብቻ ነው፤ የሕግ ምክር ወይም የተመዘገበ ውል አይደለም።</p>
      </div>

      <div class="no-print">
        <h1>{{ 'AGREEMENT.TITLE' | translate }}</h1>
        <div class="tabs">
          <button type="button" class="ah-btn" [class.ah-btn-primary]="mode() === 'rent'" [class.ah-btn-outline]="mode() !== 'rent'" (click)="setMode('rent')">
            {{ 'AGREEMENT.RENT_TAB' | translate }}
          </button>
          <button type="button" class="ah-btn" [class.ah-btn-primary]="mode() === 'short'" [class.ah-btn-outline]="mode() !== 'short'" (click)="setMode('short')">
            {{ 'AGREEMENT.SHORT_TAB' | translate }}
          </button>
        </div>

        @if (err()) { <div class="err-msg" role="alert">{{ err() }}</div> }

        @if (mode() === 'rent') {
          <form class="form-grid" (ngSubmit)="generateRent()">
            <label class="field"><span>Listing ID</span><input class="ah-input" name="listingId" [(ngModel)]="rent.listingId" required /></label>
            <label class="field"><span>Owner name</span><input class="ah-input" name="ownerName" [(ngModel)]="rent.ownerName" required /></label>
            <label class="field"><span>Owner address</span><input class="ah-input" name="ownerAddress" [(ngModel)]="rent.ownerAddress" required /></label>
            <label class="field"><span>Tenant name</span><input class="ah-input" name="tenantName" [(ngModel)]="rent.tenantName" required /></label>
            <label class="field"><span>Tenant address</span><input class="ah-input" name="tenantAddress" [(ngModel)]="rent.tenantAddress" required /></label>
            <label class="field"><span>House address</span><input class="ah-input" name="houseAddress" [(ngModel)]="rent.houseAddress" required /></label>
            <label class="field"><span>House condition</span><input class="ah-input" name="houseCondition" [(ngModel)]="rent.houseCondition" required /></label>
            <label class="field"><span>Monthly rent (ETB)</span><input class="ah-input" type="number" min="1" name="monthlyRentEtb" [(ngModel)]="rent.monthlyRentEtb" required /></label>
            <label class="field"><span>Start date</span><input class="ah-input" type="date" name="startDate" [(ngModel)]="rent.startDate" required /></label>
            <label class="field"><span>Duration (months, min 24)</span><input class="ah-input" type="number" min="24" name="durationMonths" [(ngModel)]="rent.durationMonths" required /></label>
            <label class="field"><span>Advance payment (ETB, max 2x rent)</span><input class="ah-input" type="number" min="0" name="advancePaymentEtb" [(ngModel)]="rent.advancePaymentEtb" required /></label>
            <label class="field full"><span>Extra terms</span><textarea class="ah-input" name="extraTerms" [(ngModel)]="rent.extraTerms" rows="2"></textarea></label>
            <div class="full">
              <button class="ah-btn ah-btn-primary" type="submit" [disabled]="loading()">{{ 'AGREEMENT.GENERATE' | translate }}</button>
            </div>
          </form>
        } @else {
          <form class="form-grid" (ngSubmit)="generateShort()">
            <label class="field"><span>Stay Request ID</span><input class="ah-input" name="stayRequestId" [(ngModel)]="short.stayRequestId" required /></label>
            <label class="field"><span>Owner name</span><input class="ah-input" name="sOwnerName" [(ngModel)]="short.ownerName" required /></label>
            <label class="field"><span>Guest name</span><input class="ah-input" name="guestName" [(ngModel)]="short.guestName" required /></label>
            <label class="field"><span>House address</span><input class="ah-input" name="sHouseAddress" [(ngModel)]="short.houseAddress" required /></label>
            <label class="field"><span>Price per unit (ETB)</span><input class="ah-input" type="number" min="1" name="pricePerUnitEtb" [(ngModel)]="short.pricePerUnitEtb" required /></label>
            <label class="field">
              <span>Price unit</span>
              <select class="ah-input" name="priceUnit" [(ngModel)]="short.priceUnit">
                <option value="PerDay">Per day</option>
                <option value="PerWeek">Per week</option>
              </select>
            </label>
            <label class="field full"><span>House rules</span><textarea class="ah-input" name="houseRules" [(ngModel)]="short.houseRules" rows="2"></textarea></label>
            <div class="full">
              <button class="ah-btn ah-btn-primary" type="submit" [disabled]="loading()">{{ 'AGREEMENT.GENERATE' | translate }}</button>
            </div>
          </form>
        }
      </div>

      @if (result(); as doc) {
        <article class="preview">
          <h2>{{ doc.type === 'LongTermRent' ? ('AGREEMENT.RENT_TAB' | translate) : ('AGREEMENT.SHORT_TAB' | translate) }}</h2>
          <p><strong>Owner:</strong> {{ doc.ownerName }} @if (doc.ownerAddress) { ({{ doc.ownerAddress }}) }</p>
          @if (doc.type === 'LongTermRent') {
            <p><strong>Tenant:</strong> {{ doc.tenantName }} ({{ doc.tenantAddress }})</p>
            <p><strong>House:</strong> {{ doc.houseAddress }} — {{ doc.houseCondition }}</p>
            <p><strong>Monthly Rent:</strong> {{ doc.monthlyRentEtb?.toLocaleString() }} ETB</p>
            <p><strong>Start Date:</strong> {{ doc.startDate | date:'mediumDate' }} · <strong>Duration:</strong> {{ doc.durationMonths }} months</p>
            <p><strong>Advance Payment:</strong> {{ doc.advancePaymentEtb?.toLocaleString() }} ETB</p>
            @if (doc.extraTerms) { <p><strong>Extra Terms:</strong> {{ doc.extraTerms }}</p> }
            <ul>
              @for (c of doc.clauses ?? []; track c) { <li>{{ c }}</li> }
            </ul>
          } @else {
            <p><strong>Guest:</strong> {{ doc.guestName }}</p>
            <p><strong>House:</strong> {{ doc.houseAddress }}</p>
            <p><strong>Dates:</strong> {{ doc.checkIn }} → {{ doc.checkOut }} · <strong>People:</strong> {{ doc.people }}</p>
            <p><strong>Rate:</strong> {{ doc.pricePerUnitEtb?.toLocaleString() }} ETB ({{ doc.priceUnit }}) · <strong>Total:</strong> {{ doc.totalEtb?.toLocaleString() }} ETB</p>
            @if (doc.houseRules) { <p><strong>House Rules:</strong> {{ doc.houseRules }}</p> }
          }

          <div class="sigs">
            @for (sig of doc.signatureLines; track sig) {
              <div class="sig-line"><span>{{ sig }}</span></div>
            }
          </div>

          <div class="no-print" style="margin-top: var(--ah-space-4);">
            <button class="ah-btn ah-btn-primary" type="button" (click)="printDoc()">{{ 'AGREEMENT.PRINT' | translate }}</button>
          </div>
        </article>
      }
    </section>
  `,
  styles: [`
    .agreement-doc { max-width: 860px; margin: var(--ah-space-4) auto; }
    .disclaimer { background: #fff3cd; color: #664d03; border: 1px solid #ffecb5; padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4); }
    .disclaimer p { margin: 4px 0 0; }
    .tabs { display: flex; gap: var(--ah-space-2); margin: var(--ah-space-3) 0; flex-wrap: wrap; }
    .form-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: var(--ah-space-3); margin-bottom: var(--ah-space-4); }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .full { grid-column: 1 / -1; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    .preview { border-top: 1px solid var(--ah-border); padding-top: var(--ah-space-4); margin-top: var(--ah-space-4); line-height: 1.7; }
    .sigs { display: grid; grid-template-columns: repeat(2, 1fr); gap: var(--ah-space-5); margin-top: var(--ah-space-5); }
    .sig-line { border-top: 1px solid var(--ah-text); padding-top: 6px; font-size: 0.85rem; }
    @media print {
      .no-print, header, nav, aside { display: none !important; }
      .agreement-doc { border: none; box-shadow: none; margin: 0; max-width: 100%; }
      .preview { border-top: none; margin-top: 0; padding-top: 0; }
    }
  `]
})
export class AgreementPrintComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly route = inject(ActivatedRoute);

  readonly mode = signal<'rent' | 'short'>('rent');
  readonly loading = signal(false);
  readonly err = signal('');
  readonly result = signal<GeneratedAgreement | null>(null);

  rent = {
    listingId: '',
    ownerName: '',
    ownerAddress: '',
    tenantName: '',
    tenantAddress: '',
    houseAddress: '',
    houseCondition: '',
    monthlyRentEtb: 0,
    startDate: new Date().toISOString().slice(0, 10),
    durationMonths: 24,
    advancePaymentEtb: 0,
    extraTerms: ''
  };

  short = {
    stayRequestId: '',
    ownerName: '',
    guestName: '',
    houseAddress: '',
    pricePerUnitEtb: 0,
    priceUnit: 'PerDay',
    houseRules: ''
  };

  ngOnInit(): void {
    const qp = this.route.snapshot.queryParamMap;
    if (qp.get('listingId')) {
      this.rent.listingId = qp.get('listingId')!;
      this.mode.set('rent');
    }
    if (qp.get('stayRequestId')) {
      this.short.stayRequestId = qp.get('stayRequestId')!;
      this.mode.set('short');
    }
  }

  setMode(m: 'rent' | 'short'): void {
    this.mode.set(m);
    this.err.set('');
    this.result.set(null);
  }

  generateRent(): void {
    this.err.set('');
    this.result.set(null);
    if (!this.rent.listingId.trim()) {
      this.err.set('Listing ID is required.');
      return;
    }
    this.loading.set(true);
    this.http.post<GeneratedAgreement>(`${API_CONFIG.baseUrl}/api/agreements/rent`, this.rent).subscribe({
      next: (res) => { this.loading.set(false); this.result.set(res); },
      error: (e) => { this.loading.set(false); this.err.set(e?.error?.detail || 'Could not generate rent agreement.'); }
    });
  }

  generateShort(): void {
    this.err.set('');
    this.result.set(null);
    if (!this.short.stayRequestId.trim()) {
      this.err.set('Stay Request ID is required.');
      return;
    }
    this.loading.set(true);
    this.http.post<GeneratedAgreement>(`${API_CONFIG.baseUrl}/api/agreements/short-term`, this.short).subscribe({
      next: (res) => { this.loading.set(false); this.result.set(res); },
      error: (e) => { this.loading.set(false); this.err.set(e?.error?.detail || 'Could not generate short-term agreement.'); }
    });
  }

  printDoc(): void {
    window.print();
  }
}
