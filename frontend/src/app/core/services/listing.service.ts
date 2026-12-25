import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import {
  CreateInquiryPayload,
  ListingDetail,
  ListingSearchParams,
  ListingSummary,
  ReferenceItem,
  ReportListingPayload
} from '../models/listing.models';

@Injectable({ providedIn: 'root' })
export class ListingService {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  getPropertyTypes(): Observable<ReferenceItem[]> {
    return this.http.get<ReferenceItem[]>(`${this.base}/api/reference-data/property-types`);
  }

  getNeighborhoods(): Observable<ReferenceItem[]> {
    return this.http.get<ReferenceItem[]>(`${this.base}/api/reference-data/neighborhoods`);
  }

  getFacilities(): Observable<ReferenceItem[]> {
    return this.http.get<ReferenceItem[]>(`${this.base}/api/reference-data/facilities`);
  }

  searchListings(filters: ListingSearchParams): Observable<ListingSummary[]> {
    let params = new HttpParams();
    if (filters.purpose) params = params.set('purpose', filters.purpose);
    if (filters.propertyTypeId) params = params.set('propertyTypeId', filters.propertyTypeId);
    if (filters.neighborhoodId) params = params.set('neighborhoodId', filters.neighborhoodId);
    if (filters.minPriceEtb != null) params = params.set('minPriceEtb', filters.minPriceEtb);
    if (filters.maxPriceEtb != null) params = params.set('maxPriceEtb', filters.maxPriceEtb);
    if (filters.minBedrooms != null) params = params.set('minBedrooms', filters.minBedrooms);
    if (filters.minAreaSqm != null) params = params.set('minAreaSqm', filters.minAreaSqm);
    if (filters.maxAreaSqm != null) params = params.set('maxAreaSqm', filters.maxAreaSqm);
    if (filters.checkIn) params = params.set('checkIn', filters.checkIn);
    if (filters.checkOut) params = params.set('checkOut', filters.checkOut);
    if (filters.people != null && filters.people > 0) params = params.set('people', filters.people);
    if (filters.sortBy) params = params.set('sortBy', filters.sortBy);
    if (filters.facilityIds?.length) {
      for (const fid of filters.facilityIds) {
        params = params.append('facilityIds', fid);
      }
    }
    return this.http.get<ListingSummary[]>(`${this.base}/api/listings`, { params });
  }

  getListingDetail(id: string): Observable<ListingDetail> {
    return this.http.get<ListingDetail>(`${this.base}/api/listings/${id}`);
  }

  photoUrl(relativePath: string | null | undefined): string {
    if (!relativePath) return '';
    return relativePath.startsWith('http') ? relativePath : `${this.base}${relativePath}`;
  }

  getFavorites(): Observable<ListingSummary[]> {
    return this.http.get<ListingSummary[]>(`${this.base}/api/favorites`);
  }

  addFavorite(listingId: string): Observable<void> {
    return this.http.post<void>(`${this.base}/api/favorites/${listingId}`, {});
  }

  removeFavorite(listingId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/api/favorites/${listingId}`);
  }

  reportListing(listingId: string, payload: ReportListingPayload): Observable<void> {
    return this.http.post<void>(`${this.base}/api/listings/${listingId}/report`, payload);
  }

  submitInquiry(payload: CreateInquiryPayload): Observable<unknown> {
    return this.http.post(`${this.base}/api/inquiries`, payload);
  }
}
