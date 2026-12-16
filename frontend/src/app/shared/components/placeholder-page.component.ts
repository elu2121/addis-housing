import { Component, Input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-placeholder-page',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="ah-card placeholder-card">
      <h1>{{ titleKey | translate }}</h1>
      <p class="subtitle">{{ descKey | translate }}</p>
    </section>
  `,
  styles: [`
    .placeholder-card {
      max-width: 720px;
      margin: var(--ah-space-6) auto;
    }
    .subtitle {
      margin: 0;
      color: var(--ah-text-muted);
    }
  `]
})
export class PlaceholderPageComponent {
  @Input() titleKey = '';
  @Input() descKey = '';
}
