import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import { AdminDashboard } from '../models/verification-admin.models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  getDashboard(): Observable<AdminDashboard> {
    return this.http.get<AdminDashboard>(`${this.base}/api/admin/dashboard`);
  }

  reviewVerification(submissionId: string, approve: boolean, reason?: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/admin/verifications/${submissionId}/review`, {
      approve,
      reason: reason || null
    });
  }

  moderateListing(listingId: string, action: 'Approve' | 'Reject' | 'Suspend' | 'Restore', reason?: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/admin/listings/${listingId}/moderate`, {
      action,
      reason: reason || null
    });
  }

  assignTier(listingId: string, tier: 'Free' | 'Featured' | 'Premium'): Observable<void> {
    return this.http.patch<void>(`${this.base}/api/admin/listings/${listingId}/tier`, { tier });
  }

  setUserActive(userId: string, isActive: boolean, reason?: string): Observable<void> {
    return this.http.patch<void>(`${this.base}/api/admin/users/${userId}/active`, {
      isActive,
      reason: reason || null
    });
  }
}
