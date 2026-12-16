export interface FacilityPreference {
  facilityId: number;
  isRequired: boolean;
}

export interface UpsertHousingNeedPayload {
  purpose?: string | null;
  minBedrooms?: number | null;
  minBudgetEtb?: number | null;
  maxBudgetEtb?: number | null;
  moveInFrom?: string | null;
  moveInUntil?: string | null;
  isActive: boolean;
  propertyTypeIds: number[];
  neighborhoodIds: number[];
  facilities: FacilityPreference[];
}

export interface HousingNeed {
  id: string;
  purpose?: string | null;
  minBedrooms?: number | null;
  minBudgetEtb?: number | null;
  maxBudgetEtb?: number | null;
  moveInFrom?: string | null;
  moveInUntil?: string | null;
  isActive: boolean;
  isCompleteForMatching: boolean;
  propertyTypeIds: number[];
  neighborhoodIds: number[];
  facilities: FacilityPreference[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface MatchAlert {
  id: string;
  housingNeedId: string;
  listingId: string;
  type: string;
  parametersJson: string;
  isRead: boolean;
  createdAtUtc: string;
}

export interface AppNotification {
  id: string;
  type: string;
  parametersJson: string;
  linkUrl?: string | null;
  isRead: boolean;
  createdAtUtc: string;
}

export interface SeekerInquiry {
  id: string;
  listingId: string;
  listingTitle: string;
  intendedMoveInDate: string;
  budgetConfirmed: boolean;
  occupantsCount: number;
  intendedDuration: string;
  message?: string | null;
  status: string;
  createdAtUtc: string;
}

export interface OwnerInquiry {
  id: string;
  listingId: string;
  seekerFirstName: string;
  intendedMoveInDate: string;
  budgetConfirmed: boolean;
  occupantsCount: number;
  intendedDuration: string;
  message?: string | null;
  status: string;
  seekerPhone?: string | null;
  seekerEmail?: string | null;
  createdAtUtc: string;
}
