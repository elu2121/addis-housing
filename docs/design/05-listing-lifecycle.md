# 05 — Listing Lifecycle State Diagram

Listing statuses and transition events (`FR-LST-06`, `FR-INS-*`, `FR-AVL-*`).

```mermaid
stateDiagram-v2
  [*] --> Pending : Owner submits listing
  Pending --> AwaitingPayment : Fee quote shown (15d)
  AwaitingPayment --> AwaitingInspection : Chapa verify succeeds
  AwaitingInspection --> AwaitingApproval : Checker approves (or Trusted Org skips)
  AwaitingInspection --> Rejected : Checker rejects with reason
  AwaitingApproval --> Approved : Admin approves & publishes (15d starts)
  AwaitingApproval --> Rejected : Admin rejects (10d free resubmit)
  Rejected --> Pending : Free resubmit (within 10 days, once)
  Rejected --> AwaitingPayment : After 10 days (new fee)
  Approved --> Suspended : 3 distinct reports
  Suspended --> Approved : Admin restores
  Suspended --> Rejected : Admin removes
  Approved --> Inactive : Owner pauses
  Inactive --> Approved : Owner reactivates
  Approved --> Rented : Owner marks Rented
  Approved --> Sold : Owner marks Sold
  Approved --> Expired : 15-day period ends
  Expired --> AwaitingPayment : Owner confirms & renews
  Rented --> AwaitingPayment : Relist (new fee + inspection)
  Sold --> [*] : Cannot be reactivated
```
