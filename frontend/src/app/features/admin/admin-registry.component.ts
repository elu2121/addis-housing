import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface RegistryQueueItem {
  id: string;
  title: string;
  posterType?: string;
  ownerFullName?: string | null;
  ownerNationalIdLast4?: string | null;
  houseNumber?: string | null;
  registryStatus: string;
  registryResultNote?: string | null;
  registryRequestedAtUtc?: string | null;
  registryRespondedAtUtc?: string | null;
  status: string;
}

@Component({
  selector: 'app-admin-registry',
  standalone: true,
  imports: [DatePipe, RouterLink, TranslatePipe],
  template: `
    <section class="reg-page">
      <div class="banner" role="note">
        <strong>{{ banner() || ('REGISTRY.BANNER' | translate) }}</strong>
      </div>
      <h1>{{ 'REGISTRY.TITLE' | translate }}</h1>
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (items().length === 0) {
        <div class="ah-card empty">{{ 'REGISTRY.EMPTY' | translate }}</div>
      } @else {
        <div class="list">
          @for (item of items(); track item.id) {
            <article class="ah-card row">
              <div>
                <strong>{{ item.title }}</strong>
                <span class="ah-badge" style="margin-left: 8px;">{{ item.posterType || 'Owner' }}</span>
                <p class="meta">
                  {{ item.ownerFullName || '—' }} · {{ 'REGISTRY.ID_LAST4' | translate }}: {{ item.ownerNationalIdLast4 || '—' }} · {{ item.houseNumber || '—' }}
                </p>
                @if (item.registryRequestedAtUtc) {
                  <p class="meta">
                    {{ 'REGISTRY.CHECKED_AT' | translate }}: {{ item.registryRequestedAtUtc | date:'short' }} → {{ item.registryRespondedAtUtc | date:'short' }}
                  </p>
                }
                @if (item.registryResultNote) {
                  <p class="meta">{{ item.registryResultNote }}</p>
                }
              </div>
              <div class="actions">
                <span class="ah-badge">{{ item.registryStatus }}</span>
                <button class="ah-btn ah-btn-primary" type="button" (click)="sendCheck(item.id)">
                  {{ 'REGISTRY.SEND_BTN' | translate }}
                </button>
                @if (item.registryStatus === 'Match' || item.registryStatus === 'SkippedTrustedOrg') {
                  <a class="ah-btn ah-btn-outline" routerLink="/admin/assign-checker">{{ 'REGISTRY.ASSIGN_CHECKER' | translate }}</a>
                }
              </div>
            </article>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .reg-page { max-width: 960px; margin: var(--ah-space-4) auto; }
    .banner { background: #fff3cd; color: #664d03; border: 1px solid #ffecb5; padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); margin-top: var(--ah-space-4); }
    .row { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .actions { display: flex; gap: var(--ah-space-2); align-items: center; flex-wrap: wrap; }
    .empty { color: var(--ah-text-muted); text-align: center; margin-top: var(--ah-space-4); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-top: var(--ah-space-3); }
  `]
})
export class AdminRegistryComponent implements OnInit {
  private readonly http = inject(HttpClient);
  readonly banner = signal('');
  readonly items = signal<RegistryQueueItem[]>([]);
  readonly err = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.get<{ banner: string; items: RegistryQueueItem[] }>(`${API_CONFIG.baseUrl}/api/admin/registry/queue`).subscribe({
      next: (res) => {
        this.banner.set(res.banner);
        this.items.set(res.items);
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not load registry queue.')
    });
  }

  sendCheck(id: string): void {
    this.err.set('');
    this.http.post(`${API_CONFIG.baseUrl}/api/admin/registry/listings/${id}/check`, {}).subscribe({
      next: () => this.load(),
      error: (e) => this.err.set(e?.error?.detail || 'Registry check failed.')
    });
  }
}
