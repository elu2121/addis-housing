import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="ah-card auth-card">
      <h1>{{ 'AUTH.RESET_TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'AUTH.RESET_DESC' | translate }}</p>

      @if (err()) { <div class="alert-error">{{ err() }}</div> }

      <form (ngSubmit)="submit()" class="auth-form">
        <label class="field">
          <span>{{ 'AUTH.EMAIL' | translate }}</span>
          <input class="ah-input" type="email" name="email" [(ngModel)]="email" required />
        </label>

        <label class="field">
          <span>{{ 'AUTH.OTP_CODE' | translate }}</span>
          <input class="ah-input" type="text" name="otp" [(ngModel)]="otp" maxlength="6" minlength="6" required />
        </label>

        <label class="field">
          <span>{{ 'AUTH.NEW_PASSWORD' | translate }}</span>
          <input class="ah-input" type="password" name="newPassword" [(ngModel)]="newPassword" minlength="8" required />
        </label>

        <button class="ah-btn ah-btn-primary" type="submit" [disabled]="loading()">
          {{ (loading() ? 'COMMON.LOADING' : 'AUTH.RESET_BTN') | translate }}
        </button>
      </form>

      <p class="switch-link"><a routerLink="/login">{{ 'NAV.LOGIN' | translate }}</a></p>
    </section>
  `,
  styles: [`
    .auth-card { max-width: 440px; margin: var(--ah-space-6) auto; }
    .subtitle { color: var(--ah-text-muted); margin-bottom: var(--ah-space-4); }
    .auth-form { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-weight: 500; }
    .alert-error { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4); }
    .switch-link { margin-top: var(--ah-space-4); }
    .switch-link a { color: var(--ah-primary); font-weight: 600; }
  `]
})
export class ResetPasswordComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  email = '';
  otp = '';
  newPassword = '';
  readonly loading = signal(false);
  readonly err = signal('');

  ngOnInit(): void {
    this.email = this.route.snapshot.queryParamMap.get('email') ?? '';
  }

  submit(): void {
    this.err.set('');
    this.loading.set(true);
    this.auth.resetPassword(this.email.trim(), this.otp.trim(), this.newPassword).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/login'], { queryParams: { reset: '1' } });
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || 'Password reset failed.');
      }
    });
  }
}
