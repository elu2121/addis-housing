# Addis Housing — Product Backlog (SRS v1.5)

Source of truth: [docs/SRS.md](SRS.md) (Version 1.5, frozen).  
Scope rule: Only **Must** items are committed for Phase 1 MVP. **Should** (`FR-ROOM-01` etc.) and **Could** items are built only if Must scope is stable and explicitly requested.

## Backlog by Module and Phase

| ID | Short description | Priority | Module | Phase |
|---|---|---|---|---|
| FR-AUTH-01 | Register with name, phone/email, password | Must | Authentication and User Management | 1 |
| FR-AUTH-02 | Login with JWT (8h access token, 401 on expired) | Must | Authentication and User Management | 1 |
| FR-AUTH-03 | Logout and password change | Must | Authentication and User Management | 1 |
| FR-AUTH-04 | Seeker/Owner capability flags; seeded Admin | Must | Authentication and User Management | 1 |
| FR-AUTH-05 | Update profile and persisted Amharic/English language | Must | Authentication and User Management | 1 |
| FR-LANG-01 | Bilingual UI and runtime language switching | Must | Authentication and User Management | 1 |
| FR-AUTH-06 | Deactivate account | Should | Authentication and User Management | 1 |
| FR-AUTH-07 | Reset forgotten password via email link | Should | Authentication and User Management | 1 |
| FR-LIST-01 | Create listing with validation and 1–10 photos | Must | Listings, Admin approval, and listing tiers | 2 |
| FR-LIST-02 | Pending status, Admin approve/reject, Owner resubmit | Must | Listings, Admin approval, and listing tiers | 2 |
| FR-LIST-03 | Owner edit, pause, reactivate, mark Rented/Sold/Inactive | Must | Listings, Admin approval, and listing tiers | 2 |
| FR-LIST-04 | Fixed seeded property types (migration-only) | Must | Listings, Admin approval, and listing tiers | 2 |
| FR-TIER-01 | Listing tier (Free default, Featured, Premium) | Must | Listings, Admin approval, and listing tiers | 2 |
| FR-TIER-02 | Distinct tier badges on cards and detail pages | Must | Listings, Admin approval, and listing tiers | 2 |
| FR-TIER-03 | Admin-only tier assignment (no payment) | Must | Listings, Admin approval, and listing tiers | 2 |
| FR-ADM-01 | Admin moderation, tier assignment, user activation, dashboard | Must | Listings, Admin approval, and listing tiers | 2 |
| FR-LIST-05 | Optional listing expiry date and renewal | Should | Listings, Admin approval, and listing tiers | 2 |
| FR-TIER-05 | Admin filter moderation view by tier | Should | Listings, Admin approval, and listing tiers | 2 |
| FR-VER-01 | Submit National ID / Kebele ID / passport / licence photos | Must | National ID verification, Agent verification, and listing limits | 3 |
| FR-VER-02 | Admin review verification with reason and audit | Must | National ID verification, Agent verification, and listing limits | 3 |
| FR-VER-03 | Verification status (None/Pending/Verified/Rejected) badge | Must | National ID verification, Agent verification, and listing limits | 3 |
| FR-VER-04 | Agent must be Verified before listing approval | Must | National ID verification, Agent verification, and listing limits | 3 |
| FR-VER-05 | Store ID photos outside web root; audit-log access | Must | National ID verification, Agent verification, and listing limits | 3 |
| FR-VER-06 | Delete ID photos 30 days after decision | Must | National ID verification, Agent verification, and listing limits | 3 |
| FR-SCAM-03 | Unverified (2 active, 5/day) vs Verified (20 active) limits | Must | National ID verification, Agent verification, and listing limits | 3 |
| FR-VER-07 | UI notice: Verified does not prove ownership | Should | National ID verification, Agent verification, and listing limits | 3 |
| FR-SRCH-01 | Search and filter approved listings in Addis Ababa | Must | Search and filters | 4 |
| FR-TIER-04 | Default search ordering: Premium, Featured, Free | Must | Search and filters | 4 |
| FR-SHORT-01 | Short-term search (Per day / Per week) | Should | Search and filters | 4 |
| FR-NEED-01 | Create, edit, pause, delete Housing Needs | Must | Housing Needs, matching, and notifications | 5 |
| FR-NEED-02 | Async matching on approval/Need change; MatchAlert | Must | Housing Needs, matching, and notifications | 5 |
| FR-NEED-03 | In-app MatchAlert notifications; preferred affects order/text | Must | Housing Needs, matching, and notifications | 5 |
| FR-NEED-04 | View MatchAlerts and open matching listing | Must | Housing Needs, matching, and notifications | 5 |
| FR-NEED-05 | Save incomplete Need without running matching | Must | Housing Needs, matching, and notifications | 5 |
| FR-NOTIF-01 | In-app notifications for MatchAlerts and status changes | Must | Housing Needs, matching, and notifications | 5 |
| FR-NEED-06 | Re-evaluate matching on material listing edit/removal | Should | Housing Needs, matching, and notifications | 5 |
| FR-INQ-01 | Submit Inquiry on approved listing | Must | Inquiries and favorites | 6 |
| FR-INQ-02 | Owner side-by-side objective inquiry comparison | Must | Inquiries and favorites | 6 |
| FR-INQ-03 | Owner update inquiry status and close process | Must | Inquiries and favorites | 6 |
| FR-INQ-04 | Contact visibility rules (login for owner; status for seeker) | Must | Inquiries and favorites | 6 |
| FR-INQ-05 | Prevent inquiry on own listing | Must | Inquiries and favorites | 6 |
| FR-INQ-06 | Max one inquiry per Seeker per listing | Must | Inquiries and favorites | 6 |
| FR-FAV-01 | Favorite and unfavorite listings | Must | Inquiries and favorites | 6 |
| FR-INQ-07 | Withdraw inquiry before Selected | Should | Inquiries and favorites | 6 |
| FR-SCAM-01 | Report approved listing with reason (once per user) | Must | Reports and automatic listing suspension | 7 |
| FR-SCAM-02 | Auto-suspend listing at 3 distinct user reports | Must | Reports and automatic listing suspension | 7 |
| FR-SCAM-04 | Safety notice, poster type, and Verified badge on detail page | Must | Reports and automatic listing suspension | 7 |
| FR-RPT-01 | Report another user for Admin review | Should | Reports and automatic listing suspension | 7 |
| FR-ROOM-01 | Publish and browse roommate posts in Addis Ababa | Should | Roommate posts (Should) | 8 |
| FR-GRP-01 | Organization group accommodation requests | Could | Future / Stretch | 8 |
| — | Unit tests, bilingual polish, seed data, deployment | Must | Testing, documentation, and deployment | 9 |

---

## Cross-Cutting Rules & Non-Functional Requirements

- **Phase 1 (Auth):** `BR-12` (multi-capability), `NFR-SEC-01` (adaptive password hashing), `NFR-SEC-02` (JWT + 401/403), `NFR-SEC-05` (login rate limiting), `NFR-LOC-01` (persisted language), `SR-02`, `SR-04`.
- **Phase 2 (Listings & Tiers):** `BR-01` (Addis Ababa only), `BR-02` (Admin approval), `BR-07`, `BR-08` (tiers & ordering), `BR-09` (seeded property types), `BR-13` (no payments), `BR-18` (Admin cannot edit content), `NFR-SEC-04` (photo limits ≤5 MB, ≤10, JPEG/PNG/WebP).
- **Phase 3 (Verification & Limits):** `BR-06` (Agent must be Verified), `BR-10` (Verified badge & limits), `BR-11` (audit-logged moderation), `NFR-SEC-03` (ID photo access & 30-day retention), `SR-03`, `SR-05`, `SR-06`.
- **Phase 4 (Search):** `BR-01`, `BR-08`, `NFR-PERF-01` (search < 3s for 500+ listings).
- **Phase 5 (Matching & Notifications):** `BR-03` (required vs preferred), `BR-04` (unique MatchAlert), `BR-14` (in-app notifications), `BR-17` (incomplete Needs), `NFR-PERF-02` (matching < 30s for 1,000 Needs).
- **Phase 6 (Inquiries & Favorites):** `BR-05` (no auto-scoring/protected-attribute ranking), `BR-15` (contact visibility & 1 inquiry/listing), `SR-01` (own-resource access).
- **Phase 7 (Reports & Anti-Scam):** `BR-11`, `BR-16` (3-report auto-suspend), `NFR-USAB-02` (bilingual safety notices).
- **Phase 9 (Platform-wide):** `NFR-PERF-03` (50 concurrent users), `NFR-REL-01`, `NFR-USAB-01` (360px responsive), `NFR-MAINT-01` (4-layer Clean Architecture + EF Core migrations), `NFR-MAINT-02` (externalized secrets), `NFR-LOC-02`, `NFR-COMPAT-01`, `NFR-SEC-06`.
