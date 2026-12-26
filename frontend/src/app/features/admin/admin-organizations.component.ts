import { DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

interface OrgApplicationItem {
  id: string;
  fullName: string;
  email: string;
  trustedOrgName: string;
  isTrustedOrganization: boolean;
  status: string;
  trustedOrgApprovalReason?: string | null;
  trustedOrgApprovedAtUtc?: string | null;
}

@Component({
  selector: 'app-admin-organizations',
  standalone: true,
  imports: [DatePipe, FormsModule, TranslatePipe],
  template: `
    <section>
      <h1>{{ 'ADMIN_NAV.ORGANIZATIONS' | translate }}</h1>
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      <div class="ah-card reason-bar">
        <input class="ah-input" type="text" [(ngModel)]="reason" placeholder="Approval / rejection reason" />
      </div>

      @if (items().length === 0) {
        <div class="ah-card empty">No organization applications yet.</div>
      } @else {
        <div class="list">
          @for (item of items(); track item.id) {
            <article class="ah-card row">
              <div>
                <strong>{{ item.trustedOrgName }}</strong>
                <p class="meta">{{ item.fullName }} · {{ item.email }}</p>
                @if (item.trustedOrgApprovalReason) {
                  <p class="meta">{{ item.trustedOrgApprovalReason }} @if (item.trustedOrgApprovedAtUtc) { · {{ item.trustedOrgApprovedAtUtc | date:'mediumDate' }} }</p>
                }
              </div>
              <div class="actions">
                <span class="ah-badge">{{ item.status }}</span>
                <button class="ah-btn ah-btn-primary" type="button" (click)="decide(item.id, 'approve')">{{ 'COMMON.APPROVE' | translate }}</button>
                <button class="ah-btn ah-btn-outline" type="button" (click)="decide(item.id, 'reject')">{{ 'COMMON.REJECT' | translate }}</button>
              </div>
            </article>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .reason-bar { margin: var(--ah-space-3) 0; }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .row { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .actions { display: flex; gap: var(--ah-space-2); align-items: center; flex-wrap: wrap; }
    .empty { color: var(--ah-text-muted); text-align: center; }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class AdminOrganizationsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  readonly items = signal<OrgApplicationItem[]>([]);
  readonly err = signal('');
  reason = '';

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.http.get<OrgApplicationItem[]>(`${API_CONFIG.baseUrl}/api/admin/organizations`).subscribe({
      next: (d) => this.items.set(d),
      error: (e) => this.err.set(e?.error?.detail || 'Could not load applications.')
    });
  }

  decide(userId: string, action: 'approve' | 'reject'): void {
    this.err.set('');
    this.http.post(`${API_CONFIG.baseUrl}/api/admin/organizations/${userId}/${action}`, { reason: this.reason.trim() }).subscribe({
      next: () => {
        this.reason = '';
        this.load();
      },
      error: (e) => this.err.set(e?.error?.detail || 'Action failed.')
    });
  }
}
