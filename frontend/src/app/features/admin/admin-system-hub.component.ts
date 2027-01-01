import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-admin-system-hub',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="hub">
      <header class="hub-head">
        <div>
          <h1>{{ auth.currentLang() === 'am' ? 'ስርዓት' : 'System' }}</h1>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'የስርዓት መዝገብ እና የአስተዳዳሪ መገለጫን ይመልከቱ።' : 'Access the system audit log and your Admin profile.' }}</p>
        </div>
      </header>

      <div class="hub-grid">
        <a class="ah-card hub-card" routerLink="/admin/system-log">
          <h2>{{ auth.currentLang() === 'am' ? 'የስርዓት መዝገብ' : 'System Log' }}</h2>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'ሁሉንም የአስተዳዳሪ እና የስርዓት እንቅስቃሴዎች ይመልከቱ።' : 'Review read-only audit log entries with search and filters.' }}</p>
          <span class="hub-link">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }} →</span>
        </a>

        <a class="ah-card hub-card" routerLink="/profile">
          <h2>{{ auth.currentLang() === 'am' ? 'የአስተዳዳሪ መገለጫ' : 'Admin Profile' }}</h2>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'የእርስዎን ስም፣ ኢሜይል፣ ስልክ እና የይለፍ ቃል ያዘምኑ።' : 'View your profile information and change your password securely.' }}</p>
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
export class AdminSystemHubComponent {
  protected readonly auth = inject(AuthService);
}
