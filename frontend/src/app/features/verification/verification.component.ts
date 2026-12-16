import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { VerificationStatusResponse } from '../../core/models/verification-admin.models';
import { VerificationService } from '../../core/services/verification.service';

@Component({
  selector: 'app-verification',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <section class="ah-card ver-card">
      <h1>{{ 'VERIFICATION.TITLE' | translate }}</h1>
      <p class="subtitle">{{ 'VERIFICATION.DESC' | translate }}</p>

      @if (status(); as s) {
        <div class="status-box">
          <strong>{{ 'VERIFICATION.STATUS' | translate }}:</strong>
          <span class="ah-badge" [attr.data-status]="s.status">{{ s.status }}</span>
        </div>

        @if (s.status === 'Rejected' && s.rejectionReason) {
          <div class="err-msg">
            <strong>{{ 'VERIFICATION.REJECTION_REASON' | translate }}:</strong> {{ s.rejectionReason }}
          </div>
        }

        @if (s.status === 'None' || s.status === 'Rejected') {
          <form class="form-stack" (ngSubmit)="submit()">
            @if (msg()) { <div class="ok-msg">{{ msg() }}</div> }
            @if (err()) { <div class="err-msg">{{ err() }}</div> }

            <label class="field">
              <span>{{ 'VERIFICATION.DOC_TYPE' | translate }}</span>
              <select class="ah-input" name="documentType" [(ngModel)]="documentType">
                <option value="NationalId">Ethiopian National ID</option>
                <option value="KebeleId">Kebele ID</option>
                <option value="Passport">Passport</option>
                <option value="DrivingLicence">Driving Licence</option>
              </select>
            </label>

            <label class="field">
              <span>{{ 'VERIFICATION.FRONT_PHOTO' | translate }}</span>
              <input class="ah-input" type="file" accept=".jpg,.jpeg,.png,.webp" (change)="onFront($event)" required />
            </label>

            <label class="field">
              <span>{{ 'VERIFICATION.BACK_PHOTO' | translate }}</span>
              <input class="ah-input" type="file" accept=".jpg,.jpeg,.png,.webp" (change)="onBack($event)" />
            </label>

            <button class="ah-btn ah-btn-primary" type="submit" [disabled]="!frontFile">
              {{ 'COMMON.SUBMIT' | translate }}
            </button>
          </form>
        }
      }
    </section>
  `,
  styles: [`
    .ver-card { max-width: 600px; margin: var(--ah-space-5) auto; display: flex; flex-direction: column; gap: var(--ah-space-4); }
    .subtitle { color: var(--ah-text-muted); margin: 0; }
    .status-box { display: flex; align-items: center; gap: var(--ah-space-2); }
    .form-stack { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .field { display: flex; flex-direction: column; gap: var(--ah-space-1); font-size: 0.875rem; font-weight: 500; }
    .ok-msg { background: var(--ah-success-bg); color: var(--ah-success); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
    .err-msg { background: var(--ah-error-bg); color: var(--ah-error); padding: var(--ah-space-3); border-radius: var(--ah-radius-sm); }
  `]
})
export class VerificationComponent implements OnInit {
  private readonly verificationService = inject(VerificationService);

  readonly status = signal<VerificationStatusResponse | null>(null);
  readonly msg = signal('');
  readonly err = signal('');

  documentType = 'NationalId';
  frontFile: File | null = null;
  backFile: File | null = null;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.verificationService.getMyStatus().subscribe((d) => this.status.set(d));
  }

  onFront(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.frontFile = input.files?.[0] ?? null;
  }

  onBack(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.backFile = input.files?.[0] ?? null;
  }

  submit(): void {
    if (!this.frontFile) return;
    this.msg.set('');
    this.err.set('');
    this.verificationService.submit(this.documentType, this.frontFile, this.backFile).subscribe({
      next: (res) => {
        this.status.set(res);
        this.msg.set('Verification submitted.');
      },
      error: (e) => this.err.set(e?.error?.detail || 'Submission failed.')
    });
  }
}
