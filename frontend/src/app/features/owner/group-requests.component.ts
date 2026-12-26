import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';
import { ReferenceItem } from '../../core/models/listing.models';
import { AuthService } from '../../core/services/auth.service';
import { ListingService } from '../../core/services/listing.service';

interface GroupMatch {
  id: string;
  title: string;
  isDorm: boolean;
  capacity?: number | null;
  pricePerPerson: number;
  selected?: boolean;
}

@Component({
  selector: 'app-group-requests',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section>
      <h1>{{ 'ORG.GROUP_TITLE' | translate }}</h1>

      <form class="ah-card filters" (ngSubmit)="search()">
        <label class="field">
          <span>{{ 'SHORT_TERM.PEOPLE' | translate }}</span>
          <input class="ah-input" type="number" min="1" name="people" [(ngModel)]="people" />
        </label>
        <label class="field">
          <span>{{ 'SHORT_TERM.CHECK_IN' | translate }}</span>
          <input class="ah-input" type="date" name="checkIn" [(ngModel)]="checkIn" />
        </label>
        <label class="field">
          <span>{{ 'SHORT_TERM.CHECK_OUT' | translate }}</span>
          <input class="ah-input" type="date" name="checkOut" [(ngModel)]="checkOut" />
        </label>
        <label class="field">
          <span>{{ 'ORG.BUDGET' | translate }}</span>
          <input class="ah-input" type="number" min="1" name="budgetPerPerson" [(ngModel)]="budgetPerPerson" />
        </label>
        <label class="field">
          <span>{{ 'LISTINGS.NEIGHBORHOOD' | translate }}</span>
          <select class="ah-input" name="neighborhoodId" [(ngModel)]="neighborhoodId">
            <option [ngValue]="0">{{ 'LISTINGS.ALL' | translate }}</option>
            @for (n of neighborhoods(); track n.id) {
              <option [ngValue]="n.id">{{ auth.currentLang() === 'am' ? n.nameAm : n.nameEn }}</option>
            }
          </select>
        </label>
        <button class="ah-btn ah-btn-primary" type="submit">{{ 'COMMON.SEARCH' | translate }}</button>
      </form>

      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (matches().length === 0) {
        <div class="ah-card empty">{{ 'SHORT_TERM.NO_RESULTS' | translate }}</div>
      } @else {
        <div class="list">
          @for (m of matches(); track m.id) {
            <article class="ah-card row">
              <label class="check">
                <input type="checkbox" [(ngModel)]="m.selected" [name]="'sel_' + m.id" />
                <div>
                  <strong>{{ m.title }}</strong>
                  <p class="meta">{{ m.pricePerPerson.toLocaleString() }} ETB · {{ 'SHORT_TERM.CAPACITY' | translate }}: {{ m.capacity || '—' }}</p>
                </div>
              </label>
            </article>
          }
        </div>
        <div class="send-bar">
          <input class="ah-input" type="text" [(ngModel)]="message" placeholder="Optional group note" />
          <button class="ah-btn ah-btn-primary" type="button" (click)="sendSelected()" [disabled]="sending()">
            {{ 'ORG.SEND_GROUP' | translate }}
          </button>
        </div>
      }

      <h2 style="margin-top: var(--ah-space-5);">{{ 'STAY.MY_REQUESTS' | translate }}</h2>
      @if (sent().length === 0) {
        <div class="ah-card empty">{{ 'STAY.NO_REQUESTS' | translate }}</div>
      } @else {
        <div class="list">
          @for (r of sent(); track r.id) {
            <article class="ah-card row" style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;">
              <div>
                <strong>{{ r.listingTitle }}</strong>
                <p class="meta">{{ r.checkIn }} → {{ r.checkOut }} · {{ r.people }} {{ 'SHORT_TERM.PEOPLE' | translate }}</p>
                @if (r.status === 'Accepted' && r.ownerContact) {
                  <p style="margin:4px 0 0;font-weight:600;color:var(--ah-primary);">📞 {{ r.ownerContact }}</p>
                }
              </div>
              <div style="display:flex;gap:8px;align-items:center;">
                <span class="ah-badge">{{ r.status }}</span>
                @if (r.status === 'Pending') {
                  <button class="ah-btn ah-btn-outline" type="button" (click)="cancel(r.id)">{{ 'COMMON.CANCEL' | translate }}</button>
                }
              </div>
            </article>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .filters { display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: var(--ah-space-3); align-items: end; margin: var(--ah-space-3) 0; }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; font-weight: 500; }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-2); margin-top: var(--ah-space-3); }
    .row { padding: var(--ah-space-3); }
    .check { display: flex; align-items: center; gap: 10px; cursor: pointer; }
    .meta { margin: 2px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .send-bar { display: flex; gap: var(--ah-space-2); margin-top: var(--ah-space-3); flex-wrap: wrap; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
    .empty { color: var(--ah-text-muted); text-align: center; }
  `]
})
export class GroupRequestsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);
  private readonly listingService = inject(ListingService);

  readonly neighborhoods = signal<ReferenceItem[]>([]);
  readonly matches = signal<GroupMatch[]>([]);
  readonly sent = signal<Array<{ id: string; listingTitle: string; checkIn: string; checkOut: string; people: number; status: string; ownerContact?: string | null }>>([]);
  readonly msg = signal('');
  readonly err = signal('');
  readonly sending = signal(false);

  people = 5;
  checkIn = '';
  checkOut = '';
  budgetPerPerson: number | null = null;
  neighborhoodId = 0;
  message = '';

  ngOnInit(): void {
    this.listingService.getNeighborhoods().subscribe({ next: (d) => this.neighborhoods.set(d) });
    this.loadSent();
  }

  loadSent(): void {
    this.http.get<Array<{ id: string; listingTitle: string; checkIn: string; checkOut: string; people: number; status: string; ownerContact?: string | null }>>(`${API_CONFIG.baseUrl}/api/stay-requests/mine`).subscribe({
      next: (d) => this.sent.set(d)
    });
  }

  cancel(id: string): void {
    this.http.post(`${API_CONFIG.baseUrl}/api/stay-requests/${id}/cancel`, {}).subscribe({
      next: () => this.loadSent()
    });
  }

  search(): void {
    let params = new HttpParams().set('people', String(this.people));
    if (this.checkIn) params = params.set('checkIn', this.checkIn);
    if (this.checkOut) params = params.set('checkOut', this.checkOut);
    if (this.budgetPerPerson) params = params.set('budgetPerPerson', String(this.budgetPerPerson));
    if (this.neighborhoodId > 0) params = params.set('neighborhoodId', String(this.neighborhoodId));
    this.err.set('');
    this.http.get<GroupMatch[]>(`${API_CONFIG.baseUrl}/api/organizations/group-matches`, { params }).subscribe({
      next: (d) => this.matches.set(d.map((x) => ({ ...x, selected: false }))),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load matching listings.')
    });
  }

  sendSelected(): void {
    const selected = this.matches().filter((m) => m.selected);
    if (selected.length === 0) {
      this.err.set('Select at least one listing.');
      return;
    }
    if (!this.checkIn || !this.checkOut || this.checkOut <= this.checkIn) {
      this.err.set('Choose valid check-in and check-out dates.');
      return;
    }
    this.sending.set(true);
    this.msg.set('');
    this.err.set('');
    let okCount = 0;
    const failed: string[] = [];
    let done = 0;

    for (const m of selected) {
      this.http.post(`${API_CONFIG.baseUrl}/api/stay-requests`, {
        listingId: m.id,
        checkIn: this.checkIn,
        checkOut: this.checkOut,
        people: this.people,
        message: this.message.trim() || null
      }).subscribe({
        next: () => {
          okCount++;
          if (++done === selected.length) {
            this.sending.set(false);
            this.msg.set(`Sent ${okCount} of ${selected.length} requests.`);
            this.loadSent();
            if (failed.length) this.err.set(`Failed: ${failed.join('; ')}`);
          }
        },
        error: (e) => {
          failed.push(`${m.title}: ${e?.error?.detail || 'rejected'}`);
          if (++done === selected.length) {
            this.sending.set(false);
            this.msg.set(`Sent ${okCount} of ${selected.length} requests.`);
            this.err.set(`Failed: ${failed.join('; ')}`);
          }
        }
      });
    }
  }
}
