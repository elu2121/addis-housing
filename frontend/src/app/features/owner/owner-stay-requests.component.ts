import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface StayRequestItem {
  id: string;
  listingTitle: string;
  seekerName: string;
  seekerContact?: string | null;
  checkIn: string;
  checkOut: string;
  people: number;
  message?: string | null;
  status: string;
}

@Component({
  selector: 'app-owner-stay-requests',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <h1>{{ 'OWNER_NAV.STAY_REQUESTS' | translate }}</h1>
    @if (err()) { <div class="err-msg">{{ err() }}</div> }

    @if (items().length === 0) {
      <div class="ah-card empty">{{ 'OWNER_NAV.NO_REQUESTS' | translate }}</div>
    } @else {
      <div class="list">
        @for (r of items(); track r.id) {
          <article class="ah-card card">
            <div>
              <strong>{{ r.listingTitle }}</strong>
              <p class="meta">{{ r.seekerName }} · {{ r.checkIn }} → {{ r.checkOut }} · {{ r.people }} {{ 'SHORT_TERM.PEOPLE' | translate }}</p>
              @if (r.message) { <p class="meta">{{ r.message }}</p> }
              @if (r.status === 'Accepted' && r.seekerContact) {
                <p class="contact">📞 {{ r.seekerContact }}</p>
              }
            </div>
            <div class="actions">
              <span class="ah-badge">{{ r.status }}</span>
              @if (r.status === 'Pending') {
                <button class="ah-btn ah-btn-primary" type="button" (click)="decide(r.id, 'accept')">{{ 'COMMON.APPROVE' | translate }}</button>
                <button class="ah-btn ah-btn-outline" type="button" (click)="decide(r.id, 'reject')">{{ 'COMMON.REJECT' | translate }}</button>
              }
            </div>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); margin-top: var(--ah-space-4); }
    .card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .contact { margin: 6px 0 0; font-weight: 600; color: var(--ah-primary); }
    .actions { display: flex; gap: var(--ah-space-2); align-items: center; flex-wrap: wrap; }
    .empty { color: var(--ah-text-muted); text-align: center; margin-top: var(--ah-space-4); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-top: var(--ah-space-3); }
  `]
})
export class OwnerStayRequestsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  readonly items = signal<StayRequestItem[]>([]);
  readonly err = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.get<StayRequestItem[]>(`${API_CONFIG.baseUrl}/api/stay-requests/owner`).subscribe({
      next: (d) => this.items.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load stay requests.')
    });
  }

  decide(id: string, action: 'accept' | 'reject'): void {
    this.err.set('');
    this.http.post(`${API_CONFIG.baseUrl}/api/stay-requests/${id}/${action}`, {}).subscribe({
      next: () => this.load(),
      error: (e) => this.err.set(e?.error?.detail || 'Action failed.')
    });
  }
}
