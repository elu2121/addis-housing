import { DatePipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface AdminPaymentItem {
  id: string;
  txRef: string;
  ownerName: string;
  listingTitle: string;
  amountEtb: number;
  currency: string;
  status: string;
  periodDays: number;
  isRenewal: boolean;
  paymentLabel: string;
  createdAtUtc: string;
}

@Component({
  selector: 'app-admin-payments',
  standalone: true,
  imports: [DatePipe, FormsModule, TranslatePipe],
  template: `
    <section>
      <h1>{{ 'ADMIN_NAV.PAYMENTS' | translate }}</h1>

      <form class="ah-card filters" (ngSubmit)="load()">
        <label class="field">
          <span>{{ 'ANALYTICS.FROM' | translate }}</span>
          <input class="ah-input" type="date" name="from" [(ngModel)]="from" />
        </label>
        <label class="field">
          <span>{{ 'ANALYTICS.TO' | translate }}</span>
          <input class="ah-input" type="date" name="to" [(ngModel)]="to" />
        </label>
        <label class="field">
          <span>Status</span>
          <select class="ah-input" name="status" [(ngModel)]="status">
            <option value="">{{ 'LISTINGS.ALL' | translate }}</option>
            <option value="Paid">Paid</option>
            <option value="Pending">Pending</option>
            <option value="Failed">Failed</option>
          </select>
        </label>
        <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SEARCH' | translate }}</button>
      </form>

      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (items().length === 0) {
        <div class="ah-card empty">{{ 'OWNER_NAV.NO_PAYMENTS' | translate }}</div>
      } @else {
        <div class="ah-card table-wrap">
          <table>
            <thead>
              <tr>
                <th>TxRef</th>
                <th>Owner</th>
                <th>Listing</th>
                <th>Amount</th>
                <th>Status</th>
                <th>Date</th>
              </tr>
            </thead>
            <tbody>
              @for (p of items(); track p.id) {
                <tr>
                  <td>{{ p.txRef }}</td>
                  <td>{{ p.ownerName }}</td>
                  <td>{{ p.listingTitle }}</td>
                  <td>{{ p.amountEtb.toLocaleString() }} {{ p.currency }} <small>({{ p.paymentLabel }})</small></td>
                  <td><span class="ah-badge">{{ p.status }}</span></td>
                  <td>{{ p.createdAtUtc | date:'mediumDate' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>
  `,
  styles: [`
    .filters { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); align-items: end; margin: var(--ah-space-3) 0 var(--ah-space-4); }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
    th, td { text-align: left; padding: 10px 8px; border-bottom: 1px solid var(--ah-border); }
    .empty { color: var(--ah-text-muted); text-align: center; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class AdminPaymentsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  from = '';
  to = '';
  status = '';
  readonly items = signal<AdminPaymentItem[]>([]);
  readonly err = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    let params = new HttpParams();
    if (this.from) params = params.set('from', this.from);
    if (this.to) params = params.set('to', this.to);
    if (this.status) params = params.set('status', this.status);
    this.err.set('');
    this.http.get<AdminPaymentItem[]>(`${API_CONFIG.baseUrl}/api/admin/payments`, { params }).subscribe({
      next: (d) => this.items.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load payments.')
    });
  }
}
