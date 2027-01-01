import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-admin-problems-hub',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="hub">
      <header class="hub-head">
        <div>
          <h1>{{ auth.currentLang() === 'am' ? 'ችግሮች' : 'Problems' }}</h1>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'የተጠቃሚ ቅሬታዎችን እና ከአረጋጋጮች ጋር የተያያዙ ችግሮችን ያስተዳድሩ።' : 'Manage user complaints and checker-related problems.' }}</p>
        </div>
      </header>

      <div class="hub-grid">
        <a class="ah-card hub-card" routerLink="/admin/reports">
          <h2>{{ auth.currentLang() === 'am' ? 'የተጠቃሚ ቅሬታዎች' : 'User Complaints' }}</h2>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'ተጠቃሚዎች ስለ ቤቶች፣ ዋጋዎች እና አጠራጣሪ ድርጊቶች ያቀረቧቸውን ቅሬታዎች ይገምግሙ።' : 'Review and resolve complaints submitted by platform users about listings, users, payments, or other platform-related issues.' }}</p>
          <span class="hub-link">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }} →</span>
        </a>

        <a class="ah-card hub-card" routerLink="/admin/checker-problems">
          <h2>{{ auth.currentLang() === 'am' ? 'የአረጋጋጭ ችግሮች' : 'Checker Problems' }}</h2>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'ከምርመራ መዘግየት፣ ስነ-ምግባር እና ምደባ ጋር የተያያዙ ችግሮችን ይመልከቱ።' : 'Review and manage problems involving property inspections, checker conduct, delays, and assignments.' }}</p>
          <span class="hub-link">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }} →</span>
        </a>
      </div>
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .hub-head h1 { margin: 0 0 4px; }
    .hub-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: var(--ah-space-3); }
    .hub-card { text-align: left; text-decoration: none; color: inherit; display: flex; flex-direction: column; gap: 8px; border: 1px solid var(--ah-border); }
    .hub-card:hover { border-color: var(--ah-accent, #C5A46D); }
    .hub-card h2 { margin: 0; font-size: 1.15rem; }
    .hub-link { font-weight: 700; color: var(--ah-primary); margin-top: auto; }
    .muted { color: var(--ah-text-muted); margin: 0; }
  `]
})
export class AdminProblemsHubComponent {
  protected readonly auth = inject(AuthService);
}
