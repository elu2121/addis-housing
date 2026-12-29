export interface ReferenceItem {
  id: number;
  nameEn: string;
  nameAm: string;
  subCity?: string | null;
}

export interface ListingSummary {
  id: string;
  title: string;
  purpose: string;
  propertyType: string;
  propertyTypeNameAm?: string;
  neighborhood: string;
  neighborhoodNameAm?: string;
  priceEtb: number;
  priceType: string;
  bedrooms: number;
  bathrooms?: number;
  areaSqm?: number;
  landAreaSqm?: number | null;
  buildingAreaSqm?: number | null;
  capacity?: number | null;
  minimumStayDays?: number | null;
  priceUpdatedAtUtc?: string | null;
  tier: string;
  status: string;
  posterType: string;
  primaryPhotoUrl?: string | null;
  approvedAtUtc?: string | null;
}

export interface ListingDetail extends ListingSummary {
  description: string;
  availableFrom: string;
  availableUntil?: string | null;
  latitude?: number | null;
  longitude?: number | null;
  rejectionReason?: string | null;
  priceChangeCount?: number;
  pendingPriceEtb?: number | null;
  resubmitDeadlineUtc?: string | null;
  expiresAtUtc?: string | null;
  availabilityConfirmedAtUtc?: string | null;
  isHiddenForUnconfirmedAvailability?: boolean;
  isDorm?: boolean;
  dormTotalBeds?: number | null;
  dormPricePerBed?: number | null;
  dormGenderPolicy?: string | null;
  dormAllowedPurposes?: string | null;
  ownerVerified: boolean;
  ownerPhone?: string | null;
  safetyNoticeEn: string;
  safetyNoticeAm: string;
  photoUrls: string[];
  facilities: ReferenceItem[];
}

export interface ListingSearchParams {
  purpose?: string;
  propertyTypeId?: number;
  neighborhoodId?: number;
  minPriceEtb?: number;
  maxPriceEtb?: number;
  minBedrooms?: number;
  minBathrooms?: number;
  minAreaSqm?: number;
  maxAreaSqm?: number;
  checkIn?: string;
  checkOut?: string;
  people?: number;
  facilityIds?: number[];
  sortBy?: string;
}

export interface CreateInquiryPayload {
  listingId: string;
  intendedMoveInDate: string;
  budgetConfirmed: boolean;
  occupantsCount: number;
  intendedDuration: string;
  message?: string;
}

export interface ReportListingPayload {
  reason: string;
  note?: string;
}
