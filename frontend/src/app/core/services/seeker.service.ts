import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import { ListingSummary } from '../models/listing.models';
import {
  HousingNeed,
  MatchAlert,
  SeekerInquiry,
  UpsertHousingNeedPayload
} from '../models/seeker-owner.models';

@Injectable({ providedIn: 'root' })
export class SeekerService {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  getMyNeeds(): Observable<HousingNeed[]> {
    return this.http.get<HousingNeed[]>(`${this.base}/api/housing-needs`);
  }

  createNeed(payload: UpsertHousingNeedPayload): Observable<HousingNeed> {
    return this.http.post<HousingNeed>(`${this.base}/api/housing-needs`, payload);
  }

  updateNeed(id: string, payload: UpsertHousingNeedPayload): Observable<HousingNeed> {
    return this.http.put<HousingNeed>(`${this.base}/api/housing-needs/${id}`, payload);
  }

  pauseNeed(id: string): Observable<HousingNeed> {
    return this.http.patch<HousingNeed>(`${this.base}/api/housing-needs/${id}/pause`, {});
  }

  resumeNeed(id: string): Observable<HousingNeed> {
    return this.http.patch<HousingNeed>(`${this.base}/api/housing-needs/${id}/resume`, {});
  }

  deleteNeed(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/api/housing-needs/${id}`);
  }

  getMatchAlerts(): Observable<MatchAlert[]> {
    return this.http.get<MatchAlert[]>(`${this.base}/api/notifications/match-alerts`);
  }

  getMyInquiries(): Observable<SeekerInquiry[]> {
    return this.http.get<SeekerInquiry[]>(`${this.base}/api/inquiries/mine`);
  }

  getFavorites(): Observable<ListingSummary[]> {
    return this.http.get<ListingSummary[]>(`${this.base}/api/favorites`);
  }

  removeFavorite(listingId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/api/favorites/${listingId}`);
  }
}
