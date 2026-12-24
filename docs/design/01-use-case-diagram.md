# 01 — Use Case Diagram

Actors and main use cases grouped by module (`Implemented` vs `Planned`).

```mermaid
flowchart LR
  Guest((Guest))
  Seeker((Seeker))
  Owner((Owner / Agent))
  TrustedOrg((Trusted Org))
  Checker((Checker))
  Admin((Admin))

  subgraph Auth ["Accounts & Public (Implemented)"]
    UC01["UC-01 Register (Email / Phone)"]
    UC02["UC-02 Verify OTP (Email / SMS)"]
    UC03["UC-03 Login / Logout / Reset Password"]
    UC04["UC-04 Browse Home & Search Cards"]
    UC05["UC-05 Check Listing Code (/check)"]
    UC06["UC-06 Send Contact Message"]
  end

  subgraph SeekerUC ["Seeker Actions"]
    UC07["UC-07 View Listing Details & Map (Implemented)"]
    UC08["UC-08 Save Favorites (Implemented)"]
    UC09["UC-09 Manage Housing Needs & Alerts (Implemented)"]
    UC10["UC-10 Submit Inquiry (Implemented)"]
    UC11["UC-11 Report Listing (Implemented)"]
    UC12["UC-12 Paid Availability Check (Partial)"]
    UC13["UC-13 Dorm Booking Split Payment (Planned)"]
  end

  subgraph OwnerUC ["Owner / Agent Actions"]
    UC14["UC-14 Create / Edit Listing & Photos (Implemented)"]
    UC15["UC-15 Pay 15-day Fee + Tier/Express (Implemented)"]
    UC16["UC-16 Confirm Availability / Mark Rented or Sold (Implemented)"]
    UC17["UC-17 Compare Inquiries (Implemented)"]
    UC18["UC-18 Submit ID Verification (Implemented)"]
  end

  subgraph CheckerUC ["Checker Actions (Implemented)"]
    UC19["UC-19 View Assigned Inspections"]
    UC20["UC-20 Correct Area / Availability & Approve or Reject"]
  end

  subgraph AdminUC ["Admin Actions"]
    UC21["UC-21 Approve / Reject / Suspend Listings (Implemented)"]
    UC22["UC-22 Create & Assign Checkers (Implemented)"]
    UC23["UC-23 Review ID Verifications & Reports (Implemented)"]
    UC24["UC-24 Manage FeeSettings & Trusted Orgs (Implemented)"]
  end

  Guest --> UC01 & UC04 & UC05 & UC06
  Seeker --> UC02 & UC03 & UC07 & UC08 & UC09 & UC10 & UC11 & UC12 & UC13
  Owner --> UC02 & UC03 & UC14 & UC15 & UC16 & UC17 & UC18
  TrustedOrg --> UC14 & UC15 & UC16
  Checker --> UC03 & UC19 & UC20
  Admin --> UC03 & UC21 & UC22 & UC23 & UC24
```
