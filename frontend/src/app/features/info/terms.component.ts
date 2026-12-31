import { Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-terms',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="ah-card info-card">
      <h1>{{ 'TERMS.TITLE' | translate }}</h1>
      <p>{{ 'TERMS.BODY_1' | translate }}</p>
      <p>{{ 'TERMS.BODY_2' | translate }}</p>
      <p>{{ 'TERMS.BODY_3' | translate }}</p>
      <p><strong>{{ 'TERMS.BODY_4' | translate }}</strong></p>
    </section>
  `,
  styles: [`.info-card { max-width: 780px; margin: var(--ah-space-5) auto; line-height: 1.7; }`]
})
export class TermsComponent {}
