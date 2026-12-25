import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthService } from '../../core/services/auth.service';
import { ThemePreference, ThemeService } from '../../core/services/theme.service';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <div class="profile-grid">
      <section class="ah-card">
        <h1>{{ 'PAGES.PROFILE_TITLE' | translate }}</h1>
        <p class="subtitle">{{ 'PAGES.PROFILE_DESC' | translate }}</p>

        @if (profileMsg()) { <div class="alert-success">{{ profileMsg() }}</div> }
        @if (profileErr()) { <div class="alert-error">{{ profileErr() }}</div> }

        <form (ngSubmit)="saveProfile()" class="form-stack">
          <label class="field">
            <span>{{ 'AUTH.FULL_NAME' | translate }}</span>
            <input class="ah-input" type="text" name="fullName" [(ngModel)]="fullName" required />
          </label>

          <label class="field">
            <span>{{ 'AUTH.PREFERRED_LANG' | translate }}</span>
            <select class="ah-input" name="preferredLanguage" [(ngModel)]="preferredLanguage">
              <option value="en">English</option>
              <option value="am">አማርኛ (Amharic)</option>
            </select>
          </label>

          <label class="field">
            <span>{{ 'THEME.LABEL' | translate }}</span>
            <select class="ah-input" name="themePreference" [ngModel]="theme.preference()" (ngModelChange)="setTheme($event)">
              <option value="light">{{ 'THEME.LIGHT' | translate }}</option>
              <option value="dark">{{ 'THEME.DARK' | translate }}</option>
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

          <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SAVE' | translate }}</button>
        </form>
      </section>

      <section class="ah-card">
        <h2>{{ 'AUTH.CHANGE_PASSWORD' | translate }}</h2>
        @if (pwdMsg()) { <div class="alert-success">{{ pwdMsg() }}</div> }
        @if (pwdErr()) { <div class="alert-error">{{ pwdErr() }}</div> }

        <form (ngSubmit)="changePassword()" class="form-stack">
          <label class="field">
            <span>{{ 'AUTH.CURRENT_PASSWORD' | translate }}</span>
            <input class="ah-input" type="password" name="currentPassword" [(ngModel)]="currentPassword" required />
          </label>

          <label class="field">
            <span>{{ 'AUTH.NEW_PASSWORD' | translate }}</span>
            <input class="ah-input" type="password" name="newPassword" [(ngModel)]="newPassword" minlength="8" required />
          </label>

          <button class="ah-btn ah-btn-outline" type="submit">{{ 'AUTH.CHANGE_PASSWORD' | translate }}</button>
        </form>
      </section>
    </div>
  `,
  styles: [`
    .profile-grid { display: grid; gap: var(--ah-space-5); max-width: 760px; margin: var(--ah-space-5) auto; }
    .subtitle { color: var(--ah-text-muted); margin-bottom: var(--ah-space-4); }
    .form-stack { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-weight: 500; }
    .caps { display: flex; gap: var(--ah-space-4); flex-wrap: wrap; }
    .check { display: inline-flex; align-items: center; gap: var(--ah-space-2); cursor: pointer; }
    .alert-success { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    .alert-error { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class ProfileComponent implements OnInit {
  private readonly auth = inject(AuthService);
  protected readonly theme = inject(ThemeService);

  setTheme(pref: ThemePreference): void {
    this.theme.setPreference(pref);
  }

  fullName = '';
  preferredLanguage: 'en' | 'am' = 'en';
  isSeeker = true;
  isOwner = false;

  currentPassword = '';
  newPassword = '';

  readonly profileMsg = signal('');
  readonly profileErr = signal('');
  readonly pwdMsg = signal('');
  readonly pwdErr = signal('');

  ngOnInit(): void {
    this.auth.getProfile().subscribe({
      next: (u) => {
        this.fullName = u.fullName;
        this.preferredLanguage = u.preferredLanguage;
        this.isSeeker = u.isSeeker;
        this.isOwner = u.isOwner;
      }
    });
  }

  saveProfile(): void {
    this.profileMsg.set('');
    this.profileErr.set('');
    this.auth.updateProfile({
      fullName: this.fullName,
      preferredLanguage: this.preferredLanguage,
      isSeeker: this.isSeeker,
      isOwner: this.isOwner
    }).subscribe({
      next: () => {
        this.auth.setLanguage(this.preferredLanguage);
        this.profileMsg.set('Profile updated.');
      },
      error: (err) => this.profileErr.set(err?.error?.detail || 'Update failed.')
    });
  }

  changePassword(): void {
    this.pwdMsg.set('');
    this.pwdErr.set('');
    this.auth.changePassword({ currentPassword: this.currentPassword, newPassword: this.newPassword }).subscribe({
      next: () => {
        this.currentPassword = '';
        this.newPassword = '';
        this.pwdMsg.set('Password changed.');
      },
      error: (err) => this.pwdErr.set(err?.error?.detail || 'Password change failed.')
    });
  }
}
