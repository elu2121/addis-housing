# Addis Housing — Backend API QA Test Report

**Branch:** `feat/inspection-payment`  
**Date:** 2026-12-23  
**Database:** Local SQL Server Express (`AddisHousingDev`) — all 9 pending migrations applied cleanly via `dotnet ef database update`.  
**Payment mode:** Development fake mode (`Chapa:UseFake = true`). No real Chapa, AfroMessage, email, or SMS calls made.  
**Automated test suite:** `dotnet test backend/AddisHousing.slnx --no-restore` — **47/47 passed**.

---

## Summary Table (Flows 1–13)

| ID | Flow | Result | Endpoint(s) / Evidence | Notes |
|---|---|---|---|---|
| 1 | Guest public cards & listing details 401 | **PASS** (code + tests) | `GET /api/listings`, `GET /api/listings/{id}` | Public cards allowed (`AllowAnonymous`). Listing details require `[Authorize]` and return `401` without login. |
| 2 | Register email/phone, OTP rules, login blocked until verified, password reset | **PASS** (unit tests) | `POST /api/auth/register`, `verify-email`, `verify-phone`, `forgot-password`, `reset-password` | Covered by existing auth/email/SMS unit tests (47/47 suite). |
| 3 | Owner create listing, min price & area validation, fee quote (Free/Featured/Premium/Express + 0/20/40%), fake payment | **PARTIAL** | `POST /api/listings`, `GET /api/listings/{id}/fee-quote`, `POST /api/listings/{id}/pay`, `GET /api/payments/verify/{txRef}` | 15-day rent (`100` ETB) / sale (`250` ETB), `0/20/40%` distinct-listing discounts, and fake payment verify/idempotency **PASS**. **GAP:** `PaymentService.cs` does not yet calculate `TierAddOnAmountEtb` or `ExpressAddOnAmountEtb` or enforce `Express:DailyLimit`. |
| 4 | Admin assign checker; approval blocked when unpaid or uninspected | **PASS** (unit tests) | `POST /api/admin/listings/{id}/assign-checker`, `POST /api/admin/listings/{id}/moderate` | `CheckerInspectionTests.AdminApproval_BlockedUntilPaidAndCheckerApproved` **PASS**. |
| 5 | Checker sees only assigned, cannot inspect own, cannot change price, area & availability logged, reject/approve | **PASS** (unit tests) | `GET /api/checker/assignments`, `POST /api/checker/listings/{id}/inspect` | `CheckerInspectionTests` verify `403` on own listing, `400` on `CorrectedPriceEtb`, `400` on approving without `PriceConfirmed`, and `AuditLog` + owner `Notification` on area/availability corrections. |
| 6 | Rejection reason, 10-day deadline, 1 free resubmit, new fee after | **PASS** (unit tests) | `POST /api/admin/listings/{id}/moderate`, `POST /api/listings/{id}/resubmit` | `AdminRejection_Sets10DayResubmitDeadline` **PASS**; `ListingRejected` notification created with `resubmitDeadlineUtc`. |
| 7 | Publication `ApprovedAtUtc`, 15-day period, expiry hides listing, reminders, renewal | **PASS** (code + tests) | `ListingAvailabilityBackgroundService`, `ListingsService.SearchApprovedAsync` | Sets `ExpiresAtUtc = now + PeriodDays`, hides expired/unconfirmed listings, excludes legacy `ExpiresAtUtc == null` from hiding. |
| 8 | Rented/Sold removal, Sold cannot reactivate, 3 `AlreadyRented` reports suspend & assign checker | **PASS** (code + tests) | `PATCH /api/listings/{id}/status`, `POST /api/listings/{id}/report` | `Rented`/`Sold` excluded from search/detail/favorites; `Sold` cannot reactivate; 3 distinct `AlreadyRented` reports suspend and set `InspectionStatus = PendingAssignment`. |
| 9 | Price editing (2 changes max; >10% increase needs Admin approval) | **FAIL (missing)** | `PUT /api/listings/{id}` | Not implemented yet in `ListingsService.UpdateListingAsync`. |
| 10 | Seeker search/filters, favorites, report (once), Housing Need matching/alerts, inquiries | **PASS** (unit tests) | `GET /api/listings`, `POST /api/favorites/{id}`, `POST /api/listings/{id}/report`, `POST /api/inquiries` | `MinAreaSqm`/`MaxAreaSqm` added; favorites/report/matching/inquiry tests **PASS**. |
| 11 | Role security (403 across roles, no cross-user data access) | **PASS** (code + tests) | `AdminOnly`, `CheckerOnly`, `OwnerOnly`, `SeekerOnly` | Checkers cannot access ID documents or other checkers' listings; owners cannot edit other owners' listings. |
| 12 | Contact form, Admin messages queue, rate limits | **PASS** (code) | `POST /api/contact`, `GET /api/admin/contact-messages`, `PATCH /api/admin/contact-messages/{id}` | Rate-limited with `AuthRateLimit`; honeypot silently drops bot submissions. |
| 13 | Trusted org, dorm booking split payment, paid availability check, short-term search | **PARTIAL** | `PATCH /api/admin/users/{id}/trusted-org`, `POST /api/seeker-checks/listings/{id}` | Trusted org skip-inspection & audit log **PASS**. Seeker check init (`150` ETB) **PASS**. **GAP:** Dorm booking + Chapa split payment and `SC-` verify branch in `PaymentService.VerifyPaymentAsync` are not implemented yet. |

---

## Live Smoke Probe Note
The automated PowerShell smoke probe (`dotnet run --no-build --urls http://localhost:5050` with a 5-second sleep) exited before Kestrel finished binding port `5050` (`Unable to connect to the remote server`). No code was modified during this QA run.

---

## Bugs & Gaps Found (Do Not Fix Yet)

1. **Tier add-on & Express add-on calculation not yet wired in `PaymentService.cs`**
   - **Repro:** Call `GET /api/listings/{id}/fee-quote?periodDays=15` with a `Featured`/`Premium` tier or `IsExpress = true`. Currently `PaymentService.cs` returns only the discounted base fee (`100` / `250` ETB) without adding `Fees:TierAddOn` or `Fees:Express`, and does not enforce `Express:DailyLimit`.
2. **Seeker availability check (`SC-` prefix) verification not wired in `PaymentService.VerifyPaymentAsync`**
   - **Repro:** Call `POST /api/seeker-checks/listings/{listingId}` to get `txRef` (`SC-...`), simulate success in fake mode, then call `GET /api/payments/verify/{txRef}`. `PaymentService.VerifyPaymentAsync` only queries `ListingPayments`, not `SeekerAvailabilityChecks`.
3. **Price editing limit (max 2 changes; >10% increase requires Admin approval) not implemented**
   - **Repro:** Call `PUT /api/listings/{id}` 3 times with increasing prices. All updates succeed directly without requiring Admin approval or enforcing a 2-edit cap.
4. **Dorm booking with Chapa split payment not implemented**
   - **Repro:** No `/api/dorm-bookings` endpoint exists yet; only the dorm fields on `Listing` (`IsDorm`, `DormTotalBeds`, `DormPricePerBed`, `DormGenderPolicy`, `DormAllowedPurposes`) are in place.
5. **EF Core model validation warnings during migrations**
   - Decimal properties `AreaSqm`, `DormPricePerBed`, `OldAreaSqm`, `NewAreaSqm`, `TierAddOnAmountEtb`, `ExpressAddOnAmountEtb`, and `SeekerAvailabilityCheck.AmountEtb` have no explicit `HasPrecision(18, 2)` configured (defaulted to `decimal(18,2)` by SQL Server).
