import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="ah-card auth-card">
      <h1>{{ 'AUTH.FORGOT_PASSWORD' | translate }}</h1>
      <p class="subtitle">{{ 'AUTH.FORGOT_DESC' | translate }}</p>

      @if (err()) { <div class="alert-error">{{ err() }}</div> }

      <form (ngSubmit)="submit()" class="auth-form">
        <label class="field">
          <span>{{ 'AUTH.EMAIL' | translate }}</span>
          <input class="ah-input" type="email" name="email" [(ngModel)]="email" required />
        </label>

        <button class="ah-btn ah-btn-primary" type="submit" [disabled]="loading()">
          {{ (loading() ? 'COMMON.LOADING' : 'AUTH.SEND_OTP') | translate }}
        </button>
      </form>

      <p class="switch-link"><a routerLink="/login">{{ 'NAV.LOGIN' | translate }}</a></p>
    </section>
  `,
  styles: [`
    .auth-card { max-width: 440px; margin: var(--ah-space-6) auto; }
    .subtitle { color: var(--ah-text-muted); margin-bottom: var(--ah-space-4); }
    .auth-form { display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-weight: 500; }
    .alert-error { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4); }
    .switch-link { margin-top: var(--ah-space-4); }
    .switch-link a { color: var(--ah-primary); font-weight: 600; }
  `]
})
export class ForgotPasswordComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  email = '';
  readonly loading = signal(false);
  readonly err = signal('');

  submit(): void {
    this.err.set('');
    this.loading.set(true);
    this.auth.forgotPassword(this.email.trim()).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/reset-password'], { queryParams: { email: this.email.trim() } });
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || 'Request failed.');
      }
    });
  }
}
