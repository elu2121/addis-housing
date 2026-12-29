import { Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-faq',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="ah-card info-card">
      <h1>{{ 'FAQ.TITLE' | translate }}</h1>
      <details open>
        <summary><strong>{{ 'FAQ.Q1' | translate }}</strong></summary>
        <p>{{ 'FAQ.A1' | translate }}</p>
      </details>
      <details>
        <summary><strong>{{ 'FAQ.Q2' | translate }}</strong></summary>
        <p>{{ 'FAQ.A2' | translate }}</p>
      </details>
      <details>
        <summary><strong>{{ 'FAQ.Q3' | translate }}</strong></summary>
        <p>{{ 'FAQ.A3' | translate }}</p>
      </details>
      <details>
        <summary><strong>{{ 'FAQ.Q4' | translate }}</strong></summary>
        <p>{{ 'FAQ.A4' | translate }}</p>
      </details>
    </section>
  `,
  styles: [`
    .info-card { max-width: 780px; margin: var(--ah-space-5) auto; line-height: 1.7; display: flex; flex-direction: column; gap: var(--ah-space-3); }
    details { border-bottom: 1px solid var(--ah-border); padding-bottom: var(--ah-space-2); }
    summary { cursor: pointer; }
  `]
})
export class FaqComponent {}
