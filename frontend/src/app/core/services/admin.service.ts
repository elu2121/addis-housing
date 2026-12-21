import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import {
  AdminDashboard,
  AdminListingQueueItem,
  AdminReportQueueItem,
  AdminVerificationQueueItem,
  CreateCheckerPayload
} from '../models/verification-admin.models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  getDashboard(): Observable<AdminDashboard> {
    return this.http.get<AdminDashboard>(`${this.base}/api/admin/dashboard`);
  }

  getPendingListings(): Observable<AdminListingQueueItem[]> {
    return this.http.get<AdminListingQueueItem[]>(`${this.base}/api/admin/listings`);
  }

  getPendingVerifications(): Observable<AdminVerificationQueueItem[]> {
    return this.http.get<AdminVerificationQueueItem[]>(`${this.base}/api/admin/verifications`);
  }

  getOpenReports(): Observable<AdminReportQueueItem[]> {
    return this.http.get<AdminReportQueueItem[]>(`${this.base}/api/admin/reports`);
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

  createChecker(payload: CreateCheckerPayload): Observable<{ id: string; fullName: string; email: string }> {
    return this.http.post<{ id: string; fullName: string; email: string }>(`${this.base}/api/admin/checkers`, payload);
  }

  assignChecker(listingId: string, checkerId: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/admin/listings/${listingId}/assign-checker`, { checkerId });
  }
}
