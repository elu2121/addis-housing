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
}

export interface AdminListingQueueItem {
  id: string;
  title: string;
  ownerName: string;
  posterType: string;
  status: string;
  tier: string;
  createdAtUtc: string;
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
