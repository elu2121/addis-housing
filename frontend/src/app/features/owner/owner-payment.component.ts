import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingDetail } from '../../core/models/listing.models';
import { FeeQuote } from '../../core/models/verification-admin.models';
import { AuthService } from '../../core/services/auth.service';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-payment',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="ah-card pay-card">
      <h1>{{ 'PAYMENT.TITLE' | translate }}</h1>

      @if (loading()) {
        <div class="loading-box" role="status">{{ 'COMMON.LOADING' | translate }}</div>
      } @else if (err()) {
        <div class="err-msg" role="alert">
          {{ err() }}
          <button class="ah-btn ah-btn-outline" type="button" style="margin-left: 12px;" (click)="load()">Retry</button>
        </div>
      } @else if (listing(); as item) {
        <div class="house-summary">
          <h2>{{ item.title }}</h2>
          <span class="ah-badge">{{ item.status }}</span>
          <span class="meta">{{ item.neighborhood }} · {{ item.priceEtb.toLocaleString() }} ETB</span>
        </div>

        @if (payMsg()) {
          <div class="ok-msg">{{ payMsg() }}</div>
        }

        @if (isAlreadyPaid(item)) {
          <div class="ok-msg">
            {{ reviewNoteKey() | translate }}
          </div>
          <div class="action-bar">
            <a class="ah-btn ah-btn-primary" routerLink="/owner/listings">My Listings</a>
            <a class="ah-btn ah-btn-outline" routerLink="/owner/payments">Payments</a>
          </div>
        } @else {
          <div class="fee-controls">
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

            <label class="checkbox-row">
              <input type="checkbox" name="isExpress" [(ngModel)]="isExpress" (ngModelChange)="loadQuote()" />
              <span>{{ 'PAYMENT.EXPRESS_LABEL' | translate }}</span>
            </label>
          </div>

          @if (feeQuote(); as q) {
            <div class="quote-box">
              <div>{{ 'PAYMENT.BASE_FEE' | translate }}: <strong>{{ q.baseAmountEtb.toLocaleString() }} {{ q.currency }}</strong></div>
              @if (q.isBaseFeeDoubled) {
                <div class="doubled-note">{{ 'PAYMENT.BASE_DOUBLED' | translate }}</div>
              }
              <div>{{ 'PAYMENT.TIER_ADDON' | translate }}: <strong>{{ q.tierAddOnAmountEtb.toLocaleString() }} {{ q.currency }}</strong></div>
              @if ((q.agentSurchargeAmountEtb ?? 0) > 0) {
                <div>Agent surcharge: <strong>{{ (q.agentSurchargeAmountEtb ?? 0).toLocaleString() }} {{ q.currency }}</strong></div>
              }
              @if (q.expressAddOnAmountEtb > 0) {
                <div>{{ 'PAYMENT.URGENT_BADGE' | translate }}: <strong>{{ q.expressAddOnAmountEtb.toLocaleString() }} {{ q.currency }}</strong></div>
              }
              <div>{{ 'PAYMENT.DISCOUNT' | translate }}: <strong>{{ q.discountPercent }}%</strong></div>
              <div class="total-line">{{ 'PAYMENT.FINAL_FEE' | translate }}: <strong>{{ q.finalAmountEtb.toLocaleString() }} {{ q.currency }}</strong></div>
            </div>
          }

          <div class="action-bar">
            <button class="ah-btn ah-btn-primary" type="button" [disabled]="paying()" (click)="pay(item.status === 'Approved' || item.status === 'Expired')">
              {{ (paying() ? 'COMMON.LOADING' : (item.status === 'Approved' || item.status === 'Expired' ? 'PAYMENT.RENEW_PAY' : 'PAYMENT.PAY_CHAPA')) | translate }}
            </button>
            <a class="ah-btn ah-btn-outline" routerLink="/owner/listings">Pay later</a>
          </div>
        }
      }
    </section>
  `,
  styles: [`
    .pay-card { max-width: 720px; margin: var(--ah-space-5) auto; display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .house-summary { display: flex; flex-wrap: wrap; align-items: center; gap: var(--ah-space-3); }
    .house-summary h2 { margin: 0; font-size: 1.25rem; }
    .meta { color: var(--ah-text-muted); font-size: 0.9rem; }
    .fee-controls { display: flex; flex-wrap: wrap; gap: var(--ah-space-4); align-items: flex-end; }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .checkbox-row { display: inline-flex; align-items: center; gap: 6px; font-size: 0.9rem; cursor: pointer; }
    .quote-box { padding: var(--ah-space-4); border: 1px solid var(--ah-border); border-radius: var(--ah-radius-sm); display: flex; flex-direction: column; gap: 6px; font-size: 0.95rem; }
    .doubled-note { color: #8a5a12; font-weight: 600; }
    .total-line { margin-top: 6px; padding-top: 8px; border-top: 1px solid var(--ah-border); font-size: 1.05rem; }
    .action-bar { display: flex; flex-wrap: wrap; gap: var(--ah-space-3); }
    .loading-box { padding: var(--ah-space-5); text-align: center; color: var(--ah-text-muted); }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class OwnerPaymentComponent implements OnInit {
  readonly id = input.required<string>();
  private readonly auth = inject(AuthService);
  private readonly ownerService = inject(OwnerService);

  reviewNoteKey(): string {
    const user = this.auth.currentUser() as { isTrustedOrganization?: boolean } | null;
    return user?.isTrustedOrganization ? 'OWNER_NAV.UNDER_REVIEW_TRUSTED_NOTE' : 'OWNER_NAV.UNDER_REVIEW_NOTE';
  }
  private readonly router = inject(Router);

  readonly loading = signal(true);
  readonly paying = signal(false);
  readonly err = signal('');
  readonly payMsg = signal('');
  readonly listing = signal<ListingDetail | null>(null);
  readonly feeQuote = signal<FeeQuote | null>(null);

  periodDays = 15;
  selectedTier: 'Free' | 'Featured' | 'Premium' = 'Free';
  isExpress = false;

  ngOnInit(): void {
    this.load();
  }

  isAlreadyPaid(item: ListingDetail): boolean {
    return item.status === 'PendingInspection' || item.status === 'PendingApproval';
  }

  load(): void {
    const listingId = this.id();
    this.loading.set(true);
    this.err.set('');
    this.ownerService.getListing(listingId).subscribe({
      next: (d) => {
        this.loading.set(false);
        this.listing.set(d);
        if (!this.isAlreadyPaid(d)) {
          this.loadQuote();
        }
      },
      error: (e) => {
        this.loading.set(false);
        this.listing.set(null);
        this.err.set(e?.error?.detail || 'Could not load listing for payment.');
      }
    });
  }

  loadQuote(): void {
    const listingId = this.id();
    this.ownerService.getFeeQuote(listingId, this.periodDays, this.selectedTier, this.isExpress).subscribe({
      next: (q) => this.feeQuote.set(q),
      error: () => this.feeQuote.set(null)
    });
  }

  pay(isRenewal: boolean): void {
    if (this.paying()) return;
    this.paying.set(true);
    this.err.set('');
    this.payMsg.set('');
    const returnUrl = `${window.location.origin}/payments/verify`;
    this.ownerService.initializePayment(this.id(), this.periodDays, isRenewal, returnUrl, this.selectedTier, this.isExpress).subscribe({
      next: (res) => {
        this.paying.set(false);
        if (res.checkoutUrl) {
          window.location.href = res.checkoutUrl;
        } else {
          this.payMsg.set(`Payment initialized: ${res.txRef}`);
          this.load();
        }
      },
      error: (e) => {
        this.paying.set(false);
        this.err.set(e?.error?.detail || 'Payment initialization failed.');
      }
    });
  }
}
