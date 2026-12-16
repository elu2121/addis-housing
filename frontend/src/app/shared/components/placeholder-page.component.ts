import { Component, Input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-placeholder-page',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <section class="placeholder-card">
      <h1>{{ titleKey | translate }}</h1>
      <p>{{ descKey | translate }}</p>
    </section>
  `,
  styles: [`
    .placeholder-card {
      background: #fff;
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 1.5rem;
      max-width: 720px;
      margin: 2rem auto;
    }
    h1 { margin: 0 0 0.5rem; font-size: 1.5rem; color: #0f172a; }
    p { margin: 0; color: #475569; }
  `]
})
export class PlaceholderPageComponent {
  @Input() titleKey = '';
  @Input() descKey = '';
}
