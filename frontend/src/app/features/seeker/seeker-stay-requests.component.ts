import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface SeekerStayRequestItem {
  id: string;
  listingId: string;
  listingTitle: string;
  ownerContact?: string | null;
  checkIn: string;
  checkOut: string;
  people: number;
  message?: string | null;
  status: string;
}

@Component({
  selector: 'app-seeker-stay-requests',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <h1>{{ 'STAY.MY_REQUESTS' | translate }}</h1>
    @if (err()) { <div class="err-msg">{{ err() }}</div> }

    @if (items().length === 0) {
      <div class="ah-card empty">{{ 'STAY.NO_REQUESTS' | translate }}</div>
    } @else {
      <div class="list">
        @for (r of items(); track r.id) {
          <article class="ah-card card">
            <div>
              <a [routerLink]="['/listings', r.listingId]"><strong>{{ r.listingTitle }}</strong></a>
              <p class="meta">{{ r.checkIn }} → {{ r.checkOut }} · {{ r.people }} {{ 'SHORT_TERM.PEOPLE' | translate }}</p>
              @if (r.message) { <p class="meta">{{ r.message }}</p> }
              @if (r.status === 'Accepted' && r.ownerContact) {
                <p class="contact">📞 {{ r.ownerContact }}</p>
              }
            </div>
            <div class="actions">
              <span class="ah-badge">{{ r.status }}</span>
              @if (r.status === 'Pending') {
                <button class="ah-btn ah-btn-outline" type="button" (click)="cancel(r.id)">{{ 'COMMON.CANCEL' | translate }}</button>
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
export class SeekerStayRequestsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  readonly items = signal<SeekerStayRequestItem[]>([]);
  readonly err = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.get<SeekerStayRequestItem[]>(`${API_CONFIG.baseUrl}/api/stay-requests/mine`).subscribe({
      next: (d) => this.items.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load stay requests.')
    });
  }

  cancel(id: string): void {
    this.err.set('');
    this.http.post(`${API_CONFIG.baseUrl}/api/stay-requests/${id}/cancel`, {}).subscribe({
      next: () => this.load(),
      error: (e) => this.err.set(e?.error?.detail || 'Could not cancel request.')
    });
  }
}
