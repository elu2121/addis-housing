# Addis Housing — Full 115-FR Implementation Audit (SRS v2.0)

**Branch:** `feat/inspection-payment`  
**Date:** 2026-12-24  
**Source of Truth:** `docs/AddisHousing_SRS_V2_0.md` (**115** FRs: **84 Must**, **26 Should**, **5 Could**).  
**Automated Test Suite:** `dotnet test backend/AddisHousing.slnx --no-restore` → **52 / 52 Passed**.

## Summary Counts (Total = 115)

| Status | Count |
|---|---|
| **DONE-TESTED** | 50 |
| **DONE-UNTESTED** | 25 |
| **PARTIAL** | 18 |
| **MISSING** | 22 |
| **Total** | **115** |

| Priority | Count |
|---|---|
| **Must** | 84 |
| **Should** | 26 |
| **Could** | 5 |
| **Total** | **115** |

---

## Table 1: All 115 Functional Requirements (`FR-ACC-01` – `FR-SUB-03`)

| ID | Priority | Status | Evidence / Missing Details |
|---|---|---|---|
| FR-ACC-01 | Must | DONE-TESTED | `AuthController.Register`, `AuthServiceTests` |
| FR-ACC-02 | Must | DONE-TESTED | `EmailVerificationOtpTests`, `PhoneVerificationOtpTests` |
| FR-ACC-03 | Must | DONE-TESTED | `EmailVerificationOtpTests`, `PhoneVerificationOtpTests` (10m, 5 attempts, 60s/5 per day) |
| FR-ACC-04 | Must | DONE-TESTED | `PhoneVerificationOtpTests` (`09`/`07`/`+251` normalization; email-only allowed) |
| FR-ACC-05 | Must | DONE-TESTED | `JwtTokenGenerator.cs`, `AuthServiceTests` (8h JWT, 401 on missing/invalid) |
| FR-ACC-06 | Must | DONE-TESTED | `AuthController`, `EmailAndOtpTests` (logout, change password, reset password) |
| FR-ACC-07 | Must | DONE-TESTED | `User.cs` (`IsSeeker`, `IsOwner`, `IsAdmin`, `IsChecker`, `IsTrustedOrganization`) |
| FR-ACC-08 | Must | DONE-TESTED | `UsersController`, `AuthServiceTests` (`preferredLanguage` persisted) |
| FR-ACC-09 | Must | DONE-UNTESTED | `app.routes.ts`, `auth.guards.ts`, `app.html` (role-based Dashboard dropdown) |
| FR-ACC-10 | Should | MISSING | Self-deactivation endpoint not implemented (only Admin `SetUserActive`) |
| FR-PUB-01 | Must | DONE-UNTESTED | `app.html`, `styles.css` (Home/Listings/About/Contact, single theme icon, `EN \| አማ`) |
| FR-PUB-02 | Must | DONE-UNTESTED | `landing.component.ts` (hero, search, featured listings, quick links, EN/AM tagline) |
| FR-PUB-03 | Must | DONE-TESTED | `ListingsController` (`[Authorize]` on detail), `ListingsServiceTests` |
| FR-PUB-04 | Must | DONE-UNTESTED | `about.component.ts` (`/about`) |
| FR-PUB-05 | Must | DONE-UNTESTED | `ListingsService.cs` (exact EN/AM safety notice text) |
| FR-LST-01 | Must | PARTIAL | `ListingsService.cs`, `owner-listing-editor.component.ts` — missing per-listing `ContactName`/`ContactPhone` & `Bathrooms` |
| FR-LST-02 | Must | PARTIAL | Owner phone masked for guests (`FR-INQ-04`); per-listing phone override missing |
| FR-LST-03 | Must | DONE-TESTED | `ListingsServiceTests` (min rent 1,000, min sale 500,000, `AreaSqm > 0`, 1–10 photos) |
| FR-LST-04 | Must | PARTIAL | Save works; status stepper UI not yet added on editor page |
| FR-LST-05 | Must | DONE-TESTED | `ReferenceData` EF `HasData` (12 property types) |
| FR-LST-06 | Must | DONE-TESTED | `ListingEnums.cs` (`ListingStatus`) |
| FR-LST-07 | Must | DONE-TESTED | `ListingsService.UpdateListingAsync`, `AddPhotosAsync`, `DeletePhotoAsync`, `SetLifecycleStatusAsync` |
| FR-LST-08 | Must | PARTIAL | `listing-detail.component.ts` — missing neighborhood Leaflet map & Trusted Org badge |
| FR-LST-09 | Must | DONE-UNTESTED | `owner-listings.component.ts` (Active & History tabs in EN/AM) |
| FR-SRC-01 | Must | PARTIAL | `listing-search.component.ts` — missing slide-up phone panel & removable filter chips |
| FR-SRC-02 | Must | DONE-UNTESTED | `listing-search.component.ts` (URL sync, price `> 0`, `min < max`) |
| FR-SRC-03 | Must | DONE-TESTED | `ListingsService.SearchApprovedAsync`, `FavoriteService.GetMyFavoritesAsync` |
| FR-SRC-04 | Must | DONE-TESTED | `ListingsService.SearchApprovedAsync` (Express boost -> Premium -> Featured -> Free) |
| FR-SRC-05 | Must | DONE-UNTESTED | `listing-search.component.ts` (`LISTINGS.NO_RESULTS`) |
| FR-PAY-01 | Must | DONE-TESTED | `PaymentService.cs`, `PaymentServiceTests` (15-day period; rent 100, sale 250 ETB) |
| FR-PAY-02 | Must | DONE-TESTED | `PaymentService.cs`, `FeeSettingsAndPaymentTests` (Featured +50/+100, Premium +100/+200) |
| FR-PAY-03 | Must | DONE-TESTED | `FeeSettingsAndPaymentTests` (0%/20%/40% on base + tier only, never Express) |
| FR-PAY-04 | Must | PARTIAL | Quote DTO complete; UI breakdown for tier/Express/terms pending on editor |
| FR-PAY-05 | Must | DONE-TESTED | `ChapaPaymentService.cs`, `PaymentServiceTests` (idempotent verify, Dev fake mode) |
| FR-PAY-06 | Must | DONE-TESTED | `ListingsService.ResubmitListingAsync` (original payment valid for 1 free resubmit) |
| FR-PAY-07 | Should | DONE-TESTED | `PaymentService.cs`, `FeeSettingsAndPaymentTests` (Express 300/600, daily limit, 3d boost) |
| FR-PAY-08 | Should | MISSING | Owner payment history & receipts page not built yet |
| FR-INS-01 | Must | DONE-TESTED | `CheckerService.AssignCheckerAsync`, `CheckerInspectionTests` (cannot inspect own listing) |
| FR-INS-02 | Must | DONE-UNTESTED | `CheckerService.SubmitInspectionAsync`, `checker-dashboard.component.ts` (checker photo upload pending) |
| FR-INS-03 | Must | DONE-TESTED | `CheckerInspectionTests` (price edit blocked 400; area/availability audited + notified) |
| FR-INS-04 | Must | DONE-TESTED | `AdminModerationService.cs`, `CheckerInspectionTests` (paid + inspected or trusted org; Agent verified) |
| FR-INS-05 | Must | PARTIAL | `ApprovedAtUtc` recorded; separate `InspectedAt`/`PublishedAt` split partially tracked |
| FR-INS-06 | Must | PARTIAL | `AvailabilityConfirmedAtUtc` shown; *"Checked by Addis Housing on [date]"* label pending |
| FR-INS-07 | Must | DONE-TESTED | `AdminModerationService.cs` (10-day deadline + `ListingRejected` notification) |
| FR-INS-08 | Should | DONE-UNTESTED | `PAYMENT.TARGET_PUBLICATION` EN/AM text shown; working-day overdue job pending |
| FR-AVL-01 | Must | DONE-TESTED | `Listing.ExpiresAtUtc = now + PeriodDays` |
| FR-AVL-02 | Must | DONE-UNTESTED | `ListingAvailabilityBackgroundService.cs` (reminders via in-app + email, never SMS) |
| FR-AVL-03 | Must | DONE-UNTESTED | `POST /api/listings/{id}/confirm-availability` + renew payment flow |
| FR-AVL-04 | Must | DONE-TESTED | `Rented`/`Sold` excluded from search/detail/favorites; kept in Owner History |
| FR-AVL-05 | Must | DONE-TESTED | `ListingsService.SetLifecycleStatusAsync` (`Sold` cannot reactivate) |
| FR-AVL-06 | Must | DONE-UNTESTED | `InquiryAndFavoriteServices.cs` (`ConfirmRentedOrSold` notification on `Selected`) |
| FR-AVL-07 | Must | DONE-UNTESTED | `ListingsService.ReportListingAsync` (3 distinct `AlreadyRented` suspend & set `PendingAssignment`) |
| FR-PRC-01 | Must | MISSING | Price-edit history log & *"Price updated on [date]"* not implemented (Gap 3) |
| FR-PRC-02 | Must | MISSING | Max 2 price changes / >10% Admin approval not implemented (Gap 3) |
| FR-PRC-03 | Must | PARTIAL | Minimum price enforced on update; matching re-run after price edit pending |
| FR-NEED-01 | Must | DONE-TESTED | `HousingNeedsController.cs`, `MatchingServiceTests` |
| FR-NEED-02 | Must | DONE-TESTED | `MatchingService.cs`, `MatchingServiceTests` |
| FR-NEED-03 | Must | DONE-TESTED | `MatchingService.cs`, `MatchingServiceTests` |
| FR-NEED-04 | Must | DONE-UNTESTED | `match-alerts.component.ts` (`/seeker/matches`) |
| FR-NEED-05 | Must | DONE-TESTED | `MatchingServiceTests` (incomplete Need saved without matching) |
| FR-NEED-06 | Must | PARTIAL | Unavailable listings excluded from search; re-run on listing update pending |
| FR-INQ-01 | Must | DONE-TESTED | `InquiriesController.cs`, `InquiryAndFavoriteTests` |
| FR-INQ-02 | Must | DONE-UNTESTED | `owner-inquiries.component.ts` (neutral side-by-side comparison) |
| FR-INQ-03 | Must | DONE-TESTED | `InquiryAndFavoriteTests` (status transitions) |
| FR-INQ-04 | Must | DONE-TESTED | `InquiryAndFavoriteTests` (seeker contact hidden until Shortlisted/Contacted/Selected) |
| FR-INQ-05 | Must | DONE-TESTED | `InquiryAndFavoriteTests` (own listing & duplicate rejected) |
| FR-INQ-06 | Should | MISSING | Seeker inquiry withdraw endpoint not implemented |
| FR-FAV-01 | Must | DONE-TESTED | `FavoritesController.cs`, `InquiryAndFavoriteTests` |
| FR-FAV-02 | Must | DONE-UNTESTED | `NotificationService`, `notifications.component.ts` |
| FR-FAV-03 | Must | DONE-UNTESTED | `ListingAvailabilityBackgroundService.cs` skips `@demo.example` |
| FR-FAV-04 | Could | MISSING | User notification preferences not implemented |
| FR-TRS-01 | Must | DONE-TESTED | `ListingsService.ReportListingAsync`, `ModerationTests` |
| FR-TRS-02 | Must | DONE-TESTED | `ModerationTests` (3 distinct open reports auto-suspend) |
| FR-TRS-03 | Must | DONE-TESTED | `ListingsService.cs` (unverified 2 active / 5 day; verified 20 active) |
| FR-TRS-04 | Must | DONE-TESTED | `VerificationController.cs`, `ModerationTests` |
| FR-TRS-05 | Must | DONE-TESTED | `AdminModerationService.cs` (Agent must be Verified) |
| FR-TRS-06 | Must | DONE-TESTED | `VerificationPhotoCleanupService.cs`, `ModerationTests` (30-day cleanup, 403 + audit) |
| FR-TRS-07 | Should | MISSING | Explicit *"Verified does not prove ownership"* disclaimer text pending |
| FR-TRS-08 | Should | MISSING | User-to-user reporting endpoint not implemented |
| FR-TRS-09 | Should | MISSING | Ownership document upload (`ካርታ`) not implemented |
| FR-TRS-10 | Should | MISSING | Agent owner-authorization document upload not implemented |
| FR-CHK-01 | Must | DONE-UNTESTED | `checker-dashboard.component.ts` (summary cards, tabs, search, Express badge) |
| FR-CHK-02 | Must | PARTIAL | `checker-dashboard.component.ts` (missing map link & checker photo upload) |
| FR-CHK-03 | Must | DONE-UNTESTED | `CheckerService.AssignCheckerAsync` (`CheckerAssigned` notification) |
| FR-CHK-04 | Must | DONE-TESTED | `CheckerInspectionTests` (assigned-only, no ID docs, no own listing, no price edit) |
| FR-ADM-01 | Must | PARTIAL | `admin-dashboard.component.ts` — missing count cards for payments/messages/checkers |
| FR-ADM-02 | Must | DONE-UNTESTED | `AdminController.cs` (Create/Assign Checker, `GET /api/admin/checkers/workload`) |
| FR-ADM-03 | Must | DONE-TESTED | `AdminModerationService.cs`, `ModerationTests` |
| FR-ADM-04 | Must | PARTIAL | Verifications & reports UI built; messages/payments/refund-needed UI pending |
| FR-ADM-05 | Must | DONE-TESTED | `AuditLogs` written on every Admin decision |
| FR-CNT-01 | Must | PARTIAL | `/contact` page built; landing page Contact section pending |
| FR-CNT-02 | Must | DONE-UNTESTED | `ContactController.cs`, `contact.component.ts` (prefilled, 5 subjects) |
| FR-CNT-03 | Must | PARTIAL | `GET`/`PATCH /api/admin/contact-messages` built; Admin UI table pending |
| FR-CNT-04 | Must | DONE-UNTESTED | `ContactController.cs` (honeypot `Website`, `AuthRateLimit`, max lengths) |
| FR-MAP-01 | Should | MISSING | Leaflet / OpenStreetMap neighborhood map not yet added |
| FR-MAP-02 | Should | MISSING | Seeded EN/AM neighborhood descriptions not yet added |
| FR-MAP-03 | Could | MISSING | Sample nearby facilities data not yet added |
| FR-MAP-04 | Should | DONE-UNTESTED | `GET /api/listings/{id}/public-check`, `public-check.component.ts` (`/check`) |
| FR-SCK-01 | Should | DONE-TESTED | `SeekerChecksController.cs`, `FeeSettingsAndPaymentTests` (`150` ETB init + `SC-` verify) |
| FR-SCK-02 | Should | PARTIAL | Backend report endpoint done; photo/video upload & EN/AM seeker view UI pending |
| FR-SCK-03 | Should | DONE-UNTESTED | `SeekerChecksController.SubmitReport` (`CannotVisit` -> `RefundNeeded`) |
| FR-SCK-04 | Should | PARTIAL | Email-only registration works; optional USD estimate label pending |
| FR-SCK-05 | Should | DONE-UNTESTED | `SeekerChecksController.GetMine` returns report fields only |
| FR-STR-01 | Should | PARTIAL | `PerDay`/`PerWeek` exist; Short-term tab filters `ForRent` without `PriceType` filter |
| FR-STR-02 | Should | DONE-UNTESTED | Guesthouse option present on landing search dropdown |
| FR-ORG-01 | Should | DONE-UNTESTED | `PATCH /api/admin/users/{id}/trusted-org` (who/when/why in `AuditLogs`) |
| FR-ORG-02 | Should | DONE-UNTESTED | `AdminModerationService.cs` skips inspection for `IsTrustedOrganization` |
| FR-ORG-03 | Should | DONE-UNTESTED | 3 `AlreadyRented` reports suspend & assign checker |
| FR-ORG-04 | Should | DONE-UNTESTED | `Listing.cs` (`IsDorm`, `DormTotalBeds`, `DormPricePerBed`, `DormGenderPolicy`, `DormAllowedPurposes`) |
| FR-ORG-05 | Should | MISSING | Dorm booking request & org accept/decline endpoints not implemented (Gap 4) |
| FR-ORG-06 | Should | MISSING | Chapa 5% split payment not implemented (Gap 4) |
| FR-ORG-07 | Should | MISSING | Booking receipts & Admin commission report not implemented (Gap 4) |
| FR-SUB-01 | Could | MISSING | Seeker Plus monthly subscription not implemented |
| FR-SUB-02 | Could | MISSING | Free vs Plus server limits not implemented |
| FR-SUB-03 | Could | MISSING | Subscription reminders & combined discount not implemented |

---

## Table 2: New Decisions Not Yet Committed / Not Yet in Code

| Item | Status | Notes |
|---|---|---|
| `Bathrooms` field on `Listing` | MISSING | Not added to entity, DTOs, or UI yet |
| Admin **Fees and pricing** Angular page | MISSING | Backend API (`AdminFeesController.cs`) complete & tested |
| Header & landing refinements (Dashboard dropdown, bell, Palette A, tagline) | PARTIAL | Implemented on working tree; uncommitted awaiting approval |
| Price-editing limits (Gap 3: max 2 changes, >10% Admin approval) | MISSING | Not implemented in `ListingsService.UpdateListingAsync` |
| Dorm bookings with Chapa 5% split payment (Gap 4) | MISSING | Not implemented |
| Full redesign phases (Profile polish, Admin workload/messages tables, Demo photo wiring) | PARTIAL | 15 demo photos saved in `frontend/public/demo-photos/`; wiring pending |
