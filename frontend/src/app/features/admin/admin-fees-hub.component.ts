import { HttpClient } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface FeeSettingRow {
  key: string;
  value: number;
  description: string;
  isPercent: boolean;
  updatedAtUtc: string;
}

interface FeeGroup {
  id: string;
  titleEn: string;
  titleAm: string;
  items: FeeSettingRow[];
}

const FEE_LABELS: Record<string, { en: string; am: string; unit: string; group: string }> = {
  'Fees:Rent:15': { en: 'Rent posting fee', am: 'የኪራይ ማስታወቂያ ክፍያ', unit: 'ETB', group: 'posting' },
  'Fees:Sale:15': { en: 'Sale posting fee', am: 'የሽያጭ ማስታወቂያ ክፍያ', unit: 'ETB', group: 'posting' },
  'Fees:DoubleThreshold:Rent': { en: 'Rent double-fee threshold', am: 'የኪራይ ድርብ ክፍያ ገደብ', unit: 'ETB', group: 'posting' },
  'Fees:DoubleThreshold:Sale': { en: 'Sale double-fee threshold', am: 'የሽያጭ ድርብ ክፍያ ገደብ', unit: 'ETB', group: 'posting' },
  'Posting:PeriodDays': { en: 'Posting period', am: 'የማስታወቂያ ቆይታ ጊዜ', unit: 'days', group: 'posting' },
  'Fees:Express:Rent': { en: 'Express fee (Rent)', am: 'ፈጣን አገልግሎት ክፍያ (ኪራይ)', unit: 'ETB', group: 'extra' },
  'Fees:Express:Sale': { en: 'Express fee (Sale)', am: 'ፈጣን አገልግሎት ክፍያ (ሽያጭ)', unit: 'ETB', group: 'extra' },
  'Express:DailyLimit': { en: 'Express daily limit', am: 'የፈጣን አገልግሎት የቀን ገደብ', unit: 'per day', group: 'extra' },
  'Fees:TierAddOn:Rent:Featured': { en: 'Featured extra (Rent)', am: 'ልዩ ማስታወቂያ (ኪራይ)', unit: 'ETB', group: 'extra' },
  'Fees:TierAddOn:Rent:Premium': { en: 'Premium extra (Rent)', am: 'ፕሪሚየም (ኪራይ)', unit: 'ETB', group: 'extra' },
  'Fees:TierAddOn:Sale:Featured': { en: 'Featured extra (Sale)', am: 'ልዩ ማስታወቂያ (ሽያጭ)', unit: 'ETB', group: 'extra' },
  'Fees:TierAddOn:Sale:Premium': { en: 'Premium extra (Sale)', am: 'ፕሪሚየም (ሽያጭ)', unit: 'ETB', group: 'extra' },
  'Fees:AgentSurcharge': { en: 'Agent extra charge', am: 'የደላላ ተጨማሪ ክፍያ', unit: 'ETB', group: 'extra' },
  'Discount:Tier2Percent': { en: 'Discount (2nd–4th listing)', am: 'ቅናሽ (2ኛ–4ኛ ቤት)', unit: '%', group: 'discounts' },
  'Discount:Tier3Percent': { en: 'Discount (5th+ listing)', am: 'ቅናሽ (ከ5ኛ ቤት በላይ)', unit: '%', group: 'discounts' },
  'Discount:Tier2MinListings': { en: 'Prior paid listings for tier 2', am: 'ለ2ኛ ደረጃ ቅናሽ የሚያስፈልግ ቤት', unit: 'listings', group: 'discounts' },
  'Discount:Tier3MinListings': { en: 'Prior paid listings for tier 3', am: 'ለ3ኛ ደረጃ ቅናሽ የሚያስፈልግ ቤት', unit: 'listings', group: 'discounts' },
  'Price:MinRent': { en: 'Minimum rent price', am: 'ዝቅተኛ የኪራይ ዋጋ', unit: 'ETB', group: 'price' },
  'Price:MinSale': { en: 'Minimum sale price', am: 'ዝቅተኛ የሽያጭ ዋጋ', unit: 'ETB', group: 'price' },
  'Price:IncreaseApprovalPercent': { en: 'Price increase needing review', am: 'ግምገማ የሚያስፈልገው የዋጋ ጭማሪ', unit: '%', group: 'price' },
  'PriceCheck:HighAboveMedianPercent': { en: 'High price warning above average', am: 'ከአማካይ በላይ የዋጋ ማስጠንቀቂያ', unit: '%', group: 'price' },
  'PriceCheck:RentIncreaseWarningPercent': { en: 'Monthly rent increase warning', am: 'የወርሃዊ ኪራይ ጭማሪ ማስጠንቀቂያ', unit: '%', group: 'price' },
  'Fees:SeekerCheck': { en: 'Availability check fee', am: 'የቤት መገኘት ማረጋገጫ ክፍያ', unit: 'ETB', group: 'other' },
  'Booking:CommissionPercent': { en: 'Short-term booking commission', am: 'የአጭር ጊዜ ቦታ ማስያዣ ኮሚሽን', unit: '%', group: 'other' }
};

@Component({
  selector: 'app-admin-fees-hub',
  standalone: true,
  imports: [FormsModule, RouterLink],
  template: `
    <section class="hub">
      <header class="hub-head">
        <div>
          <h1>{{ auth.currentLang() === 'am' ? 'ክፍያዎች እና ዋጋ' : 'Fees & Pricing' }}</h1>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'የማስታወቂያ ክፍያዎችን፣ ተጨማሪ ዋጋዎችን እና ቅናሾችን ያስተካክሉ።' : 'Update posting fees, extra charges, discounts, and price check rules.' }}</p>
        </div>
        <a class="ah-btn ah-btn-outline" routerLink="/admin/money">{{ auth.currentLang() === 'am' ? 'ተመለስ' : 'Back' }}</a>
      </header>

      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (groups().length === 0) {
        <div class="ah-card"><p class="muted">{{ auth.currentLang() === 'am' ? 'ምንም ክፍያ አልተገኘም።' : 'No fee settings found.' }}</p></div>
      } @else {
        @for (g of groups(); track g.id) {
          <section class="ah-card">
            <h2 class="group-title">{{ auth.currentLang() === 'am' ? g.titleAm : g.titleEn }}</h2>
            <div class="fee-list">
              @for (item of g.items; track item.key) {
                <div class="fee-row">
                  <div class="fee-label">
                    <strong>{{ labelFor(item) }}</strong>
                    @if (editingKey() !== item.key) {
                      <span class="fee-val">{{ item.value }} {{ unitFor(item) }}</span>
                    }
                  </div>

                  @if (editingKey() === item.key) {
                    <div class="edit-box">
                      <input class="ah-input" style="max-width:130px;" type="number" min="0" step="any" [(ngModel)]="editValue" />
                      <span class="unit-tag">{{ unitFor(item) }}</span>
                      <input class="ah-input" style="min-width:180px;flex:1;" type="text" [(ngModel)]="editReason" [placeholder]="auth.currentLang() === 'am' ? 'የለውጥ ምክንያት...' : 'Reason for change...'" />
                      <button type="button" class="ah-btn" (click)="save(item)">{{ auth.currentLang() === 'am' ? 'አስቀምጥ' : 'Save' }}</button>
                      <button type="button" class="ah-btn ah-btn-outline" (click)="cancel()">{{ auth.currentLang() === 'am' ? 'ሰርዝ' : 'Cancel' }}</button>
                    </div>
                  } @else {
                    <button type="button" class="ah-btn ah-btn-outline" (click)="startEdit(item)">{{ auth.currentLang() === 'am' ? 'አርትዕ' : 'Edit' }}</button>
                  }
                </div>
              }
            </div>
          </section>
        }
      }
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .hub-head { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; }
    .hub-head h1 { margin: 0 0 4px; }
    .group-title { margin: 0 0 12px; font-size: 1.05rem; color: var(--ah-primary); }
    .fee-list { display: flex; flex-direction: column; gap: 10px; }
    .fee-row { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; padding: 10px 0; border-bottom: 1px solid var(--ah-border); }
    .fee-row:last-child { border-bottom: none; padding-bottom: 0; }
    .fee-label { display: flex; flex-direction: column; gap: 2px; }
    .fee-val { font-size: 0.95rem; font-weight: 600; color: var(--ah-text-muted); }
    .edit-box { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; flex: 1; justify-content: flex-end; }
    .unit-tag { font-size: 0.85rem; color: var(--ah-text-muted); }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminFeesHubComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);
  private readonly base = API_CONFIG.baseUrl;

  readonly items = signal<FeeSettingRow[]>([]);
  readonly editingKey = signal<string | null>(null);
  readonly msg = signal('');
  readonly err = signal('');
  editValue = 0;
  editReason = '';

  readonly groups = computed<FeeGroup[]>(() => {
    const defs = [
      { id: 'posting', titleEn: 'Posting fees', titleAm: 'የማስታወቂያ ክፍያዎች' },
      { id: 'extra', titleEn: 'Extra fees', titleAm: 'ተጨማሪ ክፍያዎች' },
      { id: 'discounts', titleEn: 'Discounts', titleAm: 'ቅናሾች' },
      { id: 'price', titleEn: 'Price checks', titleAm: 'የዋጋ ቁጥጥር' },
      { id: 'other', titleEn: 'Other', titleAm: 'ሌሎች' }
    ];
    return defs
      .map((d) => ({
        ...d,
        items: this.items().filter((i) => (FEE_LABELS[i.key]?.group ?? 'other') === d.id)
      }))
      .filter((g) => g.items.length > 0);
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.err.set('');
    this.http.get<FeeSettingRow[]>(`${this.base}/api/admin/fees`).subscribe({
      next: (d) => this.items.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load fee settings.')
    });
  }

  labelFor(item: FeeSettingRow): string {
    const meta = FEE_LABELS[item.key];
    if (meta) return this.auth.currentLang() === 'am' ? meta.am : meta.en;
    return item.description || item.key;
  }

  unitFor(item: FeeSettingRow): string {
    const meta = FEE_LABELS[item.key];
    if (meta) return meta.unit;
    return item.isPercent ? '%' : 'ETB';
  }

  startEdit(item: FeeSettingRow): void {
    this.msg.set('');
    this.err.set('');
    this.editingKey.set(item.key);
    this.editValue = item.value;
    this.editReason = '';
  }

  cancel(): void {
    this.editingKey.set(null);
    this.editReason = '';
  }

  save(item: FeeSettingRow): void {
    const am = this.auth.currentLang() === 'am';
    if (this.editValue === null || this.editValue === undefined || Number.isNaN(Number(this.editValue)) || Number(this.editValue) < 0) {
      this.err.set(am ? 'ዋጋው ከ0 በታች መሆን አይችልም።' : 'Value cannot be negative.');
      return;
    }
    if (!this.editReason.trim()) {
      this.err.set(am ? 'ምክንያት መጻፍ ያስፈልጋል።' : 'Please enter a reason for this change.');
      return;
    }
    if (!confirm(`Are you sure you want to change "${this.labelFor(item)}" to ${this.editValue} ${this.unitFor(item)}?`)) return;

    this.msg.set('');
    this.err.set('');
    const encodedKey = encodeURIComponent(item.key);
    this.http.put(`${this.base}/api/admin/fees/${encodedKey}`, {
      value: Number(this.editValue),
      reason: this.editReason.trim()
    }).subscribe({
      next: () => {
        this.msg.set(am ? 'ክፍያው ተዘምኗል።' : 'Fee updated successfully.');
        this.editingKey.set(null);
        this.editReason = '';
        this.load();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not update fee.')
    });
  }
}
