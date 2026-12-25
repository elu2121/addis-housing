import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary } from '../../core/models/listing.models';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-owner-dashboard',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <div class="dash-header">
      <h1>{{ 'OWNER_NAV.DASHBOARD' | translate }}</h1>
      <a class="ah-btn ah-btn-primary" routerLink="/owner/listings/new">{{ 'OWNER_NAV.POST_NEW' | translate }}</a>
    </div>

    <div class="stats-grid">
      <div class="ah-card stat"><span class="num">{{ approvedCount() }}</span><span class="lbl">Approved</span></div>
      <div class="ah-card stat"><span class="num">{{ pendingCount() }}</span><span class="lbl">Pending</span></div>
      <div class="ah-card stat"><span class="num">{{ rejectedCount() }}</span><span class="lbl">Rejected</span></div>
      <div class="ah-card stat"><span class="num">{{ closedCount() }}</span><span class="lbl">Rented / Sold / Inactive</span></div>
    </div>

    <h2 style="margin-top: var(--ah-space-5);">{{ 'OWNER_NAV.NEEDS_ACTION' | translate }}</h2>
    @if (needsAction().length === 0) {
      <div class="ah-card empty">{{ 'OWNER_NAV.NO_ACTION' | translate }}</div>
    } @else {
      <div class="action-list">
        @for (item of needsAction(); track item.id) {
          <article class="ah-card action-item">
            <div>
              <strong>{{ item.title }}</strong>
              <p class="meta">{{ item.neighborhood }} · {{ item.priceEtb.toLocaleString() }} ETB · <span class="ah-badge">{{ item.status }}</span></p>
            </div>
            <a class="ah-btn ah-btn-primary" [routerLink]="['/owner/listings', item.id, 'edit']">{{ 'COMMON.EDIT' | translate }}</a>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .dash-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: var(--ah-space-3); margin-bottom: var(--ah-space-4); }
    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--ah-space-3); }
    .stat { display: flex; flex-direction: column; gap: 4px; text-align: center; padding: var(--ah-space-4); }
    .num { font-size: 1.75rem; font-weight: 700; color: var(--ah-primary); }
    .lbl { font-size: 0.85rem; color: var(--ah-text-muted); }
    .action-list { display: flex; flex-direction: column; gap: var(--ah-space-3); margin-top: var(--ah-space-3); }
    .action-item { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .meta { margin: 4px 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .empty { color: var(--ah-text-muted); text-align: center; margin-top: var(--ah-space-3); }
  `]
})
export class OwnerDashboardComponent implements OnInit {
  private readonly ownerService = inject(OwnerService);
  readonly listings = signal<ListingSummary[]>([]);

  readonly approvedCount = computed(() => this.listings().filter((x) => x.status === 'Approved').length);
  readonly pendingCount = computed(() => this.listings().filter((x) => x.status === 'Pending' || x.status === 'Draft').length);
  readonly rejectedCount = computed(() => this.listings().filter((x) => x.status === 'Rejected').length);
  readonly closedCount = computed(() => this.listings().filter((x) => x.status === 'Rented' || x.status === 'Sold' || x.status === 'Inactive').length);
  readonly needsAction = computed(() => this.listings().filter((x) => x.status === 'Rejected' || x.status === 'Pending' || x.status === 'Draft'));

  ngOnInit(): void {
    this.ownerService.getListings().subscribe({ next: (d) => this.listings.set(d) });
  }
}
