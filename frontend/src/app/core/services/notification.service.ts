import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import { AppNotification } from '../models/seeker-owner.models';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  private readonly itemsSignal = signal<AppNotification[]>([]);
  readonly notifications = this.itemsSignal.asReadonly();
  readonly unreadCount = computed(() => this.itemsSignal().filter((x) => !x.isRead).length);

  load(): Observable<AppNotification[]> {
    return this.http
      .get<AppNotification[]>(`${this.base}/api/notifications`)
      .pipe(tap((items) => this.itemsSignal.set(items)));
  }

  markRead(id: string): Observable<void> {
    return this.http.patch<void>(`${this.base}/api/notifications/${id}/read`, {}).pipe(
      tap(() =>
        this.itemsSignal.update((list) =>
          list.map((n) => (n.id === id ? { ...n, isRead: true } : n))
        )
      )
    );
  }

  markAllRead(): Observable<void> {
    return this.http.patch<void>(`${this.base}/api/notifications/read-all`, {}).pipe(
      tap(() =>
        this.itemsSignal.update((list) => list.map((n) => ({ ...n, isRead: true })))
      )
    );
  }
}
