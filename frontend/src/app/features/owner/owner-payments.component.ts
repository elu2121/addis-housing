import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface OwnerPaymentRecord {
  id: string;
  listingId: string;
  listingTitle: string;
  txRef: string;
  amountEtb: number;
  currency: string;
  status: string;
  checkoutUrl?: string | null;
  periodDays: number;
  isRenewal: boolean;
  createdAtUtc: string;
  verifiedAtUtc?: string | null;
}

@Component({
  selector: 'app-owner-payments',
  standalone: true,
  imports: [DatePipe, RouterLink, TranslatePipe],
  template: `
    <h1>{{ 'OWNER_NAV.PAYMENTS' | translate }}</h1>

    @if (err()) { <div class="err-msg">{{ err() }}</div> }

    @if (payments().length === 0) {
      <div class="ah-card empty">{{ 'OWNER_NAV.NO_PAYMENTS' | translate }}</div>
    } @else {
      <div class="pay-list">
        @for (p of payments(); track p.id) {
          <article class="ah-card pay-card">
            <div>
              <strong>{{ p.listingTitle }}</strong>
              <p class="meta">
                {{ p.txRef }} · {{ p.amountEtb.toLocaleString() }} {{ p.currency }} · {{ p.periodDays }}d · {{ p.createdAtUtc | date:'mediumDate' }}
              </p>
            </div>
            <div class="actions">
              <span class="ah-badge">{{ p.status }}</span>
              @if (p.status === 'Pending' && p.checkoutUrl) {
                <a class="ah-btn ah-btn-primary" [href]="p.checkoutUrl">{{ 'OWNER_NAV.CONTINUE_PAYMENT' | translate }}</a>
              }
              <a class="ah-btn ah-btn-outline" [routerLink]="['/owner/listings', p.listingId, 'edit']">{{ 'COMMON.EDIT' | translate }}</a>
            </div>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .pay-list { display: flex; flex-direction: column; gap: var(--ah-space-3); margin-top: var(--ah-space-4); }
    .pay-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .actions { display: flex; gap: var(--ah-space-2); align-items: center; flex-wrap: wrap; }
    .empty { color: var(--ah-text-muted); text-align: center; margin-top: var(--ah-space-4); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-top: var(--ah-space-3); }
  `]
})
export class OwnerPaymentsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  readonly payments = signal<OwnerPaymentRecord[]>([]);
  readonly err = signal('');

  ngOnInit(): void {
    this.http.get<OwnerPaymentRecord[]>(`${API_CONFIG.baseUrl}/api/payments/my`).subscribe({
      next: (d) => this.payments.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load payments.')
    });
  }
}
