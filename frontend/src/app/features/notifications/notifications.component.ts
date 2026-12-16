import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { NotificationService } from '../../core/services/notification.service';

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <div class="notif-header">
      <h1>{{ 'NOTIF.TITLE' | translate }}</h1>
      @if (notifService.unreadCount() > 0) {
        <button class="ah-btn ah-btn-outline" type="button" (click)="markAll()">
          {{ 'NOTIF.MARK_ALL_READ' | translate }}
        </button>
      }
    </div>

    @if (notifService.notifications().length === 0) {
      <div class="ah-card empty">{{ 'NOTIF.EMPTY' | translate }}</div>
    } @else {
      <div class="list">
        @for (n of notifService.notifications(); track n.id) {
          <article class="ah-card notif-card" [class.unread]="!n.isRead">
            <div>
              <strong>{{ n.type }}</strong>
              <p class="meta">{{ n.createdAtUtc }}</p>
            </div>
            <div class="actions">
              @if (n.linkUrl) {
                <a class="ah-btn ah-btn-outline" [routerLink]="n.linkUrl">{{ 'SEEKER.VIEW_LISTING' | translate }}</a>
              }
              @if (!n.isRead) {
                <button class="ah-btn ah-btn-primary" type="button" (click)="markOne(n.id)">
                  {{ 'NOTIF.MARK_READ' | translate }}
                </button>
              }
            </div>
          </article>
        }
      </div>
    }
  `,
  styles: [`
    .notif-header { display: flex; justify-content: space-between; align-items: center; margin: var(--ah-space-4) 0; flex-wrap: wrap; gap: var(--ah-space-2); }
    .list { display: flex; flex-direction: column; gap: var(--ah-space-3); }
    .notif-card { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-3); flex-wrap: wrap; }
    .notif-card.unread { border-left: 4px solid var(--ah-primary); }
    .meta { margin: var(--ah-space-1) 0 0; color: var(--ah-text-muted); font-size: 0.8125rem; }
    .actions { display: flex; gap: var(--ah-space-2); }
    .empty { color: var(--ah-text-muted); text-align: center; }
  `]
})
export class NotificationsComponent implements OnInit {
  protected readonly notifService = inject(NotificationService);

  ngOnInit(): void {
    this.notifService.load().subscribe();
  }

  markOne(id: string): void {
    this.notifService.markRead(id).subscribe();
  }

  markAll(): void {
    this.notifService.markAllRead().subscribe();
  }
}
