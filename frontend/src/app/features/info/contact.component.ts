import { Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-contact',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="ah-container" style="padding: var(--ah-space-5) var(--ah-space-4); max-width: 760px;">
      <div class="ah-card" style="padding: var(--ah-space-5);">
        <h1>{{ 'CONTACT.TITLE' | translate }}</h1>
        <p>{{ 'CONTACT.BODY' | translate }}</p>
        <p><strong>{{ 'CONTACT.LOCATION' | translate }}:</strong> Addis Ababa, Ethiopia</p>
        <p><strong>{{ 'CONTACT.EMAIL' | translate }}:</strong> support@addishousing.example</p>
      </div>
    </section>
  `
})
export class ContactComponent {}
