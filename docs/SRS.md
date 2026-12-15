# Addis Housing — Software Requirements Specification (SRS)

**Debre Berhan University**  
College of Computing — Department of Software Engineering  
*Prepared as part of an Academic Full-Stack Software Development Internship Project*

| Item | Value |
|---|---|
| **Document Version** | 1.5 |
| **Date** | December 2026 |
| **Project Duration** | 8 Weeks (Phase 1 Academic MVP) |
| **Languages** | Amharic and English |
| **Geographic Scope** | Addis Ababa only |
| **Document Type** | Software Requirements Specification |

---

## Document History

| Version | Description |
|---|---|
| v1.0 | Initial draft |
| v1.1 | First full SRS under earlier project name |
| v1.2 | Mentor feedback applied; renamed to Addis Housing; MoSCoW and matching specification introduced |
| v1.3 | Corrections for tiers consistency, anti-scam, National ID, inquiry contact rules, acceptance criteria, and plan structure |
| v1.4 | Professional review: clarified Free/Featured/Premium differences; strengthened Housing Need matching; improved requirement testability, business rules, NFRs, security/privacy, acceptance criteria, and academic consistency; Phase 1 vs future enhancements separated clearly |
| v1.5 | Applied decisions: seeded reference data, access token only, Admin powers clarified |

---

## 1. Introduction

### 1.1 Purpose
This Software Requirements Specification (SRS) defines the requirements for **Addis Housing**, a web-based platform that supports housing discovery and accommodation search within Addis Ababa. The document describes what the system shall do, who uses it, the rules it must follow, and how success of the Phase 1 academic MVP will be judged. It is intended as the primary requirements reference for development, testing, and academic evaluation. Design and implementation decisions belong in a separate Software Design Document (SDD) and are not included here.

### 1.2 Project Scope and MoSCoW Prioritization
**Geographic scope:** Addis Housing operates only within **Addis Ababa**. Listings, searches, saved Housing Needs, and related activity are limited to controlled Addis Ababa neighborhoods.

Requirements are prioritized with MoSCoW. Only **Must** items are committed for the Phase 1 academic MVP that will be demonstrated. Should and Could items are stretch goals. Won’t items are explicitly out of scope for Phase 1.

| Priority | Modules / Capabilities | Rationale |
|---|---|---|
| **Must** (Phase 1 MVP) | Authentication and profiles; listing create/edit/moderate; tier field and badge (Admin-assigned); Free tier as default; Housing Need + matching alerts; Inquiry and owner comparison; search and filters; favorites; in-app notifications; Admin moderation; Amharic/English UI; controlled property types; National ID verification workflow; anti-scam reporting, limits, and safety notice | Core value of the project: structured listings, match alerts, inquiry comparison, and basic trust controls. These must be complete, testable, and demoable. |
| **Should** | Roommate posts; short-term (daily/weekly) search; Featured/Premium search placement ordering; report a user; listing expiry/renewal; password reset by email; inquiry withdraw; notification preferences | Valuable but secondary. Implemented only if Must scope is stable. |
| **Could** | Group/organization requests; nearby-neighborhood matching; landmark search; email alerts | Optional. Built only if time remains after Should. |
| **Won’t** (Phase 1) | Online payments or subscriptions for tiers; escrow or rent collection; native mobile apps; government title-database integration; advanced automated fraud models | Explicitly excluded from Phase 1. May appear as future enhancements. |

*The report and demonstration must state clearly what was implemented, what was designed only, and what remains future work. A smaller working system is preferred to a larger unfinished one.*

### 1.3 Problem Statement
Accommodation information in Addis Ababa is scattered across Telegram and Facebook groups, informal brokers (delalas), personal networks, and physical noticeboards. Seekers often search repeatedly and still miss suitable new listings. There is no reliable way to store housing preferences and receive alerts when matching properties appear. Owners who receive many interested parties lack a structured way to compare them. Trust remains a persistent concern: misleading listings and unverified posters increase scam risk.

| Channel | Strengths | Limitations |
|---|---|---|
| Telegram / Facebook groups | Wide reach, free, familiar | No structured search, no saved needs, no alerts, weak comparison, trust issues |
| Informal brokers (delalas) | Local knowledge, negotiation support | Opaque fees, limited choice, dependence on one intermediary |
| Online classifieds / noticeboards | Some structure, public visibility | Often outdated, weak verification, no matching or inquiry workflow |

Addis Housing addresses this gap with structured Addis Ababa listings, saved Housing Needs with automatic match alerts, an inquiry comparison workspace for owners, clear listing tiers, National ID verification, and anti-scam controls, without processing payments in Phase 1.

### 1.4 Project Objectives

#### 1.4.1 General Objective
To design, implement, and deploy a secure web-based platform that enables people in Addis Ababa to discover housing through structured listings and saved-need matching, and that enables owners to manage listings and compare inquiries.

#### 1.4.2 Specific Objectives
- Enable users to register, authenticate with JWT, and manage profiles with Seeker and/or Owner capabilities.
- Allow owners and agents to create and manage listings (purpose, property type, price type, bedrooms, facilities, tier) subject to Admin moderation.
- Allow seekers to create multiple saved Housing Needs and receive in-app match alerts when approved listings satisfy required conditions.
- Provide an inquiry workflow in which seekers express interest and owners compare objective fields and update statuses under defined contact-visibility rules.
- Implement National ID verification and anti-scam controls (reporting, suspension thresholds, listing limits, safety notice).
- Deliver a bilingual (Amharic and English) responsive interface and basic Admin moderation tools.
- Demonstrate the Phase 1 MVP with seed data, test cases derived from matching examples, and a deployed system.
- Treat roommate posts and short-term search as stretch (Should) goals if Must scope is stable.

### 1.5 Intended Audience

| Reader | Use of this document |
|---|---|
| College advisor and examiners | Evaluate scope, requirements quality, and academic depth |
| University / company mentor | Supervise direction and review progress |
| Developer | Implementation and test reference |

### 1.6 Definitions and Abbreviations

| Term | Meaning |
|---|---|
| SRS | Software Requirements Specification |
| JWT | JSON Web Token used for authentication |
| EF Core | Entity Framework Core |
| Housing Need | A seeker’s saved search profile used for automatic matching |
| Inquiry | Expression of interest submitted by a seeker on a listing |
| Seeker / Owner | Capabilities on a user account; one user may hold both |
| Agent | Poster type under Owner capability; must be Verified before listings can be approved |
| Free / Featured / Premium | Listing visibility tiers; badges always shown; placement priority is Phase 1 behavior for ordering |
| MoSCoW | Must, Should, Could, Won’t prioritization |
| Phase 1 MVP | The academic eight-week deliverable that must be demonstrated |

---

## 2. Overall Description

### 2.1 Product Perspective
Addis Housing is a new standalone web application. It is not an extension of an existing system. It replaces fragmented social posts and informal processes with one system focused on Addis Ababa. The intended technology stack for Phase 1 is: Angular (TypeScript) front end; ASP.NET Core Web API (C#) back end organized in Domain, Application, Infrastructure, and Api layers; Microsoft SQL Server with Entity Framework Core; and JWT authentication. No payment gateway is integrated in Phase 1.

### 2.2 Major System Functions (Phase 1 Must-first)
- Registration, login, logout, profile management, and multi-capability roles (a user may be both Seeker and Owner).
- Listing creation, editing, moderation (Pending → Approved / Rejected / Suspended), and lifecycle status (Rented / Sold / Inactive).
- Listing tiers: Free (default), Featured, and Premium, each with a distinct badge; Admin assigns tier in Phase 1.
- Saved Housing Needs with required versus preferred conditions and automatic match alerts.
- Inquiry submission and owner comparison workspace under defined contact-visibility rules.
- Search and filters within Addis Ababa; favorites; in-app notifications.
- National ID verification workflow and anti-scam controls (report, threshold suspend, limits, safety notice).
- Admin moderation, user management, verification review, and tier assignment.
- Bilingual user interface (Amharic and English).
- Should-level: roommate posts, short-term search, Featured/Premium placement ordering, user reporting.

### 2.3 User Classes and Characteristics
Roles are modeled as **capabilities** so that one person can act as both Seeker and Owner. Administrator accounts are seeded. Organization accounts, if enabled later, require Admin approval.

#### 2.3.1 Guest
An unauthenticated visitor may browse approved public listings. Guests must register to save Housing Needs or send inquiries. Guests see “Log in to see contact details” instead of the owner’s phone number.

#### 2.3.2 Registered User (Seeker and/or Owner capabilities)
A registered user may hold Seeker capability, Owner capability, or both.
- **Seeker:** create and manage Housing Needs, receive match alerts, send inquiries, favorite listings, and report listings.
- **Owner:** create and manage listings; choose poster type Owner or Agent; receive and compare inquiries. An Agent must be Verified before any of their listings can be approved.

#### 2.3.3 Organization (Could – future)
A representative of a company or institution who may submit group accommodation requests. Not required for the Phase 1 MVP.

#### 2.3.4 Administrator
A seeded administrator who moderates listings, reviews National ID verifications, manages users and reports, assigns listing tiers, and oversees platform rules. The Admin does not replace the owner’s final decision on inquiries.

### 2.4 Operating Environment

| Part | Environment |
|---|---|
| Client | Modern browsers (Chrome, Edge, Firefox, Safari) on desktop, tablet, and phone |
| Frontend | Angular + TypeScript single-page application |
| Backend | ASP.NET Core Web API (C#), layered: Domain, Application, Infrastructure, Api |
| Database | Microsoft SQL Server with Entity Framework Core migrations |
| Authentication | JWT access token with a fixed lifetime of 8 hours. No refresh token in Phase 1. |
| Server | Windows or Linux host capable of running .NET |

### 2.5 Design and Implementation Constraints
- Eight-week academic schedule; Must features first; firm cut-off for Should and Could.
- Layered architecture (Domain, Application, Infrastructure, Api); modular monolith (not microservices).
- JWT authentication; passwords stored with a strong adaptive hashing algorithm.
- All locations restricted to a controlled Addis Ababa neighborhood list.
- No payment processing in Phase 1.
- National ID photos stored outside the public web folder; access audit-logged; deleted 30 days after decision (proposed retention; confirm).
- Matching runs asynchronously on listing approval and on Housing Need create or update.
- Facilities modeled so that required-facility matching can be evaluated in the database.
- Reference data (property types, neighborhoods, facilities) is seeded. Admin screens for managing it are out of scope for Phase 1.

---

## 3. Functional Requirements

Each requirement has a unique identifier and a MoSCoW priority. Only Must requirements are committed for the Phase 1 MVP. The saved-search entity is named **Housing Need**. The term **Inquiry** is used for expressions of interest. Requirements describe system behavior, not internal design.

### 3.1 Account and Authentication

| ID | Pri. | Statement |
|---|---|---|
| FR-AUTH-01 | Must | The system shall allow a guest to register with name, phone and/or email, and password, and shall reject registration when phone or email is already in use. |
| FR-AUTH-02 | Must | The system shall authenticate users and issue a JWT. Protected endpoints shall reject missing or invalid tokens with HTTP 401. An expired token is rejected with HTTP 401 and the user must log in again. |
| FR-AUTH-03 | Must | The system shall support logout and password change by the authenticated user. |
| FR-AUTH-04 | Must | A user shall be able to hold Seeker capability, Owner capability, or both. Admin accounts are seeded. Organization accounts (if enabled later) require Admin approval. |
| FR-AUTH-05 | Must | Users shall update profile data and preferred language (Amharic or English). The language preference shall persist across sessions. |
| FR-AUTH-06 | Should | Users shall be able to deactivate their account. A deactivated account cannot log in. |
| FR-AUTH-07 | Should | A user shall be able to reset a forgotten password through a link sent by email. |

### 3.2 Listings

| ID | Pri. | Statement |
|---|---|---|
| FR-LIST-01 | Must | An Owner shall create a listing with: title; description; purpose (For rent or For sale); property type (from the official list); Addis Ababa neighborhood; price in ETB; price type (Per month, Per week, Per day, or Total for sale); number of bedrooms; facilities; available-from date (optional available-until); 1 to 10 photos; and poster type (Owner or Agent). Validation: price greater than 0; at least one photo; neighborhood from the controlled list. |
| FR-LIST-02 | Must | A newly submitted listing shall start with status Pending and shall become publicly visible only after Admin approval. A rejected listing shows the rejection reason to its Owner. The Owner may edit it and resubmit, which sets the status back to Pending. |
| FR-LIST-03 | Must | An Owner shall edit, pause, reactivate, or mark their own listings as Rented, Sold, or Inactive. |
| FR-LIST-04 | Must | Property type shall be selected from a fixed list seeded in the database: House, Apartment, Condominium, Studio, Private Room, Shared Room, Office, Shop, Warehouse, Event Hall, Short-term/Serviced, Other. The list changes only through a database migration; there is no Admin screen for it. |
| FR-LIST-05 | Should | A listing may have an optional expiry date. An expired listing shall stop appearing in default search until renewed. |

### 3.3 Listing Tiers (Free, Featured, Premium)
Every listing has exactly one tier. Tiers affect badge display and (in Phase 1) search placement priority. In Phase 1, only an Admin may assign or change a tier. No payment or self-service upgrade exists in Phase 1.

| ID | Pri. | Statement |
|---|---|---|
| FR-TIER-01 | Must | Every listing shall have a tier value of Free, Featured, or Premium. The default for a newly created listing is Free. |
| FR-TIER-02 | Must | The system shall display a distinct visual badge for each tier on listing cards and detail pages: Free (standard presentation), Featured (Featured badge), Premium (Premium badge with distinct visual emphasis). |
| FR-TIER-03 | Must | In Phase 1, only an Admin may change a listing’s tier. Owners and Agents cannot self-upgrade. No payment is requested or processed. |
| FR-TIER-04 | Must | In default search results that apply the same filters, listings shall be ordered by tier priority: Premium first, then Featured, then Free. Within the same tier, listings shall be ordered by most recently approved (or most recently updated) first, unless the user applies an explicit sort (for example by price). |
| FR-TIER-05 | Should | Admin may filter the moderation or listing management view by tier. |

*Future enhancements (not Phase 1): Owner or Agent self-service purchase of Featured or Premium; payment gateway integration; upgrade duration and automatic expiration; automatic downgrade to Free after expiration; payment history and subscription management. These are out of scope for the academic MVP.*

### 3.4 Housing Need and Matching

| ID | Pri. | Statement |
|---|---|---|
| FR-NEED-01 | Must | A Seeker shall create, edit, pause, and delete multiple Housing Needs. Each Need may include purpose, property type(s), neighborhood(s), bedrooms, budget range, move-in window, and facilities, with each facility marked required or preferred. |
| FR-NEED-02 | Must | When a listing is approved, or when a Housing Need is created or updated while active, the system shall evaluate matching and create a MatchAlert (with explanation text) for each pair that satisfies all required conditions, without creating duplicate alerts for the same pair. |
| FR-NEED-03 | Must | MatchAlerts shall be delivered as in-app notifications and shall link to the listing. Preferred conditions shall not determine eligibility; they may affect ordering or explanation text only. |
| FR-NEED-04 | Must | A Seeker shall view all MatchAlerts for their Housing Needs and open the corresponding listing. |
| FR-NEED-05 | Must | If a Housing Need has incomplete required fields (for example missing neighborhood or budget), the system shall still save it but shall not run matching until the minimum required fields for matching are present. The interface shall indicate that matching is inactive until the Need is complete. |
| FR-NEED-06 | Should | If an approved listing’s price, location, bedrooms, or availability changes materially, matching shall be re-evaluated for that listing. If a listing is removed from public view (Rejected, Suspended, Rented, Sold, Inactive), related MatchAlerts shall no longer appear as active matches. |

### 3.5 Inquiry

| ID | Pri. | Statement |
|---|---|---|
| FR-INQ-01 | Must | A Seeker shall submit an Inquiry on an approved listing with intended move-in date, budget confirmation, number of occupants, intended duration, and optional message. |
| FR-INQ-02 | Must | An Owner shall view inquiries on their listings and compare objective fields side by side. The system shall not assign an automatic score or ranking. |
| FR-INQ-03 | Must | An Owner shall update inquiry status among: New, Under Review, Shortlisted, Contacted, Selected, Not Selected, and may close the process when the property is rented or sold. |
| FR-INQ-04 | Must | Contact visibility: (1) The listing owner’s phone is shown on an approved listing only to logged-in users; guests see “Log in to see contact details”. (2) An inquirer’s phone and email are hidden from the owner until the owner sets status to Shortlisted, Contacted, or Selected; until then the owner sees first name and objective fields only. |
| FR-INQ-05 | Must | A user shall not send an inquiry on their own listing. |
| FR-INQ-06 | Must | A Seeker shall have at most one inquiry per listing. |
| FR-INQ-07 | Should | A Seeker shall be able to withdraw an inquiry before the owner sets status to Selected. |

### 3.6 Anti-Scam Controls

| ID | Pri. | Statement |
|---|---|---|
| FR-SCAM-01 | Must | A registered user shall report an approved listing by choosing a reason (Suspicious price, Fake or stolen photos, Already rented, Asks for money before viewing, Other) and optionally adding a note. A user may report the same listing only once. |
| FR-SCAM-02 | Must | When three different users have reported the same listing, the system shall set the listing status to Suspended and place it in the Admin review queue. The Admin shall restore or remove it and record a reason. |
| FR-SCAM-03 | Must | An unverified user may have at most 2 active listings and may create at most 5 listings per day. A verified user may have at most 20 active listings. Attempts beyond these limits shall be rejected with an explanatory message. |
| FR-SCAM-04 | Must | Every listing detail page shall show, in the active language: a safety notice stating that the user should view the property before paying anything and that Addis Housing does not collect payments; the poster type (Owner or Agent); and a Verified or Not verified badge. |
| FR-RPT-01 | Should | Registered users shall be able to report another user. Admins shall review such reports. |

### 3.7 National ID Verification

| ID | Pri. | Statement |
|---|---|---|
| FR-VER-01 | Must | A user shall submit a verification request with photos of one accepted document: Ethiopian National ID, Kebele ID, passport, or driving licence. |
| FR-VER-02 | Must | An Admin shall view pending requests and document photos, and shall approve or reject with a reason. Each decision shall record the reviewer and the time. |
| FR-VER-03 | Must | Verification status shall be one of None, Pending, Verified, or Rejected. A rejected user may submit again. Status shall appear on the profile as a trust badge. |
| FR-VER-04 | Must | A user with poster type Agent must be Verified before any of their listings can be approved. For poster type Owner, verification is optional but grants higher listing limits (FR-SCAM-03). |
| FR-VER-05 | Must | The system shall store document photos and the decision only. It shall not copy the ID number into other tables or expose it to other users. Photos shall be stored outside the public web folder and accessible only to the document owner and Admins; every access shall be audit-logged. |
| FR-VER-06 | Must | Document photos shall be deleted 30 days after the decision (proposed retention period). Status, reviewer, and decision date shall be retained. A user may request deletion of personal data when closing an account. |
| FR-VER-07 | Should | The interface shall state that Verified means an identity document was checked and does not prove ownership of any property. |

### 3.8 Search, Favorites, Notifications, Admin, and Language

| ID | Pri. | Statement |
|---|---|---|
| FR-SRCH-01 | Must | Users shall search and filter approved listings by property type, neighborhood, price range, bedrooms, facilities, and tier within Addis Ababa. Default ordering follows FR-TIER-04. |
| FR-FAV-01 | Must | Registered users shall favorite and unfavorite listings. |
| FR-NOTIF-01 | Must | The system shall create in-app notifications for MatchAlerts and important inquiry or listing status changes. |
| FR-ADM-01 | Must | Admins shall approve, reject, or suspend listings with a recorded reason; assign listing tiers; activate or deactivate users; review verification requests and reports; and view a dashboard of pending tasks. Admins shall not edit the content of a listing. |
| FR-ROOM-01 | Should | Users shall publish and browse roommate offer or request posts within Addis Ababa. |
| FR-SHORT-01 | Should | Users shall search short-term availability where listings use price type Per day or Per week. |
| FR-GRP-01 | Could | Organization users shall submit group accommodation requests; Admins shall update status. |
| FR-LANG-01 | Must | Core navigation, forms, validation messages, safety notices, and notifications shall be available in Amharic and English with runtime language switching that persists for the user. |

---

## 4. Matching Specification

This section specifies the Housing Need matching behavior at requirements level so that it can be implemented and tested consistently.

### 4.1 Process Overview
- A Seeker creates a Housing Need with location, bedrooms, budget, property type, and other criteria, marking conditions as required or preferred.
- The system saves the Housing Need. Matching runs only when minimum required fields for matching are present.
- When a listing is approved, or when a Housing Need is created or updated while active, the system evaluates matches.
- For each pair that satisfies all required conditions, the system creates one MatchAlert with an explanation and notifies the Seeker in-app.
- The Seeker opens the alert and views the matching listing. Multiple listings may match the same Need; each produces its own alert.
- Duplicate alerts for the same Need–Listing pair shall not be created.

### 4.2 Trigger Events
- Listing becomes Approved.
- Housing Need is created or updated while active and complete enough for matching.
- Should: material change to an approved listing’s price, neighborhood, bedrooms, or availability.

### 4.3 Eligibility Rules (Required Conditions)

| Field | Rule |
|---|---|
| Purpose | Exact match when the Housing Need specifies purpose (rent or sale). |
| Property type | Listing type must be in the Need’s accepted type set. |
| Neighborhood | Listing neighborhood must be in the Need’s selected set. |
| Bedrooms | Listing bedrooms greater than or equal to Need minimum when specified. |
| Budget | Listing price less than or equal to Need maximum (and greater than or equal to minimum when set). Currency ETB. |
| Price type | A monthly-rent Need matches only listings with price type Per month. Short-term needs (Should) match Per day or Per week. |
| Availability | Listing availability overlaps the Need window when both are provided. |
| Required facilities | Listing must include all facilities marked required on the Need. |

### 4.4 Preferred Conditions, Duplicates, and Incomplete Needs
Preferred conditions do not block a match; they may influence ordering and the explanation text. Explanation example (English): “Matched on: [neighborhood], up to ETB [budget], [bedrooms]+ bedrooms, required facilities: [list]. Preferred also matched: [list].” An Amharic equivalent shall exist. The system shall enforce uniqueness of `(HousingNeedId, ListingId)` for MatchAlerts. An incomplete Housing Need is saved but does not generate matches until minimum matching fields are present; the UI shall indicate that matching is inactive.

### 4.5 Worked Example
- **Housing Need:** Rent; Apartment; neighborhoods {Megenagna, CMC}; bedrooms ≥ 2; budget ≤ 25,000 ETB; price type monthly; required facilities {Parking, Water tank}.
- **Listing A:** Apartment, Megenagna, 2 bed, 22,000 ETB/month, Parking + Water tank → **Match**.
- **Listing B:** Apartment, Bole, 2 bed, 20,000 ETB/month → **No match** (neighborhood).
- **Listing C:** Apartment, CMC, 3 bed, 28,000 ETB/month → **No match** (budget).

---

## 5. Non-Functional Requirements

Targets below are proposed for the evaluation environment. Figures that need confirmation are marked as such.

### 5.1 Performance
- **NFR-PERF-01:** Listing search and browse shall return first results within 3 seconds for a seed dataset of at least 500 listings on the evaluation environment (proposed target; confirm under expected hardware).
- **NFR-PERF-02:** Matching one newly approved listing against 1,000 active Housing Needs shall complete in under 30 seconds in the background without blocking the approval response (proposed target).
- **NFR-PERF-03:** The deployed MVP shall support at least 50 concurrent logged-in users during evaluation without continuous HTTP 500 errors (proposed target).

### 5.2 Security and Privacy
- **NFR-SEC-01:** Passwords shall be stored using a strong adaptive hashing algorithm (for example ASP.NET Core Identity defaults).
- **NFR-SEC-02:** Protected API endpoints shall require a valid JWT. Capability checks shall be enforced on the server. Wrong capability returns HTTP 403; missing authentication returns HTTP 401.
- **NFR-SEC-03:** National ID photos shall be accessible only to the owning user (limited) and Admin reviewers. Every access shall be audit-logged. Photos shall be deleted 30 days after the verification decision (proposed retention).
- **NFR-SEC-04:** Listing photos shall be limited to max 5 MB each and max 10 per listing, restricted to JPEG/PNG/WebP, and stored outside the public web root or in secured storage.
- **NFR-SEC-05:** Login and other sensitive endpoints shall be rate-limited to reduce brute-force risk.
- **NFR-SEC-06:** Personal data handling shall follow applicable Ethiopian personal-data protection rules. Exact legal citation and consent wording require verification; the final report shall state what was applied.

### 5.3 Reliability, Usability, Maintainability, Localization
- **NFR-REL-01:** Critical write operations (create listing, save Housing Need, send inquiry) shall return clear success or error messages to the user.
- **NFR-USAB-01:** Core flows shall be usable on a viewport width of 360 pixels without horizontal scrolling of primary actions.
- **NFR-USAB-02:** Validation messages, safety notices, and tier badges shall appear in the active language (Amharic or English).
- **NFR-MAINT-01:** The solution structure shall follow Domain, Application, Infrastructure, and Api layers. Database changes shall use EF Core migrations.
- **NFR-MAINT-02:** Configuration and secrets shall be externalized. Secrets shall not be committed to source control.
- **NFR-LOC-01:** Runtime language switching between Amharic and English shall persist for the authenticated user.
- **NFR-LOC-02:** Supported browsers for evaluation: current versions of Chrome, Edge, Firefox, and Safari.
- **NFR-COMPAT-01:** The system shall function on common desktop and mobile form factors used by the evaluation audience.

---

## 6. External Interface Requirements

### 6.1 User Interfaces
The system shall provide: public browse and search; Seeker views for Housing Needs, MatchAlerts, inquiries, and favorites; Owner views for listings and inquiry comparison; Admin views for moderation, verification, users, reports, and tier assignment. Listing cards and detail pages shall show the correct tier badge and safety notice. A language switcher shall be available. Exact visual design is left to the design phase.

### 6.2 Software Interfaces
The Angular client shall communicate with the ASP.NET Core Web API over HTTPS using JSON. Authenticated calls shall carry a JWT. The API shall expose structured error payloads. Swagger/OpenAPI documentation shall be available in the development environment. No third-party payment interface is required in Phase 1.

### 6.3 Hardware Interfaces
No special hardware is required for the Phase 1 MVP beyond standard servers and user devices.

---

## 7. Data Requirements

This section identifies the main data concepts the system must support. Detailed schemas, ER diagrams, and physical design belong in the SDD, not in this SRS.

| Concept | Requirements-level notes |
|---|---|
| User | Capabilities (Seeker, Owner), poster type (Owner or Agent), verification status, preferred language; Admin is seeded |
| Listing | Purpose, property type, neighborhood, price, price type, bedrooms, availability, tier, status, poster type, photos |
| Facility links | Listings and Housing Needs reference facilities; required vs preferred for Needs |
| Housing Need | Seeker-owned criteria; active flag; completeness for matching |
| MatchAlert | Unique per Housing Need and Listing pair; explanation; read state |
| Inquiry | One per Seeker per Listing; status drives contact visibility |
| Verification submission | Document photos, status, reviewer, decision, retention/deletion |
| Report | Reporter, listing, reason; uniqueness per user per listing |
| Audit record | Who, what, when for moderation and ID access |
| Favorite / Notification / Neighborhood | User favorites; in-app notifications; controlled Addis Ababa neighborhood list |

Prices shall be stored in a form suitable for exact ETB amounts (not binary floating point). National ID numbers shall not be copied into unrelated tables.

---

## 8. Business Rules

| ID | Rule |
|---|---|
| BR-01 | All location data and searches are restricted to Addis Ababa controlled neighborhoods. |
| BR-02 | Listings become publicly visible only after Admin approval. |
| BR-03 | Matching eligibility uses required conditions only. Preferred conditions affect explanation or ordering only. |
| BR-04 | No duplicate MatchAlert for the same Housing Need and Listing pair. |
| BR-05 | The Owner makes the final decision on inquiries. The system does not auto-select or rank by protected attributes. |
| BR-06 | Poster type is Owner or Agent. An Agent must be Verified before their listings can be approved. |
| BR-07 | Every listing has exactly one tier (Free default, Featured, or Premium) with a distinct badge. In Phase 1 only Admin changes tier; no payment. |
| BR-08 | In default search with the same filters, order is Premium, then Featured, then Free; within a tier, most recently approved or updated first unless the user chooses another sort. |
| BR-09 | Property type must be chosen from the seeded property type list. |
| BR-10 | Verified users display a Verified badge. Unverified users are limited as in FR-SCAM-03. |
| BR-11 | An Admin may suspend a listing or restrict an account after reports or policy violation. Every such action records the reason and is audit-logged. |
| BR-12 | A single user account may hold both Seeker and Owner capabilities. |
| BR-13 | No online payment, rent collection, or escrow in Phase 1. |
| BR-14 | In-app notifications are the primary channel for MatchAlerts. |
| BR-15 | Contact visibility follows FR-INQ-04. At most one inquiry per Seeker per listing. No inquiry on own listing. |
| BR-16 | Three distinct user reports auto-suspend a listing pending Admin review. |
| BR-17 | An incomplete Housing Need may be saved but does not generate MatchAlerts until minimum matching fields are present. |
| BR-18 | Admin moderation changes only a listing’s status and tier. Listing content is changed only by its Owner. |

---

## 9. Use Cases

| ID | Use Case | Actor | Pri. |
|---|---|---|---|
| UC-01 | Register and log in | Guest / User | Must |
| UC-02 | Browse and search listings | Guest, User | Must |
| UC-03 | Create and manage listing | Owner | Must |
| UC-04 | Moderate listing and assign tier | Admin | Must |
| UC-05 | Create and manage Housing Need | Seeker | Must |
| UC-06 | Receive and open MatchAlert | Seeker | Must |
| UC-07 | Send inquiry | Seeker | Must |
| UC-08 | Compare and manage inquiries | Owner | Must |
| UC-09 | Submit and review National ID verification | User, Admin | Must |
| UC-10 | Report a listing | User, Admin | Must |
| UC-11 | Roommate post | User | Should |
| UC-12 | Switch language | All | Must |

---

## 10. System Workflows

- **10.1 Listing approval and matching:** Owner submits a complete listing → status Pending → Admin approves (Agent must already be Verified) → listing becomes public → matching runs → MatchAlerts and notifications for eligible Housing Needs.
- **10.2 Housing Need lifecycle:** Seeker creates or updates a Need → if complete, matching runs against approved listings → alerts for new pairs only → Seeker opens alerts and listings. Incomplete Needs stay saved without matching.
- **10.3 Inquiry handling:** Seeker sends Inquiry (not on own listing; one per listing) → Owner notified → Owner sees masked contact until Shortlisted, Contacted, or Selected → Owner updates status.
- **10.4 Report and suspend:** User reports listing with reason → at three distinct reporters, status becomes Suspended → Admin review → Admin restores or removes with reason logged.
- **10.5 National ID verification:** User submits accepted document photos → Pending → Admin reviews → Approved or Rejected with reason → trust badge updated → photos deleted after the retention period.
- **10.6 Tier assignment:** Listing created as Free → Admin may set Featured or Premium → badge updates immediately → search ordering reflects tier priority.

---

## 11. Security, Privacy and Authorization

Authorization is enforced on the server. The user interface only hides unavailable actions. Seeker and Owner columns below are capabilities: a user with both may perform both sets of actions.

| Action | Guest | Seeker | Owner | Admin |
|---|---|---|---|---|
| Browse public listings | Yes | Yes | Yes | Yes |
| Save Housing Needs / receive alerts | No | Own | If also Seeker | No |
| Send inquiry | No | Own | If also Seeker | No |
| Create and manage listings | No | No | Own | No |
| Compare inquiries on own listings | No | No | Own | No |
| Report a listing | No | Yes | Yes | Yes |
| Submit verification | No | Own | Own | No |
| Review verification | No | No | No | Yes |
| Assign tier / moderate / manage users | No | No | No | Yes |

- **SR-01:** Users may access only their own Housing Needs, inquiries, and listings unless acting as Admin.
- **SR-02:** HTTP 401 for unauthenticated access to protected resources; HTTP 403 for forbidden capabilities.
- **SR-03:** Verification and moderation decisions are audit-logged.
- **SR-04:** Secrets are never committed to source control.
- **SR-05:** Requests for another user’s ID documents by non-owners who are not Admins return HTTP 403.
- **SR-06:** National ID is collected only to support verification and trust indicators. It is not used to prove property ownership.

---

## 12. Acceptance Criteria

Acceptance criteria are written as testable scenarios for the major Phase 1 behaviors.

- **Authentication:** Given a new phone or email, when the user registers with a valid password, then the account is created and a JWT session can be established. Invalid credentials yield a generic error without revealing which field is wrong. An expired token is rejected with HTTP 401 and requires login again.
- **Listing creation and approval:** Given an Owner, when they submit a complete listing (purpose, price type, bedrooms, at least one photo, neighborhood from the list), then status is Pending. When Admin approves, the listing appears in public search and matching runs. When Admin rejects with a reason, the Owner sees the reason and may edit and resubmit (status returns to Pending).
- **Free tier:** Given a newly created listing, when no Admin action is taken, then the listing is Free and displays the standard (Free) presentation.
- **Featured tier:** Given a Free listing, when an Admin sets tier to Featured, then the Featured badge is shown and, under the same filters, the listing appears above Free listings and below Premium listings. No payment is requested.
- **Premium tier:** Given a listing, when an Admin sets tier to Premium, then the Premium badge is shown and the listing appears above Featured and Free listings under the same filters. No payment is requested.
- **Same-tier ordering:** Given two Free listings, when both match the same search filters and no explicit sort is chosen, then the more recently approved (or updated) listing appears first.
- **Matching:** Given an active, complete Housing Need and an approved listing that satisfies all required conditions, when matching runs, then exactly one MatchAlert exists for the pair and the Seeker receives an in-app notification with explanation. A non-matching listing produces no alert.
- **Incomplete Housing Need:** Given a Housing Need missing minimum matching fields, when it is saved, then it is stored but matching does not run, and the UI indicates that matching is inactive.
- **Inquiry rules:** Given a user’s own listing, when they attempt an inquiry, then the system rejects it. Given an existing inquiry on a listing, when the same Seeker submits another, then the system rejects it.
- **Contact reveal:** Given a New inquiry, when the Owner views the inquiry list, then the inquirer’s phone and email are hidden. When the Owner sets status to Shortlisted, then phone and email become visible.
- **Reports:** Given an approved listing, when three different users report it, then status becomes Suspended and the listing appears in the Admin review queue.
- **Listing limits:** Given an unverified user with two active listings, when they attempt to publish a third, then the system rejects the action with a message that explains the limit.
- **Agent verification gate:** Given an Agent who is not Verified, when an Admin opens their pending listing, then approval is blocked until verification is approved.
- **ID privacy:** Given a submitted ID document, when another user who is not an Admin requests it, then the system returns HTTP 403.
- **Language:** When the user switches to Amharic, then core navigation, validation messages, and the safety notice appear in Amharic.
- **Authorization:** A Seeker calling an Owner-only endpoint receives HTTP 403. A protected endpoint without a JWT receives HTTP 401. Admin cannot edit listing content fields; only status and tier.

---

## 13. Methodology and Eight-Week Plan

Development follows an Agile approach suitable for a single student: a product backlog prioritized by MoSCoW, short iterations, a working increment each week, and regular mentor review.  
- **Definition of Ready:** a requirement has an ID, priority, clear statement, and acceptance idea.  
- **Definition of Done:** implemented, basic test evidence exists, merged, and demoable. Translation keys for Amharic and English begin in week 2.

| Week | Focus | Deliverable |
|---|---|---|
| 1 | SRS freeze, backlog, architecture, ERD, seed data design | Approved core scope; solution skeleton; ERD draft |
| 2 | Auth, JWT, user profile, capabilities, Admin seed; start translation keys | Register/login/JWT demo; language switch skeleton |
| 3 | Listings CRUD, photos, Pending/Approved, tier field, safety notice, facility links | Owner creates listing; Admin approves; badge shown |
| 4 | National ID verification (submit, Admin review, status, Agent gating, listing limits); search and filters | Verification demo; Agent blocked until Verified; search with seed data |
| 5 | Housing Need CRUD, matching engine, MatchAlerts, notifications | MatchAlert demo with worked examples |
| 6 | Inquiry flow, contact rules, comparison UI, favorites | End-to-end seeker to owner inquiry path |
| 7 | Report and auto-suspend, bilingual polish, test evidence; Should items only if stable | Report/suspend demo; test evidence |
| 8 | Bug fixes, deployment, documentation, defence preparation | Deployed MVP and final report materials |

*The plan is indicative and may be adjusted after mentor review. Must items are committed; Should and Could items are built only if time remains. The demonstration and report must state honestly what was implemented.*

---

## 14. Constraints, Assumptions and Dependencies

### 14.1 Constraints
- Eight-week academic delivery window for the Phase 1 MVP.
- Single-student capacity; depth preferred over unfinished breadth.
- No payment gateway in Phase 1.
- Addis Ababa geographic restriction.
- Manual or semi-manual National ID review by Admin in Phase 1.

### 14.2 Assumptions
- Users have a modern browser and basic network connectivity.
- Owners provide reasonably accurate listing data.
- Admins can moderate within academic timeframes.
- A controlled neighborhood list for Addis Ababa will be seeded.
- In-app notifications are acceptable as the primary alert channel for the MVP.
- Accepted identity documents for verification are Ethiopian National ID, Kebele ID, passport, or driving licence (confirm with mentor).

### 14.3 Dependencies
- Availability of a host suitable for ASP.NET Core and SQL Server for evaluation.
- Mentor availability for review checkpoints.
- Seed data for neighborhoods, facilities, and sample listings.

---

## 15. References
- IEEE Std 830-1998, *IEEE Recommended Practice for Software Requirements Specifications* (historical reference).
- ISO/IEC/IEEE 29148:2018, *Systems and software engineering — Life cycle processes — Requirements engineering*.
- Debre Berhan University, *Internship Report Format for the Software Engineering Program*.
- *Addis Housing Project Proposal Version 4.0* (scoped to Addis Ababa).
- Personal Data Protection rules applicable in Ethiopia (exact proclamation and obligations to be verified and cited in the final report).

---

## Appendix A – Revision Summary

### v1.4 → v1.5 (this version)
- **Seeded reference data:** FR-LIST-04 and BR-09 updated so property types are a fixed seeded list changed only by migration; no Admin screen. Section 2.5 and 14.2 updated accordingly.
- **Token:** Authentication uses a JWT access token with a fixed 8-hour lifetime; no refresh token in Phase 1. FR-AUTH-02 states that an expired token returns HTTP 401 and requires login again.
- **Admin powers:** FR-ADM-01 and FR-LIST-02 clarify that Admins approve/reject/suspend with reason, assign tiers, activate/deactivate users, and review verification/reports, but do not edit listing content. BR-18 added. Appendix B.2 resolved the open Admin-edit question.

### Earlier revisions (summary)
v1.4 clarified Free/Featured/Premium, strengthened Housing Need matching, improved testability and acceptance criteria, and separated Phase 1 from future enhancements. v1.3 applied mentor-driven corrections for anti-scam, National ID, inquiry contact rules, and plan structure. Roommate posts remain Should.

---

## Appendix B – Remaining Issues and Assumptions

The following items need confirmation. They are not silently assumed as final decisions.

### B.1 Items requiring confirmation
- Accepted identity documents: Ethiopian National ID, Kebele ID, passport, and driving licence are proposed; confirm with mentor.
- Listing limits for unverified users (2 active, 5 creates per day) and verified users (20 active) are proposed; confirm numbers.
- Auto-suspend threshold of three distinct reporters is proposed; confirm.
- Contact reveal at statuses Shortlisted, Contacted, or Selected is proposed; confirm the exact status set.
- National ID photo retention of 30 days after decision is proposed; confirm against local practice and policy.
- Performance targets (3-second search, 30-second matching against 1,000 Needs, 50 concurrent users) are proposed for the evaluation environment; confirm under available hardware.
- Exact citation and obligations under Ethiopian personal-data protection rules require verification for the final report.

### B.2 Unresolved business decisions
- Whether nearby-neighborhood matching (adjacency) is in scope as Should or remains Could.
- Whether roommate posts remain Should or are deferred entirely if schedule pressure increases.

### B.3 Issues that could affect implementation
- Quality of seed neighborhood and facility data will affect demo realism.
- Manual verification workload for Admin must stay small for an academic MVP.
- Amharic translation coverage must be planned early (week 2) so UI strings are not blocked late.
- If Must scope slips, Should items (roommate, short-term, placement polish) must be cut first; the report must not claim unimplemented features.

---

**Document control:** Addis Housing Software Requirements Specification, Version 1.5. This revision applies three decisions only: seeded reference data, JWT access token with 8-hour lifetime and no refresh token, and clarified Admin powers (no content edit). All other content is carried forward from Version 1.4. Phase 1 remains an eight-week academic MVP for Addis Ababa only, with Angular, ASP.NET Core, EF Core, SQL Server, and JWT. No payments. Design diagrams and detailed implementation design are intentionally excluded and belong in a separate SDD.

*— End of Software Requirements Specification —*  
*Addis Housing (Addis Ababa Phase 1 MVP) | Version 1.5*
