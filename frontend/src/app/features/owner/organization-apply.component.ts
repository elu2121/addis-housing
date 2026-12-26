import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { API_CONFIG } from '../../core/config/api.config';

@Component({
  selector: 'app-organization-apply',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="ah-card org-card">
      <h1>{{ 'ORG.APPLY_TITLE' | translate }}</h1>
      @if (status() !== 'None') {
        <div class="status-box">
          <strong>Status: {{ status() }}</strong>
          @if (reason()) { <p style="margin: 4px 0 0;">{{ reason() }}</p> }
        </div>
      }
      @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
      @if (err()) { <div class="err-msg">{{ err() }}</div> }

      <form (ngSubmit)="submit()" class="form-stack">
        <label class="field">
          <span>{{ 'ORG.NAME' | translate }}</span>
          <input class="ah-input" type="text" name="name" [(ngModel)]="name" required />
        </label>
        <label class="field">
          <span>{{ 'ORG.TYPE' | translate }}</span>
          <select class="ah-input" name="type" [(ngModel)]="type">
            <option value="University">University</option>
            <option value="Organization">Organization</option>
            <option value="RealEstate">Real Estate</option>
          </select>
        </label>
        <label class="field">
          <span>{{ 'ORG.CONTACT_PERSON' | translate }}</span>
          <input class="ah-input" type="text" name="contactPerson" [(ngModel)]="contactPerson" required />
        </label>
        <button class="ah-btn ah-btn-primary" type="submit" [disabled]="saving()">
          {{ (saving() ? 'COMMON.LOADING' : 'COMMON.SUBMIT') | translate }}
        </button>
      </form>
    </section>
  `,
  styles: [`
    .org-card { max-width: 540px; margin: var(--ah-space-4) auto; }
    .form-stack { display: flex; flex-direction: column; gap: var(--ah-space-3); margin-top: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: 4px; font-weight: 500; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .status-box { background: var(--ah-surface-2, rgba(0,0,0,0.04)); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); margin-bottom: var(--ah-space-3); }
  `]
})
export class OrganizationApplyComponent implements OnInit {
  private readonly http = inject(HttpClient);
  name = '';
  type = 'University';
  contactPerson = '';
  readonly saving = signal(false);
  readonly status = signal('None');
  readonly reason = signal('');
  readonly msg = signal('');
  readonly err = signal('');

  ngOnInit(): void {
    this.loadStatus();
  }

  loadStatus(): void {
    this.http.get<{ status: string; reason?: string | null }>(`${API_CONFIG.baseUrl}/api/organizations/my-application`).subscribe({
      next: (res) => {
        this.status.set(res.status);
        this.reason.set(res.reason || '');
      }
    });
  }

  submit(): void {
    this.msg.set('');
    this.err.set('');
    if (!this.name.trim() || !this.contactPerson.trim()) {
      this.err.set('Organization name and contact person are required.');
      return;
    }
    this.saving.set(true);
    this.http.post<{ applied: boolean; organizationName: string; isApproved: boolean }>(
      `${API_CONFIG.baseUrl}/api/organizations/apply`,
      { name: this.name.trim(), type: this.type, contactPerson: this.contactPerson.trim() }
    ).subscribe({
      next: (res) => {
        this.saving.set(false);
        this.msg.set(`Submitted: ${res.organizationName} (${res.isApproved ? 'Approved' : 'Pending'})`);
        this.loadStatus();
      },
      error: (e) => {
        this.saving.set(false);
        this.err.set(e?.error?.detail || 'Application failed.');
      }
    });
  }
}
