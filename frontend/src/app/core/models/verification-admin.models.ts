export interface VerificationStatusResponse {
  submissionId?: string | null;
  status: 'None' | 'Pending' | 'Verified' | 'Rejected' | string;
  documentType?: string | null;
  rejectionReason?: string | null;
  reviewedAtUtc?: string | null;
  createdAtUtc?: string | null;
}

export interface AdminDashboard {
  pendingListingsCount: number;
  suspendedListingsCount: number;
  pendingVerificationsCount: number;
  openReportsCount: number;
  pendingRegistryChecksCount?: number;
  waitingForCheckerAssignmentCount?: number;
  inspectionsAwaitingApprovalCount?: number;
}

export interface AdminListingQueueItem {
  id: string;
  title: string;
  ownerName: string;
  posterType: string;
  status: string;
  tier: string;
  isPaid?: boolean;
  inspectionStatus?: string;
  assignedCheckerId?: string | null;
  createdAtUtc: string;
}

export interface CreateCheckerPayload {
  fullName: string;
  email: string;
  phone?: string;
  password: string;
}

export interface CheckerAssignment {
  inspectionId: string;
  listingId: string;
  listingTitle: string;
  neighborhood: string;
  purpose: string;
  priceEtb: number;
  areaSqm?: number;
  status: string;
  posterType?: string;
  ownerName?: string;
  ownerPhone?: string | null;
  isExpress?: boolean;
  expressInspectionDeadlineUtc?: string | null;
  assignedAtUtc: string;
  inspectedAtUtc?: string | null;
}

export interface SubmitInspectionPayload {
  visitDate: string;
  availabilityConfirmed: boolean;
  priceConfirmed: boolean;
  rightToTransactConfirmed: boolean;
  enteredHouseConfirmed?: boolean;
  photosMatchConfirmed?: boolean;
  notes?: string;
  correctedAreaSqm?: number;
  correctionReason?: string;
  approve: boolean;
  rejectionReason?: string;
}

export interface FeeQuote {
  listingId: string;
  periodDays: number;
  baseAmountEtb: number;
  isBaseFeeDoubled?: boolean;
  discountPercent: number;
  selectedTier?: string;
  tierAddOnAmountEtb: number;
  agentSurchargeAmountEtb?: number;
  isExpress?: boolean;
  expressAddOnAmountEtb: number;
  finalAmountEtb: number;
  priorPaidDistinctListingsCount: number;
  currency: string;
}

export interface InitializePaymentResponse {
  paymentId: string;
  txRef: string;
  amountEtb: number;
  discountPercent: number;
  currency: string;
  checkoutUrl: string;
  status: string;
}

export interface VerifyPaymentResponse {
  paymentId: string;
  listingId: string;
  txRef: string;
  amountEtb: number;
  currency: string;
  status: string;
  alreadyVerified: boolean;
}

export interface AdminVerificationQueueItem {
  id: string;
  userName: string;
  documentType: string;
  status: string;
  createdAtUtc: string;
}

export interface AdminReportQueueItem {
  id: string;
  listingId: string;
  listingTitle: string;
  reason: string;
  status: string;
  createdAtUtc: string;
}
