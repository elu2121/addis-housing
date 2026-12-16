import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { SeekerInquiry } from '../../core/models/seeker-owner.models';
import { SeekerService } from '../../core/services/seeker.service';

@Component({
  selector: 'app-seeker-inquiries',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <div class="hub-header">
      <h1>{{ 'SEEKER.MY_INQUIRIES' | translate }}</h1>
    </div>

    @if (inquiries().length === 0) {
      <div class="ah-card empty">{{ 'SEEKER.NO_INQUIRIES' | translate }}</div>
    } @else {
      <div class="list">
        @for (inq of inquiries(); track inq.id) {
          <article class="ah-card item-card">
            <div>
              <a class="title-link" [routerLink]="['/listings', inq.listingId]">{{ inq.listingTitle }}</a>
              <p class="meta">{{ inq.intendedMoveInDate }} · {{ inq.occupantsCount }} · {{ inq.intendedDuration }}</p>
            </div>
            <span class="ah-badge status-badge">{{ inq.status }}</span>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .hub-header { margin: var(--ah-space-4) 0; }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .item-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .title-link { font-weight: 600; color: var(--ah-primary); text-decoration: none; }
    .meta { margin: var(--ah-space-1) 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .status-badge { background: var(--ah-info-bg); color: var(--ah-info); }
    .empty { color: var(--ah-text-muted); text-align: center; }
  `]
})
export class SeekerInquiriesComponent implements OnInit {
  private readonly seekerService = inject(SeekerService);
  readonly inquiries = signal<SeekerInquiry[]>([]);

  ngOnInit(): void {
    this.seekerService.getMyInquiries().subscribe((d) => this.inquiries.set(d));
  }
}
