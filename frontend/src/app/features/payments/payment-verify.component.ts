import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { OwnerService } from '../../core/services/owner.service';
import { VerifyPaymentResponse } from '../../core/models/verification-admin.models';

@Component({
  selector: 'app-payment-verify',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <section class="ah-container" style="padding: var(--space-8) var(--space-4); max-width: 640px;">
      <div class="ah-card" style="padding: var(--space-6);">
        <h1 class="ah-section-title">{{ 'PAYMENT.VERIFY_TITLE' | translate }}</h1>

        @if (loading()) {
          <p class="ah-muted">{{ 'PAYMENT.VERIFYING' | translate }}</p>
        } @else if (error()) {
          <div class="ah-alert ah-alert-error" style="margin-bottom: var(--space-4);">
            {{ error() }}
          </div>
          @if (txRef()) {
            <button type="button" class="ah-btn ah-btn-primary" (click)="verify(txRef())">
              {{ 'PAYMENT.RETRY_VERIFY' | translate }}
            </button>
          }
        } @else if (result()) {
          <div class="ah-alert" [class.ah-alert-success]="result()!.status === 'Paid'" style="margin-bottom: var(--space-4);">
            <strong>{{ 'PAYMENT.STATUS' | translate }}:</strong> {{ result()!.status }}
          </div>
          <p><strong>{{ 'PAYMENT.TX_REF' | translate }}:</strong> {{ result()!.txRef }}</p>
          <p><strong>{{ 'PAYMENT.AMOUNT' | translate }}:</strong> {{ result()!.amountEtb.toLocaleString() }} {{ result()!.currency }}</p>
          @if (result()!.alreadyVerified) {
            <p class="ah-muted">{{ 'PAYMENT.ALREADY_VERIFIED' | translate }}</p>
          }
          <div style="margin-top: var(--space-5); display: flex; gap: var(--space-3); flex-wrap: wrap;">
            <a [routerLink]="['/owner/listings', result()!.listingId, 'edit']" class="ah-btn ah-btn-primary">
              {{ 'PAYMENT.BACK_TO_LISTING' | translate }}
            </a>
            <a routerLink="/owner/listings" class="ah-btn ah-btn-secondary">
              {{ 'NAV.MY_LISTINGS' | translate }}
            </a>
          </div>
        } @else {
          <p class="ah-muted">{{ 'PAYMENT.MISSING_REF' | translate }}</p>
        }
      </div>
    </section>
  `
})
export class PaymentVerifyComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly ownerService = inject(OwnerService);

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly txRef = signal<string>('');
  readonly result = signal<VerifyPaymentResponse | null>(null);

  ngOnInit(): void {
    const ref = this.route.snapshot.queryParamMap.get('tx_ref')
      || this.route.snapshot.queryParamMap.get('trx_ref')
      || '';
    if (ref) {
      this.txRef.set(ref);
      this.verify(ref);
    }
  }

  verify(txRef: string): void {
    this.loading.set(true);
    this.error.set(null);
    this.ownerService.verifyPayment(txRef).subscribe({
      next: (res) => {
        this.result.set(res);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.detail || err?.error?.title || 'Payment verification failed.');
        this.loading.set(false);
      }
    });
  }
}
