import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ListingSummary } from '../../core/models/listing.models';
import { SeekerService } from '../../core/services/seeker.service';

@Component({
  selector: 'app-seeker-favorites',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <div class="hub-header">
      <h1>{{ 'SEEKER.FAVORITES' | translate }}</h1>
    </div>

    @if (favorites().length === 0) {
      <div class="ah-card empty">{{ 'SEEKER.NO_FAVORITES' | translate }}</div>
    } @else {
      <div class="list">
        @for (item of favorites(); track item.id) {
          <article class="ah-card fav-card">
            <div>
              <a class="title-link" [routerLink]="['/listings', item.id]">{{ item.title }}</a>
              <p class="meta">{{ item.neighborhood }} · {{ item.priceEtb.toLocaleString() }} ETB</p>
            </div>
            <button class="ah-btn ah-btn-outline" type="button" (click)="remove(item.id)">
              {{ 'LISTINGS.UNFAVORITE' | translate }}
            </button>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .hub-header { margin: var(--ah-space-4) 0; }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .fav-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .title-link { font-weight: 600; color: var(--ah-primary); text-decoration: none; }
    .meta { margin: var(--ah-space-1) 0 0; color: var(--ah-text-muted); font-size: 0.875rem; }
    .empty { color: var(--ah-text-muted); text-align: center; }
  `]
})
export class SeekerFavoritesComponent implements OnInit {
  private readonly seekerService = inject(SeekerService);
  readonly favorites = signal<ListingSummary[]>([]);

  ngOnInit(): void {
    this.seekerService.getFavorites().subscribe((d) => this.favorites.set(d));
  }

  remove(id: string): void {
    this.seekerService.removeFavorite(id).subscribe({
      next: () => this.favorites.update((list) => list.filter((x) => x.id !== id))
    });
  }
}
