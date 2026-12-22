import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-contact',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="ah-container" style="padding: var(--ah-space-5) var(--ah-space-4); max-width: 760px;">
      <div class="ah-card" style="padding: var(--ah-space-5); display: flex; flex-direction: column; gap: var(--ah-space-4);">
        <div>
          <h1 style="margin: 0 0 var(--ah-space-2);">{{ 'CONTACT.TITLE' | translate }}</h1>
          <p style="margin: 0; color: var(--ah-text-muted);">{{ 'CONTACT.BODY' | translate }}</p>
        </div>

        <div style="padding: var(--ah-space-3); border: 1px solid var(--ah-border); border-radius: var(--ah-radius-sm); font-size: 0.9rem;">
          <p style="margin: 0 0 var(--ah-space-1);"><strong>{{ 'CONTACT.LOCATION' | translate }}:</strong> Addis Ababa, Ethiopia (Placeholder)</p>
          <p style="margin: 0;"><strong>{{ 'CONTACT.EMAIL' | translate }}:</strong> support@addishousing.example (Placeholder)</p>
        </div>

        @if (msg()) {
          <div style="background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm);">
            {{ msg() }}
          </div>
        }
        @if (err()) {
          <div style="background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm);">
            {{ err() }}
          </div>
        }

        <form (ngSubmit)="submit()" style="display: flex; flex-direction: column; gap: var(--ah-space-3);">
          <label style="display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem;">
            <span>{{ 'CONTACT.NAME' | translate }}</span>
            <input class="ah-input" type="text" name="name" maxlength="150" [(ngModel)]="name" required />
          </label>

          <label style="display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem;">
            <span>{{ 'CONTACT.CONTACT_INFO' | translate }}</span>
            <input class="ah-input" type="text" name="contactInfo" maxlength="200" [(ngModel)]="contactInfo" required />
          </label>

          <label style="display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem;">
            <span>{{ 'CONTACT.SUBJECT' | translate }}</span>
            <select class="ah-input" name="subject" [(ngModel)]="subject">
              <option value="General">General</option>
              <option value="Payment">Payment</option>
              <option value="Listing problem">Listing problem</option>
              <option value="Report a user">Report a user</option>
              <option value="Partnership">Partnership</option>
            </select>
          </label>

          <label style="display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem;">
            <span>{{ 'CONTACT.MESSAGE' | translate }}</span>
            <textarea class="ah-input" name="message" rows="5" maxlength="2000" [(ngModel)]="message" required></textarea>
          </label>

          <!-- Honeypot field -->
          <input type="text" name="website" [(ngModel)]="website" tabindex="-1" autocomplete="off" style="display: none;" aria-hidden="true" />

          <button class="ah-btn ah-btn-primary" type="submit" [disabled]="submitting()" style="align-self: flex-start;">
            {{ 'COMMON.SUBMIT' | translate }}
          </button>
        </form>
      </div>
    </section>
  `
})
export class ContactComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  name = '';
  contactInfo = '';
  subject = 'General';
  message = '';
  website = '';

  readonly submitting = signal(false);
  readonly msg = signal('');
  readonly err = signal('');

  ngOnInit(): void {
    const user = this.auth.currentUser();
    if (user) {
      this.name = user.fullName || '';
      this.contactInfo = user.email || user.phone || '';
    }
  }

  submit(): void {
    this.msg.set('');
    this.err.set('');
    this.submitting.set(true);

    this.http.post<{ message: string }>(`${API_CONFIG.baseUrl}/api/contact`, {
      name: this.name,
      contactInfo: this.contactInfo,
      subject: this.subject,
      message: this.message,
      website: this.website
    }).subscribe({
      next: (res) => {
        this.submitting.set(false);
        this.msg.set(res?.message || 'Your message has been received.');
        this.message = '';
      },
      error: (e) => {
        this.submitting.set(false);
        this.err.set(e?.error?.detail || 'Could not send message. Please try again later.');
      }
    });
  }
}
