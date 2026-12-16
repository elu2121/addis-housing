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
