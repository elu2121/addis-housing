# 08 — Inspection Sequence Diagram

Checker assignment, visit, allowed corrections, and free resubmission (`Implemented`).

```mermaid
sequenceDiagram
  actor Admin
  actor Checker
  actor Owner
  participant API as Admin/Checker API
  participant DB as SQL Server

  Admin->>API: POST /api/admin/listings/{id}/assign-checker
  API->>DB: Save ListingInspection & AuditLog
  API->>DB: Create CheckerAssigned Notification
  Checker->>API: GET /api/checker/assignments
  API-->>Checker: Only assigned listings (Express first)
  Checker->>API: POST /api/checker/listings/{id}/inspect
  alt CorrectedPriceEtb sent
    API-->>Checker: 400 Bad Request (Price edit forbidden)
  else Area or Availability corrected
    API->>DB: Save old/new values + AuditLog + Owner Notification
  end
  alt Rejected
    API->>DB: Status = Rejected, ResubmitDeadlineUtc = +10d
    API->>DB: Create ListingRejected Notification
    Owner->>API: POST /api/listings/{id}/resubmit (1 free within 10d)
  else Approved
    API->>DB: InspectionStatus = Approved
    Admin->>API: POST /api/admin/listings/{id}/moderate (Approve)
  end
```
