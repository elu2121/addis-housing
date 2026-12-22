import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-fake-payment',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="ah-container" style="padding: var(--ah-space-5) var(--ah-space-4); max-width: 560px;">
      <div class="ah-card" style="padding: var(--ah-space-5); display: flex; flex-direction: column; gap: var(--ah-space-3);">
        <h1 style="margin: 0;">{{ 'PAYMENT.FAKE_TITLE' | translate }}</h1>
        <div class="ah-badge" style="align-self: flex-start;">{{ 'PAYMENT.FAKE_NOTICE' | translate }}</div>

        <p style="margin: 0;"><strong>{{ 'PAYMENT.TX_REF' | translate }}:</strong> {{ txRef() }}</p>
        <p style="margin: 0;"><strong>{{ 'PAYMENT.AMOUNT' | translate }}:</strong> {{ amount() }} {{ currency() }}</p>

        @if (error()) {
          <div style="color: var(--ah-error);">{{ error() }}</div>
        }

        <div style="display: flex; gap: var(--ah-space-3); flex-wrap: wrap; margin-top: var(--ah-space-2);">
          <button type="button" class="ah-btn ah-btn-primary" [disabled]="busy()" (click)="simulate(true)">
            {{ 'PAYMENT.SIMULATE_SUCCESS' | translate }}
          </button>
          <button type="button" class="ah-btn ah-btn-outline" [disabled]="busy()" (click)="simulate(false)">
            {{ 'PAYMENT.SIMULATE_FAILURE' | translate }}
          </button>
        </div>
      </div>
    </section>
  `
})
export class FakePaymentComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly ownerService = inject(OwnerService);

  readonly txRef = signal('');
  readonly amount = signal('');
  readonly currency = signal('ETB');
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    const qp = this.route.snapshot.queryParamMap;
    this.txRef.set(qp.get('tx_ref') || '');
    this.amount.set(qp.get('amount') || '0.00');
    this.currency.set(qp.get('currency') || 'ETB');
  }

  simulate(success: boolean): void {
    if (!this.txRef()) return;
    this.busy.set(true);
    this.error.set(null);
    this.ownerService.simulateFakePayment(this.txRef(), success).subscribe({
      next: () => {
        this.router.navigate(['/payments/verify'], { queryParams: { tx_ref: this.txRef() } });
      },
      error: (err) => {
        this.busy.set(false);
        this.error.set(err?.error?.detail || 'Fake payment simulation is only available in Development.');
      }
    });
  }
}
