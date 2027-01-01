import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-admin-reports-analysis-hub',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="hub">
      <header class="hub-head">
        <div>
          <h1>{{ auth.currentLang() === 'am' ? 'ሪፖርቶች እና ትንታኔ' : 'Reports & Analysis' }}</h1>
          <p class="muted">{{ auth.currentLang() === 'am' ? 'የአዲስ ሃውሲንግ አፈጻጸምን እና የስራ እንቅስቃሴዎችን በዝርዝር ሪፖርቶች ይከታተሉ።' : 'Monitor Addis Housing performance, platform activity, and business operations through detailed reports.' }}</p>
        </div>
      </header>

      <div class="hub-grid">
        @for (card of cards; track card.route) {
          <a class="ah-card hub-card" [routerLink]="card.route">
            <h2>{{ auth.currentLang() === 'am' ? card.titleAm : card.titleEn }}</h2>
            <p class="muted">{{ auth.currentLang() === 'am' ? card.descAm : card.descEn }}</p>
            <span class="hub-link">{{ auth.currentLang() === 'am' ? 'ክፈት' : 'Open' }} →</span>
          </a>
        }
      </div>
    </section>
  `,
  styles: [`
    .hub { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .hub-head h1 { margin: 0 0 4px; }
    .hub-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: var(--ah-space-3); }
    .hub-card { text-align: left; text-decoration: none; color: inherit; display: flex; flex-direction: column; gap: 8px; border: 1px solid var(--ah-border); }
    .hub-card:hover { border-color: var(--ah-accent, #C5A46D); }
    .hub-card h2 { margin: 0; font-size: 1.1rem; }
    .hub-link { font-weight: 700; color: var(--ah-primary); margin-top: auto; }
    .muted { color: var(--ah-text-muted); margin: 0; }
  `]
})
export class AdminReportsAnalysisHubComponent {
  protected readonly auth = inject(AuthService);

  readonly cards = [
    {
      route: '/admin/analytics/property',
      titleEn: 'Property Reports',
      titleAm: 'የቤት ሪፖርቶች',
      descEn: 'Analyze property listings, publication status, property types, and listing activity.',
      descAm: 'የቤት ዝርዝሮችን፣ የህትመት ሁኔታን እና የቤት ዓይነቶችን ይተንትኑ።'
    },
    {
      route: '/admin/analytics/income',
      titleEn: 'Income Reports',
      titleAm: 'የገቢ ሪፖርቶች',
      descEn: 'Analyze platform demo income and payment transactions.',
      descAm: 'የሙከራ ገቢን እና የክፍያ ግብይቶችን ይተንትኑ።'
    },
    {
      route: '/admin/analytics/users',
      titleEn: 'User Reports',
      titleAm: 'የተጠቃሚ ሪፖርቶች',
      descEn: 'Analyze registered users, user growth, and platform activity.',
      descAm: 'የተመዘገቡ ተጠቃሚዎችን እና የመለያ ሁኔታን ይተንትኑ።'
    },
    {
      route: '/admin/analytics/checkers',
      titleEn: 'Checker Performance',
      titleAm: 'የአረጋጋጭ አፈጻጸም',
      descEn: 'Monitor Checker workloads, inspections, and performance.',
      descAm: 'የአረጋጋጮችን የስራ ጫና እና ምርመራዎችን ይከታተሉ።'
    },
    {
      route: '/admin/analytics/posters',
      titleEn: 'Listing Poster Reports',
      titleAm: 'የአስመዝጋቢ ሪፖርቶች',
      descEn: 'Analyze listings posted by Owners, Agents, and Trusted Organizations.',
      descAm: 'በባለቤቶች፣ ደላሎች እና የታመኑ ድርጅቶች የተለጠፉ ቤቶችን ይተንትኑ።'
    },
    {
      route: '/admin/analytics/registry',
      titleEn: 'Registry Verification Reports',
      titleAm: 'የምዝገባ ማረጋገጫ ሪፖርቶች',
      descEn: 'Analyze property registry verification results from the simulated registry system.',
      descAm: 'ከሙከራ የቤት ምዝገባ ስርዓት የተገኙ ውጤቶችን ይተንትኑ።'
    },
    {
      route: '/admin/analytics/complaints',
      titleEn: 'Complaints Reports',
      titleAm: 'የቅሬታ ሪፖርቶች',
      descEn: 'Analyze user complaints and their resolution status.',
      descAm: 'የተጠቃሚ ቅሬታዎችን እና የመፍትሄ ሁኔታን ይተንትኑ።'
    }
  ];
}
