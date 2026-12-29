import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="ah-card auth-card">
      @if (registeredEmail()) {
        <div class="congrats-box">
          <h1>{{ 'AUTH.CONGRATS_TITLE' | translate }}</h1>
          <p>{{ 'AUTH.CONGRATS_DESC' | translate }}</p>
          <p class="email-note">{{ registeredEmail() }}</p>
          <div class="congrats-actions">
            <a class="ah-btn ah-btn-primary" routerLink="/listings">{{ 'LANDING.BROWSE_LISTINGS' | translate }}</a>
            <a class="ah-btn ah-btn-outline" routerLink="/login">{{ 'NAV.LOGIN' | translate }}</a>
          </div>
        </div>
      } @else {
        <h1>{{ 'AUTH.REGISTER_TITLE' | translate }}</h1>
        <p class="subtitle">{{ 'PAGES.REGISTER_DESC' | translate }}</p>

        @if (errorMsg()) {
          <div class="alert-error">{{ errorMsg() }}</div>
        }

        <form (ngSubmit)="submit()" class="auth-form">
          <label class="field">
            <span>{{ 'AUTH.FULL_NAME' | translate }}</span>
            <input class="ah-input" type="text" name="fullName" [(ngModel)]="fullName" required />
          </label>

          <label class="field">
            <span>{{ 'AUTH.EMAIL' | translate }}</span>
            <input class="ah-input" type="email" name="email" [(ngModel)]="email" />
          </label>

          <label class="field">
            <span>{{ 'AUTH.PHONE' | translate }}</span>
            <input class="ah-input" type="tel" name="phone" [(ngModel)]="phone" />
          </label>

          <label class="field">
            <span>{{ 'AUTH.PASSWORD' | translate }}</span>
            <input class="ah-input" type="password" name="password" [(ngModel)]="password" minlength="8" required />
            <small class="hint">{{ 'AUTH.PASSWORD_HINT' | translate }}</small>
          </label>

          <label class="field">
            <span>{{ 'AUTH.PREFERRED_LANG' | translate }}</span>
            <select class="ah-input" name="preferredLanguage" [(ngModel)]="preferredLanguage">
              <option value="en">English</option>
              <option value="am">አማርኛ (Amharic)</option>
            </select>
          </label>

          <div class="caps">
            <label class="check">
              <input type="checkbox" name="isSeeker" [(ngModel)]="isSeeker" />
              <span>{{ 'AUTH.ROLE_SEEKER' | translate }}</span>
            </label>
            <label class="check">
              <input type="checkbox" name="isOwner" [(ngModel)]="isOwner" />
              <span>{{ 'AUTH.ROLE_OWNER' | translate }}</span>
            </label>
          </div>

          <label class="check">
            <input type="checkbox" name="acceptTerms" [(ngModel)]="acceptTerms" required />
            <span>{{ 'TERMS.AGREE_LABEL' | translate }} <a routerLink="/terms" target="_blank">{{ 'TERMS.TITLE' | translate }}</a></span>
          </label>

          <button class="ah-btn ah-btn-primary" type="submit" [disabled]="loading()">
            {{ (loading() ? 'COMMON.LOADING' : 'NAV.REGISTER') | translate }}
          </button>
        </form>

        <p class="switch-link">
          {{ 'AUTH.HAVE_ACCOUNT' | translate }}
          <a routerLink="/login">{{ 'NAV.LOGIN' | translate }}</a>
        </p>
      }
    </section>
  `,
  styles: [`
    .auth-card { max-width: 480px; margin: var(--ah-space-6) auto; }
    .subtitle { color: var(--ah-text-muted); margin-bottom: var(--ah-space-4); }
    .auth-form { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-weight: 500; }
    .hint { color: var(--ah-text-muted); font-size: 0.75rem; font-weight: 400; }
    .caps { display: flex; gap: var(--ah-space-4); flex-wrap: wrap; padding: var(--ah-space-2) 0; }
    .check { display: inline-flex; align-items: center; gap: var(--ah-space-2); cursor: pointer; }
    .alert-error {
      background: var(--ah-error-bg); color: var(--ah-error);
      padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-4);
    }
    .congrats-box { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .email-note { font-weight: 600; color: var(--ah-primary); margin: 0; }
    .congrats-actions { display: flex; gap: var(--ah-space-2); flex-wrap: wrap; margin-top: var(--ah-space-2); }
    .switch-link { margin-top: var(--ah-space-4); color: var(--ah-text-muted); font-size: 0.9rem; }
    .switch-link a { color: var(--ah-primary); font-weight: 600; }
  `]
})
export class RegisterComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  fullName = '';
  email = '';
  phone = '';
  password = '';
  preferredLanguage: 'en' | 'am' = 'en';
  isSeeker = true;
  isOwner = false;
  acceptTerms = false;

  readonly loading = signal(false);
  readonly errorMsg = signal('');
  readonly registeredEmail = signal<string | null>(null);

  submit(): void {
    this.errorMsg.set('');
    if (!this.acceptTerms) {
      this.errorMsg.set('Please agree to the Terms of Use before registering.');
      return;
    }
    const cleanEmail = this.email.trim();
    const cleanPhone = this.phone.trim();

    if (!cleanEmail && !cleanPhone) {
      this.errorMsg.set('Provide at least an email or phone number.');
      return;
    }
    if (!this.isSeeker && !this.isOwner) {
      this.errorMsg.set('Select at least one capability (Seeker or Owner).');
      return;
    }
    if (this.password.length < 8 || !/[A-Za-z]/.test(this.password) || !/\d/.test(this.password)) {
      this.errorMsg.set('Password must be at least 8 characters and include at least one letter and one number.');
      return;
    }

    this.loading.set(true);
    this.auth.register({
      fullName: this.fullName.trim(),
      email: cleanEmail || undefined,
      phone: cleanPhone || undefined,
      password: this.password,
      preferredLanguage: this.preferredLanguage,
      isSeeker: this.isSeeker,
      isOwner: this.isOwner
    }).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (cleanEmail && !res.accessToken) {
          this.router.navigate(['/verify-email'], { queryParams: { email: cleanEmail } });
          return;
        }
        if (!cleanEmail && cleanPhone && !res.accessToken) {
          this.router.navigate(['/verify-phone'], { queryParams: { phone: cleanPhone } });
          return;
        }
        this.registeredEmail.set(cleanEmail || cleanPhone);
      },
      error: (err) => {
        this.loading.set(false);
        if (err?.status === 0) {
          this.errorMsg.set('Cannot reach server (http://localhost:5050). Make sure the backend API is running.');
          return;
        }
        if (err?.status === 429) {
          this.errorMsg.set('Too many requests. Please wait a minute and try again.');
          return;
        }
        const validationErrors = err?.error?.errors
          ? Object.values(err.error.errors).flat().join(' ')
          : null;
        this.errorMsg.set(err?.error?.detail || err?.error?.title || err?.error?.error || validationErrors || `Registration failed (HTTP ${err?.status || 'error'}).`);
      }
    });
  }
}
