import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-admin-money-hub',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="hub">
      <header class="hub-head">
        <div>
          <h1>{{ auth.currentLang() === 'am' ? 'ገንዘብ' : 'Money' }}</h1>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'ክፍያዎችን፣ የአገልግሎት ዋጋዎችን እና ምልክት የተደረገባቸውን ዋጋዎች ያስተዳድሩ።' : 'Manage fees, payments, and flagged prices.' }}</p>
        </div>
      </header>

      <div class="hub-grid">
        <a class="ah-card hub-card" routerLink="/admin/fees">
          <h2>{{ auth.currentLang() === 'am' ? 'ክፍያዎች እና ዋጋ' : 'Fees & Pricing' }}</h2>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'የኪራይና የሽያጭ ክፍያዎችን፣ ተጨማሪ አገልግሎቶችን፣ ቅናሾችን እና የደላላ ክፍያን ያስተካክሉ።' : 'Edit rent and sale fees, Featured and Premium extras, discounts, and agent surcharge.' }}</p>
          <span class="hub-link">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }} →</span>
        </a>

        <a class="ah-card hub-card" routerLink="/admin/payments">
          <h2>{{ auth.currentLang() === 'am' ? 'ክፍያዎች' : 'Payments' }}</h2>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'የተጠቃሚዎችን ክፍያዎች፣ ሁኔታ እና ጠቅላላ የሙከራ ገቢ ይመልከቱ።' : 'View user payments, status filters, and total demo income.' }}</p>
          <span class="hub-link">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }} →</span>
        </a>

        <a class="ah-card hub-card" routerLink="/admin/flagged-prices">
          <h2>{{ auth.currentLang() === 'am' ? 'ምልክት የተደረገባቸው ዋጋዎች' : 'Flagged Prices' }}</h2>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'ከገበያ ዋጋ በላይ የሆኑ ቤቶችን እና ምክንያቱን ይመልከቱ።' : 'Review houses flagged for unusual prices and see why they were flagged.' }}</p>
          <span class="hub-link">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }} →</span>
        </a>
      </div>
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .hub-head h1 { margin: 0 0 4px; }
    .hub-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-3); }
    .hub-card { text-align: left; text-decoration: none; color: inherit; display: flex; flex-direction: column; gap: 8px; border: 1px solid var(--ah-border); }
    .hub-card:hover { border-color: var(--ah-accent, #C5A46D); }
    .hub-card h2 { margin: 0; font-size: 1.15rem; }
    .hub-link { font-weight: 700; color: var(--ah-primary); margin-top: auto; }
    .muted { color: var(--ah-text-muted); margin: 0; }
  `]
})
export class AdminMoneyHubComponent {
  protected readonly auth = inject(AuthService);
}
