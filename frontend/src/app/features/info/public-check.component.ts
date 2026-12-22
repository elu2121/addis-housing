import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface PublicCheckResult {
  listingId: string;
  checkedByAddisHousing: boolean;
  checkedDateUtc?: string | null;
  isAvailable: boolean;
  availabilityConfirmedAtUtc?: string | null;
}

@Component({
  selector: 'app-public-check',
  standalone: true,
  imports: [DatePipe, FormsModule, TranslatePipe],
  template: `
    <section class="ah-container" style="padding: var(--ah-space-5) var(--ah-space-4); max-width: 600px;">
      <div class="ah-card" style="padding: var(--ah-space-5); display: flex; flex-direction: column; gap: var(--ah-space-4);">
        <div>
          <h1 style="margin: 0 0 var(--ah-space-1);">{{ 'CHECK_PAGE.TITLE' | translate }}</h1>
          <p style="margin: 0; color: var(--ah-text-muted);">{{ 'CHECK_PAGE.SUBTITLE' | translate }}</p>
        </div>

        <form (ngSubmit)="check()" style="display: flex; gap: var(--ah-space-2); flex-wrap: wrap;">
          <input class="ah-input" style="flex: 1; min-width: 220px;" type="text" name="listingCode" [(ngModel)]="listingCode" [placeholder]="'CHECK_PAGE.PLACEHOLDER' | translate" required />
          <button class="ah-btn ah-btn-primary" type="submit" [disabled]="loading()">
            {{ 'CHECK_PAGE.BTN' | translate }}
          </button>
        </form>

        @if (error()) {
          <div style="background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm);">
            {{ error() }}
          </div>
        }

        @if (result(); as r) {
          <div style="border-top: 1px solid var(--ah-border); padding-top: var(--ah-space-3); display: grid; gap: var(--ah-space-2);">
            <p style="margin: 0;">
              <strong>{{ 'CHECK_PAGE.CHECKED_LABEL' | translate }}:</strong>
              {{ (r.checkedByAddisHousing ? 'CHECK_PAGE.YES' : 'CHECK_PAGE.NO') | translate }}
            </p>
            @if (r.checkedDateUtc) {
              <p style="margin: 0;">
                <strong>{{ 'CHECK_PAGE.CHECKED_DATE' | translate }}:</strong>
                {{ r.checkedDateUtc | date:'mediumDate' }}
              </p>
            }
            <p style="margin: 0;">
              <strong>{{ 'CHECK_PAGE.AVAILABLE_LABEL' | translate }}:</strong>
              {{ (r.isAvailable ? 'CHECK_PAGE.YES' : 'CHECK_PAGE.NO') | translate }}
            </p>
            @if (r.availabilityConfirmedAtUtc) {
              <p style="margin: 0; color: var(--ah-text-muted); font-size: 0.9rem;">
                {{ 'LISTINGS.AVAILABILITY_CONFIRMED_ON' | translate }}: {{ r.availabilityConfirmedAtUtc | date:'mediumDate' }}
              </p>
            }
          </div>
        }
      </div>
    </section>
  `
})
export class PublicCheckComponent {
  private readonly http = inject(HttpClient);

  listingCode = '';
  readonly loading = signal(false);
  readonly error = signal('');
  readonly result = signal<PublicCheckResult | null>(null);

  check(): void {
    const id = this.listingCode.trim();
    if (!id) return;
    this.loading.set(true);
    this.error.set('');
    this.result.set(null);

    this.http.get<PublicCheckResult>(`${API_CONFIG.baseUrl}/api/listings/${encodeURIComponent(id)}/public-check`).subscribe({
      next: (res) => {
        this.result.set(res);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(err?.status === 429
          ? 'Too many requests. Please wait a moment and try again.'
          : (err?.error?.detail || 'Listing code not found.'));
      }
    });
  }
}
