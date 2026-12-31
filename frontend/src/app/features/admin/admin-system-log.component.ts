import { DatePipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { API_CONFIG } from '../../core/config/api.config';
import { AuthService } from '../../core/services/auth.service';

interface AuditLogItem {
  id: string;
  createdAtUtc: string;
  actorName: string;
  action: string;
  targetType: string;
  targetId: string;
  reason?: string | null;
}

@Component({
  selector: 'app-admin-system-log',
  standalone: true,
  imports: [DatePipe, FormsModule],
  template: `
    <section class="ah-card log-card">
      <h1>{{ auth.currentLang() === 'am' ? 'የስርዓት መዝገብ' : 'System Log' }}</h1>
      <p class="muted">{{ auth.currentLang() === 'am' ? 'ለንባብ ብቻ — የቅርብ ጊዜ እንቅስቃሴዎች መጀመሪያ።' : 'Read-only audit log — newest first.' }}</p>

      <form class="filters" (ngSubmit)="load(1)">
        <label class="field">
          <span>{{ auth.currentLang() === 'am' ? 'ከቀን' : 'From' }}</span>
          <input class="ah-input" type="date" name="from" [(ngModel)]="from" />
        </label>
        <label class="field">
          <span>{{ auth.currentLang() === 'am' ? 'እስከ ቀን' : 'To' }}</span>
          <input class="ah-input" type="date" name="to" [(ngModel)]="to" />
        </label>
        <label class="field">
          <span>{{ auth.currentLang() === 'am' ? 'ድርጊት' : 'Action' }}</span>
          <input class="ah-input" type="text" name="action" [(ngModel)]="action" placeholder="e.g. Reject" />
        </label>
        <button class="ah-btn ah-btn-primary" type="submit">{{ auth.currentLang() === 'am' ? 'አጣራ' : 'Filter' }}</button>
      </form>

      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      @if (items().length === 0) {
        <p class="muted">{{ auth.currentLang() === 'am' ? 'ምንም መዝገብ አልተገኘም።' : 'No log entries found.' }}</p>
      } @else {
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ auth.currentLang() === 'am' ? 'ቀን' : 'Date' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ተጠቃሚ' : 'User' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ድርጊት' : 'Action' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ዒላማ' : 'Target' }}</th>
                <th>{{ auth.currentLang() === 'am' ? 'ምክንያት' : 'Reason' }}</th>
              </tr>
            </thead>
            <tbody>
              @for (item of items(); track item.id) {
                <tr>
                  <td>{{ item.createdAtUtc | date:'short' }}</td>
                  <td>{{ item.actorName }}</td>
                  <td><span class="ah-badge">{{ item.action }}</span></td>
                  <td>{{ item.targetType }}</td>
                  <td>{{ item.reason || '—' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <div class="pager">
          <button class="ah-btn ah-btn-outline" type="button" [disabled]="page() <= 1" (click)="load(page() - 1)">Prev</button>
          <span class="muted">Page {{ page() }} · {{ totalCount() }} total</span>
          <button class="ah-btn ah-btn-outline" type="button" [disabled]="page() * 20 >= totalCount()" (click)="load(page() + 1)">Next</button>
        </div>
      }
    </section>
  `,
  styles: [`
    .log-card { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .filters { display: flex; flex-wrap: wrap; gap: var(--ah-space-3); align-items: flex-end; }
    .field { display: flex; flex-direction: column; gap: 4px; font-size: 0.875rem; }
    .table-wrap { overflow-x: auto; }
    table { width: 100%; border-collapse: collapse; font-size: 0.88rem; }
    th, td { text-align: left; padding: 8px; border-bottom: 1px solid var(--ah-border); }
    .pager { display: flex; gap: var(--ah-space-3); align-items: center; justify-content: flex-end; }
    .muted { color: var(--ah-text-muted); margin: 0; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class AdminSystemLogComponent implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  from = '';
  to = '';
  action = '';
  readonly page = signal(1);
  readonly totalCount = signal(0);
  readonly items = signal<AuditLogItem[]>([]);
  readonly err = signal('');

  ngOnInit(): void {
    this.load(1);
  }

  load(p: number): void {
    this.err.set('');
    let params = new HttpParams().set('page', p);
    if (this.from) params = params.set('from', this.from);
    if (this.to) params = params.set('to', this.to);
    if (this.action.trim()) params = params.set('action', this.action.trim());

    this.http.get<{ page: number; totalCount: number; items: AuditLogItem[] }>(`${API_CONFIG.baseUrl}/api/admin/audit-logs`, { params }).subscribe({
      next: (res) => {
        this.page.set(res.page);
        this.totalCount.set(res.totalCount);
        this.items.set(res.items);
      },
      error: (e) => this.err.set(e?.error?.detail || 'Could not load system log.')
    });
  }
}
