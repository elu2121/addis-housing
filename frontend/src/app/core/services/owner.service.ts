import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import { ListingDetail, ListingSummary } from '../models/listing.models';
import { OwnerInquiry } from '../models/seeker-owner.models';
import { FeeQuote, InitializePaymentResponse, VerifyPaymentResponse } from '../models/verification-admin.models';

@Injectable({ providedIn: 'root' })
export class OwnerService {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  getListings(): Observable<ListingSummary[]> {
    return this.http.get<ListingSummary[]>(`${this.base}/api/listings/my`);
  }

  getListing(id: string): Observable<ListingDetail> {
    return this.http.get<ListingDetail>(`${this.base}/api/listings/my/${id}`);
  }

  createListing(formData: FormData): Observable<ListingDetail> {
    return this.http.post<ListingDetail>(`${this.base}/api/listings`, formData);
  }

  updateListing(id: string, payload: Record<string, unknown>): Observable<ListingDetail> {
    return this.http.put<ListingDetail>(`${this.base}/api/listings/${id}`, payload);
  }

  addPhotos(id: string, files: File[]): Observable<ListingDetail> {
    const formData = new FormData();
    for (const file of files) {
      formData.append('photos', file);
    }
    return this.http.post<ListingDetail>(`${this.base}/api/listings/${id}/photos`, formData);
  }

  deletePhoto(listingId: string, photoId: string): Observable<ListingDetail> {
    return this.http.delete<ListingDetail>(`${this.base}/api/listings/${listingId}/photos/${photoId}`);
  }

  setStatus(id: string, status: string): Observable<ListingDetail> {
    return this.http.patch<ListingDetail>(`${this.base}/api/listings/${id}/status`, { status });
  }

  resubmit(id: string): Observable<ListingDetail> {
    return this.http.post<ListingDetail>(`${this.base}/api/listings/${id}/resubmit`, {});
  }

  confirmAvailability(id: string): Observable<ListingDetail> {
    return this.http.post<ListingDetail>(`${this.base}/api/listings/${id}/confirm-availability`, {});
  }

  getFeeQuote(listingId: string, periodDays: number, tier = 'Free', isExpress = false): Observable<FeeQuote> {
    return this.http.get<FeeQuote>(`${this.base}/api/listings/${listingId}/fee-quote`, {
      params: { periodDays, tier, isExpress }
    });
  }

  initializePayment(listingId: string, periodDays: number, isRenewal: boolean, returnUrl: string, tier = 'Free', isExpress = false): Observable<InitializePaymentResponse> {
    return this.http.post<InitializePaymentResponse>(`${this.base}/api/listings/${listingId}/pay`, {
      periodDays,
      isRenewal,
      tier,
      isExpress,
      returnUrl
    });
  }

  verifyPayment(txRef: string): Observable<VerifyPaymentResponse> {
    return this.http.get<VerifyPaymentResponse>(`${this.base}/api/payments/verify/${encodeURIComponent(txRef)}`);
  }

  simulateFakePayment(txRef: string, success: boolean): Observable<{ txRef: string; success: boolean }> {
    return this.http.post<{ txRef: string; success: boolean }>(`${this.base}/api/payments/fake/simulate`, { txRef, success });
  }

  getListingInquiries(listingId: string): Observable<OwnerInquiry[]> {
    return this.http.get<OwnerInquiry[]>(`${this.base}/api/inquiries/listing/${listingId}`);
  }

  updateInquiryStatus(inquiryId: string, status: string): Observable<OwnerInquiry> {
    return this.http.patch<OwnerInquiry>(`${this.base}/api/inquiries/${inquiryId}/status`, { status });
  }
}
