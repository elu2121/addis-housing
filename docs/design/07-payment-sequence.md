# 07 — Payment Sequence Diagram

Fee quote, Chapa initialize, server-side verify, and idempotency (`Implemented`).

```mermaid
sequenceDiagram
  actor Owner
  participant UI as Angular UI
  participant API as PaymentsController
  participant SVC as PaymentService
  participant DB as SQL Server
  participant Chapa as Chapa / Dev Fake

  Owner->>UI: Select tier (Free/Featured/Premium) & Express
  UI->>API: GET /api/listings/{id}/fee-quote
  API->>SVC: GetFeeQuoteAsync()
  SVC->>DB: Read FeeSettings & prior paid listings
  SVC-->>UI: Base, TierAddOn, Discount (0/20/40%), Express, Total
  Owner->>UI: Click Pay with Chapa
  UI->>API: POST /api/listings/{id}/pay
  API->>Chapa: InitializeAsync(txRef, total, ETB)
  Chapa-->>UI: CheckoutUrl (/payments/fake in Dev)
  Owner->>Chapa: Complete / Simulate payment
  UI->>API: GET /api/payments/verify/{txRef}
  API->>SVC: VerifyPaymentAsync(txRef)
  alt Already Paid
    SVC-->>UI: AlreadyVerified = true (idempotent)
  else Pending
    SVC->>Chapa: VerifyAsync(txRef)
    Chapa-->>SVC: Paid + amount + ETB
    SVC->>DB: Mark IsPaid = true (or SC- PendingAssignment)
    SVC-->>UI: Status = Paid
  end
```
