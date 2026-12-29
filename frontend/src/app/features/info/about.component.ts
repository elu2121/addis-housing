import { Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-about',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="ah-card info-card">
      <h1>{{ 'NAV.ABOUT' | translate }}</h1>
      <p>{{ 'ABOUT.BODY' | translate }}</p>
    </section>
  `,
  styles: [`.info-card { max-width: 760px; margin: var(--ah-space-5) auto; line-height: 1.7; }`]
})
export class AboutComponent {}
