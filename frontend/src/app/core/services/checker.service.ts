import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import { CheckerAssignment, SubmitInspectionPayload } from '../models/verification-admin.models';

@Injectable({ providedIn: 'root' })
export class CheckerService {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  getAssignments(): Observable<CheckerAssignment[]> {
    return this.http.get<CheckerAssignment[]>(`${this.base}/api/checker/assignments`);
  }

  submitInspection(listingId: string, payload: SubmitInspectionPayload): Observable<void> {
    return this.http.post<void>(`${this.base}/api/checker/listings/${listingId}/inspect`, payload);
  }
}
