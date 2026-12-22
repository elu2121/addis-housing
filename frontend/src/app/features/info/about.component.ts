import { Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-about',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="ah-container" style="padding: var(--ah-space-5) var(--ah-space-4); max-width: 760px;">
      <div class="ah-card" style="padding: var(--ah-space-5);">
        <h1>{{ 'ABOUT.TITLE' | translate }}</h1>
        <p>{{ 'ABOUT.BODY' | translate }}</p>
      </div>
    </section>
  `
})
export class AboutComponent {}
