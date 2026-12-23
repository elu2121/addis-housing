# Addis Housing — Must Requirements Status

Checked against actual repository code on branch `feat/must-completion`.

| ID | Backend | Frontend | Notes |
|---|---|---|---|
| FR-AUTH-01 | done | done | Register with email/phone, OTP verification |
| FR-AUTH-02 | done | done | JWT 8h access token, 401 handling |
| FR-AUTH-03 | done | done | Logout (204) and change password |
| FR-AUTH-04 | done | done | `IsSeeker`/`IsOwner`/`IsAdmin` flags, seeded Admin |
| FR-AUTH-05 | done | done | Profile update and persisted `en`/`am` language |
| FR-LIST-01 | done | done | Create listing with 1–10 photos outside `wwwroot` |
| FR-LIST-02 | done | done | Pending/Approve/Reject/Resubmit |
| FR-LIST-03 | done | done | Owner lifecycle status + photo add/remove (1–10) on edit page |
| FR-LIST-04 | done | done | 12 seeded property types |
| FR-TIER-01 | done | done | Default `Free`, `Featured`, `Premium` |
| FR-TIER-02 | done | done | Tier badges on cards and detail page |
| FR-TIER-03 | done | done | Admin-only tier assignment (no payment) |
| FR-TIER-04 | done | done | Search order: `Premium -> Featured -> Free` |
| FR-NEED-01 | done | done | Create/edit/pause/delete Housing Needs |
| FR-NEED-02 | done | done | Matching on Need create/update & listing approval |
| FR-NEED-03 | done | done | In-app MatchAlerts with preferred facilities in params |
| FR-NEED-04 | done | done | View MatchAlerts and open listing |
| FR-NEED-05 | done | done | Incomplete Need saved without matching |
| FR-INQ-01 | done | done | Submit inquiry on approved listing |
| FR-INQ-02 | done | done | Side-by-side neutral owner comparison |
| FR-INQ-03 | done | done | Owner update inquiry status |
| FR-INQ-04 | done | done | Owner phone masked for guests; seeker contact revealed on Shortlisted/Contacted/Selected |
| FR-INQ-05 | done | done | Reject inquiry on own listing |
| FR-INQ-06 | done | done | Unique `(SeekerId, ListingId)` |
| FR-SCAM-01 | done | done | Report approved listing once per user |
| FR-SCAM-02 | done | done | Auto-suspend at 3 distinct reporters |
| FR-SCAM-03 | done | done | Unverified (2 active, 5/day) vs Verified (20 active) |
| FR-SCAM-04 | done | done | Bilingual safety notice + Verified badge |
| FR-VER-01 | done | done | Submit ID document photos |
| FR-VER-02 | done | done | Admin review verification with reason and audit |
| FR-VER-03 | done | done | Status `None`/`Pending`/`Verified`/`Rejected` |
| FR-VER-04 | done | done | Agent must be Verified before listing approval |
| FR-VER-05 | done | done | ID photos stored outside `wwwroot`, 403 + audit log |
| FR-VER-06 | done | n/a | `VerificationPhotoCleanupService` deletes ID photos 30 days after decision + unit test |
| FR-SRCH-01 | done | done | Search/filter approved listings in Addis Ababa |
| FR-FAV-01 | done | done | Favorite and unfavorite listings |
| FR-NOTIF-01 | done | done | In-app notifications + unread badge |
| FR-ADM-01 | done | done | Dashboard, moderation forms, and queue tables (en/am) |
| FR-LANG-01 | done | done | `en`/`am` translations with persistence |

## Payment, Inspection, Expiry & Availability (Branch: `feat/inspection-payment`)

| Area | Backend | Frontend | Notes |
|---|---|---|---|
| Payment & Fees (15d, discount) | done | done | Chapa initialize/verify (`Chapa:SecretKey`), 15-day period (rent 100, sale 250 ETB), distinct-listing discounts (20%/40%), `/payments/verify` |
| Development Fake Payment Mode | done | done | `Chapa:UseFake` in Development only (`/payments/fake`), ignored & logged as error outside Development |
| Checker Role & Inspection | done | done | `IsChecker`, `CheckerOnly`, Admin create/assign checker, `/checker` dashboard with summary cards/tabs/search |
| Checker Edit Restrictions & `AreaSqm` | done | done | Price edits blocked (400); area (m² / ካሬ) & availability editable with audit log + owner notification |
| Admin Checker Workload | done | api | `GET /api/admin/checkers/workload` (open, completed, rejected counts) |
| 10-day Free Resubmit | done | done | Single free correction within 10 days of rejection; deadline + `ListingRejected` notification |
| Owner History Tab | done | done | Active & History tabs (`Rented`, `Sold`, `Inactive`) in EN/AM |
| Expiry & Availability Confirmation | done | done | 5-day expiry reminder, 14d (rent) / 30d (sale) prompts, 7d grace hide, `Confirm Availability`, `"Availability confirmed on <date>"` |
| Contact Us | done | done | `ContactMessage` entity, honeypot + rate-limited `POST /api/contact`, Admin GET/PATCH, `/contact` form |
| Seeker Paid Availability Check | done | done | `SeekerAvailabilityCheck` (150 ETB), Admin assign, Checker report (`CannotVisit` -> `RefundNeeded`), detail CTA |
| Dorms & Short-Term | done | done | Dorm fields on `Listing`, Short-term tab, `PerDay`/`PerWeek` price types |
| Tier Add-On & Express (Urgent) | done | api | Config, schema, `ExpressBoostUntilUtc` ordering, EN/AM keys (`AddTierAddOnAndExpress` migration) |
| Public Property Checker (`/check`) | done | done | Rate-limited `GET /api/listings/{id}/public-check` (no private data) + `/check` page |
| Trusted Organizations | done | api | `IsTrustedOrganization` skips inspection (still requires payment + Admin approval), `PATCH /api/admin/users/{id}/trusted-org` |
| Legacy Approved Listings | done | done | Listings with `ExpiresAtUtc == null` remain visible in search, detail, and favorites |
| Demo Data | done | n/a | Checker user (`checker1@demo.example`), `@demo.example` emails never receive real email |
