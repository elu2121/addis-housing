import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-verify-email',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="ah-card auth-card">
      <h1>{{ 'AUTH.VERIFY_EMAIL_TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'AUTH.VERIFY_EMAIL_DESC' | translate }}</p>

      @if (msg()) { <div class="alert-success">{{ msg() }}</div> }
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

        <button class="ah-btn ah-btn-primary" type="submit" [disabled]="loading()">
          {{ (loading() ? 'COMMON.LOADING' : 'AUTH.VERIFY_BTN') | translate }}
        </button>

        <button class="ah-btn ah-btn-outline" type="button" (click)="resend()" [disabled]="loading()">
          {{ 'AUTH.RESEND_CODE' | translate }}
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
    .alert-success { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4); }
    .alert-error { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4); }
    .switch-link { margin-top: var(--ah-space-4); }
    .switch-link a { color: var(--ah-primary); font-weight: 600; }
  `]
})
export class VerifyEmailComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  email = '';
  otp = '';
  readonly loading = signal(false);
  readonly msg = signal('');
  readonly err = signal('');

  ngOnInit(): void {
    this.email = this.route.snapshot.queryParamMap.get('email') ?? '';
  }

  submit(): void {
    this.msg.set('');
    this.err.set('');
    this.loading.set(true);
    this.auth.verifyEmail(this.email.trim(), this.otp.trim()).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/']);
      },
      error: (e) => {
        this.loading.set(false);
        this.err.set(e?.error?.detail || 'Verification failed.');
      }
    });
  }

  resend(): void {
    this.msg.set('');
    this.err.set('');
    this.auth.resendVerification(this.email.trim()).subscribe({
      next: () => this.msg.set('Verification code sent.'),
      error: (e) => this.err.set(e?.error?.detail || 'Could not resend code.')
    });
  }
}
