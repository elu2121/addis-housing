import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { OwnerInquiry } from '../../core/models/seeker-owner.models';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-inquiries',
  standalone: true,
  imports: [FormsModule, TranslatePipe],
  template: `
    <div class="hub-header">
      <h1>{{ 'OWNER.INQUIRIES_COMPARE' | translate }}</h1>
    </div>

    @if (inquiries().length === 0) {
      <div class="ah-card empty">{{ 'SEEKER.NO_INQUIRIES' | translate }}</div>
    } @else {
      <div class="compare-grid">
        @for (inq of inquiries(); track inq.id) {
          <article class="ah-card compare-card">
            <h3>{{ inq.seekerFirstName }}</h3>
            <p class="row"><strong>{{ 'INQUIRY.MOVE_IN_DATE' | translate }}:</strong> {{ inq.intendedMoveInDate }}</p>
            <p class="row"><strong>{{ 'INQUIRY.OCCUPANTS' | translate }}:</strong> {{ inq.occupantsCount }}</p>
            <p class="row"><strong>{{ 'INQUIRY.DURATION' | translate }}:</strong> {{ inq.intendedDuration }}</p>
            <p class="row"><strong>{{ 'INQUIRY.BUDGET_CONFIRMED' | translate }}:</strong> {{ inq.budgetConfirmed ? 'Yes' : 'No' }}</p>
            @if (inq.message) {
              <p class="row">{{ inq.message }}</p>
            }

            <div class="contact-box">
              @if (inq.seekerPhone || inq.seekerEmail) {
                <p class="row"><strong>{{ 'AUTH.PHONE' | translate }}:</strong> {{ inq.seekerPhone || '—' }}</p>
                <p class="row"><strong>{{ 'AUTH.EMAIL' | translate }}:</strong> {{ inq.seekerEmail || '—' }}</p>
              } @else {
                <p class="muted">{{ 'OWNER.CONTACT_HIDDEN' | translate }}</p>
              }
            </div>

            <select class="ah-input" [ngModel]="inq.status" (ngModelChange)="changeStatus(inq.id, $event)">
              <option value="New">New</option>
              <option value="UnderReview">UnderReview</option>
              <option value="Shortlisted">Shortlisted</option>
              <option value="Contacted">Contacted</option>
              <option value="Selected">Selected</option>
              <option value="NotSelected">NotSelected</option>
            </select>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .hub-header { margin: var(--ah-space-4) 0; }
    .compare-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); gap: var(--ah-space-4); }
    .compare-card { display: flex; flex-direction: column; gap: var(--ah-space-2); }
    .row { margin: 0; font-size: 0.9rem; }
    .contact-box { background: var(--ah-bg); padding: var(--ah-space-2); border-radius: var(--ah-radius-sm); margin: var(--ah-space-2) 0; }
    .muted { margin: 0; color: var(--ah-text-muted); font-size: 0.8125rem; }
    .empty { color: var(--ah-text-muted); text-align: center; }
  `]
})
export class OwnerInquiriesComponent implements OnInit {
  readonly id = input.required<string>();
  private readonly ownerService = inject(OwnerService);
  readonly inquiries = signal<OwnerInquiry[]>([]);

  ngOnInit(): void {
    this.ownerService.getListingInquiries(this.id()).subscribe((d) => this.inquiries.set(d));
  }

  changeStatus(inquiryId: string, status: string): void {
    this.ownerService.updateInquiryStatus(inquiryId, status).subscribe({
      next: (updated) =>
        this.inquiries.update((list) => list.map((x) => (x.id === inquiryId ? updated : x)))
    });
  }
}
