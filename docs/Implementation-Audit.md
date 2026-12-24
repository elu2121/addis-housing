# Addis Housing — Honest Implementation Audit

**Branch:** `feat/inspection-payment`  
**Date:** 2026-12-24  
**Code modified:** None (audit only).

---

## 1. Summary Counts by Status

| Status | Count | Description |
|---|---|---|
| **DONE-TESTED** | 12 | Implemented in backend + frontend (or backend service) and covered by automated xUnit tests |
| **DONE-UNTESTED** | 5 | Implemented in code, no dedicated automated test |
| **PARTIAL** | 4 | Some layers complete, missing UI, validation, or tests |
| **MISSING** | 6 | Not yet implemented |

---

## 2. Automated Test Counts Per File

| Test File | `[Fact]` / `[Theory]` Count |
|---|---|
| `AuthServiceTests.cs` | 7 |
| `CheckerInspectionTests.cs` | 6 |
| `EmailAndOtpTests.cs` | 4 |
| `EmailVerificationOtpTests.cs` | 5 |
| `FeeSettingsAndPaymentTests.cs` | 5 |
| `InquiryAndFavoriteTests.cs` | 4 |
| `ListingsServiceTests.cs` | 4 |
| `MatchingServiceTests.cs` | 3 |
| `ModerationTests.cs` | 6 |
| `PaymentServiceTests.cs` | 3 |
| `PhoneVerificationOtpTests.cs` | 5 |
| **Total** | **52** |

Verified live: `dotnet test backend/AddisHousing.slnx --no-restore` → **52 / 52 Passed**.

---

## 3. FeeSetting Table Verification

- **Does `PaymentService.GetFeeQuoteAsync` and `InitializePaymentAsync` read from the `FeeSettings` table?** **YES** — reads `DbSet<FeeSetting>` first, falling back to `IConfiguration` if the key is missing from DB.
- **Proof:** `FeeSettingsAndPaymentTests.FeeQuote_UsesDbFeeSetting_AfterChange_WhileOldPaymentUnchanged` confirms new quotes use the updated DB value while earlier `ListingPayment` records retain their stored amounts.

---

## 4. Module-by-Module Implementation Audit

| Module / Feature | Status | Evidence (File / Endpoint / Test) | Missing / Notes |
|---|---|---|---|
| Auth, JWT (8h), Email & SMS OTP | **DONE-TESTED** | `AuthController.cs`, `AuthService.cs`, `AuthServiceTests.cs`, `EmailVerificationOtpTests.cs`, `PhoneVerificationOtpTests.cs` | — |
| Listings Core, Photos (1–10), `AreaSqm` | **DONE-TESTED** | `ListingsController.cs`, `ListingsService.cs`, `ListingsServiceTests.cs` | `Bathrooms` field not added yet. |
| Search, Filters, Tier Ordering | **DONE-TESTED** | `ListingsService.SearchApprovedAsync`, `listing-search.component.ts` | — |
| Verification & 30-day ID Photo Cleanup | **DONE-TESTED** | `VerificationController.cs`, `VerificationPhotoCleanupService.cs`, `ModerationTests.cs` | — |
| Reporting & 3-Report Auto-Suspend | **DONE-TESTED** | `ListingsService.ReportListingAsync`, `ModerationTests.cs` | — |
| Housing Needs & Matching Engine | **DONE-TESTED** | `HousingNeedsController.cs`, `MatchingService.cs`, `MatchingServiceTests.cs` | — |
| Inquiries & Contact Privacy | **DONE-TESTED** | `InquiriesController.cs`, `InquiryAndFavoriteServices.cs`, `InquiryAndFavoriteTests.cs` | — |
| Favorites | **DONE-TESTED** | `FavoritesController.cs`, `InquiryAndFavoriteTests.cs` | — |
| 15-day Fee Quote, Tier Add-On, Express & Discounts | **DONE-TESTED** | `PaymentService.cs`, `PaymentsController.cs`, `PaymentServiceTests.cs`, `FeeSettingsAndPaymentTests.cs` | — |
| Checker Role, Inspection & Edit Restrictions | **DONE-TESTED** | `CheckerController.cs`, `CheckerService.cs`, `CheckerInspectionTests.cs` | Price edits blocked (400). |
| Seeker Paid Check (`SC-` verify & idempotency) | **DONE-TESTED** | `SeekerChecksController.cs`, `PaymentService.VerifyPaymentAsync`, `FeeSettingsAndPaymentTests.cs` | Full seeker report view & checker photo upload UI pending. |
| Admin FeeSettings API | **DONE-TESTED** | `AdminFeesController.cs`, `FeeSetting.cs`, `FeeSettingsAndPaymentTests.cs` | Admin Angular UI page pending. |
| Development Fake Payment Mode (`/payments/fake`) | **DONE-UNTESTED** | `ChapaPaymentService.cs`, `fake-payment.component.ts` | Ignored outside Development. |
| Owner History Tab | **DONE-UNTESTED** | `owner-listings.component.ts` | Active & History tabs (EN/AM). |
| Contact Us (`/contact`, Honeypot, Rate Limit) | **DONE-UNTESTED** | `ContactController.cs`, `contact.component.ts` | Admin messages UI table pending. |
| Public Property Checker (`/check`) | **DONE-UNTESTED** | `ListingsController.PublicCheck`, `public-check.component.ts` | Rate-limited, zero private data. |
| Trusted Organization Skip-Inspection | **DONE-UNTESTED** | `AdminController.SetTrustedOrganization`, `AdminModerationService.cs` | Admin UI toggle pending. |
| Admin Dashboard (queues, workload, messages, fees) | **PARTIAL** | `AdminController.cs`, `admin-dashboard.component.ts` | Missing UI tables for `fees`, `checkers/workload`, and `contact-messages`. |
| Dorms & Short-Term | **PARTIAL** | `Listing.cs` (`IsDorm`, `DormTotalBeds`, `DormPricePerBed`, `DormGenderPolicy`), `AddDormFields` | Short-term `PerDay`/`PerWeek` filter & dorm editor UI pending. |
| Landing & Header Redesign | **PARTIAL** | `landing.component.ts`, `app.html`, `app.ts`, `app.css` | Uncommitted refinements on working tree awaiting approval. |
| Demo Data (`frontend/public/demo-photos/`) | **PARTIAL** | `DemoDataSeeder.cs`, 15 photos saved in `frontend/public/demo-photos/` | Photos saved locally; wiring into `DemoDataSeeder.cs` pending. |
| `Bathrooms` field on `Listing` | **MISSING** | — | Tracked for next phase. |
| Admin Fees & Pricing Angular Page | **MISSING** | Backend API ready (`AdminFeesController.cs`) | Frontend page not created yet. |
| Price-Editing Limits (Gap 3: max 2 edits, >10% Admin approval) | **MISSING** | — | Not yet implemented in `ListingsService.UpdateListingAsync`. |
| Dorm Bookings + Chapa 5% Split Payment (Gap 4) | **MISSING** | — | No `/api/dorm-bookings` controller yet. |
| Leaflet / OpenStreetMap Neighborhood Map | **MISSING** | — | Not yet added to listing details. |
| 30-Minute Persisted Quote Expiry | **MISSING** | — | Quotes are computed on demand without a 30-min DB TTL. |

---

## 5. Known Bugs & TODOs
- `TODO` / `FIXME` search across `backend/` and `frontend/src/`: **0 matches**.
- EF Core emits decimal precision validation warnings on newer decimal properties (`AreaSqm`, `DormPricePerBed`, `OldAreaSqm`, `NewAreaSqm`, `TierAddOnAmountEtb`, `ExpressAddOnAmountEtb`, `SeekerAvailabilityCheck.AmountEtb`, `FeeSetting.Value`).
- Angular initial bundle budget (`500 kB`) exceeded by `~41 kB` (`541.16 kB`).

---

## 6. Unapplied Migrations
- `20261223081039_AddFeeSettings.cs` (all 18 prior migrations were applied to local `AddisHousingDev`).
