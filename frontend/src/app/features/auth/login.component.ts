import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="ah-card auth-card">
      <h1>{{ 'AUTH.LOGIN_TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'PAGES.LOGIN_DESC' | translate }}</p>

      @if (returnUrl()) {
        <div class="alert-info">{{ 'AUTH.LOGIN_TO_SEE_DETAILS' | translate }}</div>
      }
      @if (resetSuccess()) {
        <div class="alert-success">{{ 'AUTH.RESET_SUCCESS' | translate }}</div>
      }
      @if (errorMsg()) {
        <div class="alert-error">{{ errorMsg() }}</div>
      }

      <form (ngSubmit)="submit()" class="auth-form">
        <label class="field">
          <span>{{ 'AUTH.IDENTIFIER' | translate }}</span>
          <input class="ah-input" type="text" name="identifier" [(ngModel)]="identifier" required />
        </label>

        <label class="field">
          <span>{{ 'AUTH.PASSWORD' | translate }}</span>
          <input class="ah-input" type="password" name="password" [(ngModel)]="password" required />
        </label>

        <div class="forgot-row">
          <a routerLink="/forgot-password">{{ 'AUTH.FORGOT_PASSWORD' | translate }}</a>
        </div>

        <button class="ah-btn ah-btn-primary" type="submit" [disabled]="loading()">
          {{ (loading() ? 'COMMON.LOADING' : 'NAV.LOGIN') | translate }}
        </button>
      </form>

      <p class="switch-link">
        {{ 'AUTH.NO_ACCOUNT' | translate }}
        <a routerLink="/register" [queryParams]="returnUrl() ? { returnUrl: returnUrl() } : null">{{ 'NAV.REGISTER' | translate }}</a>
      </p>
    </section>
  `,
  styles: [`
    .auth-card { max-width: 440px; margin: var(--ah-space-6) auto; }
    .subtitle { color: var(--ah-text-muted); margin-bottom: var(--ah-space-4); }
    .auth-form { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-weight: 500; }
    .forgot-row { text-align: right; font-size: 0.875rem; }
    .forgot-row a { color: var(--ah-primary); font-weight: 500; text-decoration: none; }
    .alert-info {
      background: var(--ah-info-bg); color: var(--ah-info);
      padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4);
    }
    .alert-success {
      background: var(--ah-success-bg); color: var(--ah-success);
      padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4);
    }
    .alert-error {
      background: var(--ah-error-bg); color: var(--ah-error);
      padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4);
    }
    .switch-link { margin-top: var(--ah-space-4); color: var(--ah-text-muted); font-size: 0.9rem; }
    .switch-link a { color: var(--ah-primary); font-weight: 600; }
  `]
})
export class LoginComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  identifier = '';
  password = '';
  readonly loading = signal(false);
  readonly errorMsg = signal('');
  readonly resetSuccess = signal(false);
  readonly returnUrl = signal('');

  ngOnInit(): void {
    this.resetSuccess.set(this.route.snapshot.queryParamMap.get('reset') === '1');
    this.returnUrl.set(this.route.snapshot.queryParamMap.get('returnUrl') ?? '');
  }

  submit(): void {
    this.errorMsg.set('');
    this.loading.set(true);
    this.auth.login({ identifier: this.identifier, password: this.password }).subscribe({
      next: () => {
        this.loading.set(false);
        const target = this.returnUrl()
          || (this.auth.isAdmin() ? '/admin' : this.auth.isChecker() ? '/checker' : '/');
        this.router.navigateByUrl(target);
      },
      error: (err) => {
        this.loading.set(false);
        if (err?.status === 403 && this.identifier.includes('@')) {
          this.router.navigate(['/verify-email'], { queryParams: { email: this.identifier.trim() } });
          return;
        }
        if (err?.status === 403 && !this.identifier.includes('@')) {
          this.router.navigate(['/verify-phone'], { queryParams: { phone: this.identifier.trim() } });
          return;
        }
        this.errorMsg.set(err?.error?.detail || 'Invalid credentials.');
      }
    });
  }
}
