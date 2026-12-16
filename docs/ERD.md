# Addis Housing — Entity Relationship Diagram (ERD)

Aligned with [docs/SRS.md](SRS.md) (v1.5) and [docs/RULES.md](RULES.md) for SQL Server Express + EF Core 11.

```mermaid
erDiagram
    User {
        uniqueidentifier Id PK
        nvarchar FullName
        nvarchar Email "nullable, filtered UK"
        nvarchar Phone "nullable, filtered UK"
        nvarchar PasswordHash
        bit IsSeeker
        bit IsOwner
        bit IsAdmin
        nvarchar VerificationStatus "None | Pending | Verified | Rejected"
        nvarchar PreferredLanguage "en | am"
        bit IsActive
        datetime2 CreatedAtUtc
    }

    Neighborhood {
        int Id PK
        nvarchar SubCity
        nvarchar NameEn
        nvarchar NameAm
        bit IsActive
    }

    PropertyType {
        int Id PK
        nvarchar NameEn UK
        nvarchar NameAm
    }

    Facility {
        int Id PK
        nvarchar NameEn UK
        nvarchar NameAm
    }

    Listing {
        uniqueidentifier Id PK
        uniqueidentifier OwnerId FK
        int PropertyTypeId FK
        int NeighborhoodId FK
        nvarchar Title
        nvarchar Description
        nvarchar Purpose "ForRent | ForSale"
        decimal PriceEtb "decimal(18,2)"
        nvarchar PriceType "PerMonth | PerWeek | PerDay | TotalForSale"
        int Bedrooms
        date AvailableFrom
        date AvailableUntil
        nvarchar PosterType "Owner | Agent"
        nvarchar Status "Pending | Approved | Rejected | Suspended | Rented | Sold | Inactive"
        nvarchar Tier "Free | Featured | Premium"
        nvarchar RejectionReason
        datetime2 ApprovedAtUtc
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    ListingPhoto {
        uniqueidentifier Id PK
        uniqueidentifier ListingId FK
        nvarchar StoragePath
        int DisplayOrder
    }

    ListingFacility {
        uniqueidentifier ListingId PK, FK
        int FacilityId PK, FK
    }

    VerificationSubmission {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        nvarchar DocumentType "NationalId | KebeleId | Passport | DrivingLicence"
        nvarchar FrontPhotoPath
        nvarchar BackPhotoPath
        nvarchar Status "Pending | Approved | Rejected"
        nvarchar RejectionReason
        uniqueidentifier ReviewedByAdminId FK
        datetime2 ReviewedAtUtc
        datetime2 PhotosDeletedAtUtc
        datetime2 CreatedAtUtc
    }

    HousingNeed {
        uniqueidentifier Id PK
        uniqueidentifier SeekerId FK
        nvarchar Purpose "ForRent | ForSale | null"
        int MinBedrooms
        decimal MinBudgetEtb "decimal(18,2)"
        decimal MaxBudgetEtb "decimal(18,2)"
        date MoveInFrom
        date MoveInUntil
        bit IsActive
        bit IsCompleteForMatching
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    HousingNeedPropertyType {
        uniqueidentifier HousingNeedId PK, FK
        int PropertyTypeId PK, FK
    }

    HousingNeedNeighborhood {
        uniqueidentifier HousingNeedId PK, FK
        int NeighborhoodId PK, FK
    }

    HousingNeedFacility {
        uniqueidentifier HousingNeedId PK, FK
        int FacilityId PK, FK
        bit IsRequired
    }

    MatchAlert {
        uniqueidentifier Id PK
        uniqueidentifier HousingNeedId FK "UK(HousingNeedId, ListingId)"
        uniqueidentifier ListingId FK
        nvarchar Type
        nvarchar ParametersJson
        bit IsRead
        datetime2 CreatedAtUtc
    }

    Inquiry {
        uniqueidentifier Id PK
        uniqueidentifier ListingId FK "UK(SeekerId, ListingId)"
        uniqueidentifier SeekerId FK
        date IntendedMoveInDate
        bit BudgetConfirmed
        int OccupantsCount
        nvarchar IntendedDuration
        nvarchar Message
        nvarchar Status "New | UnderReview | Shortlisted | Contacted | Selected | NotSelected"
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    Favorite {
        uniqueidentifier UserId PK, FK
        uniqueidentifier ListingId PK, FK
        datetime2 CreatedAtUtc
    }

    Notification {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        nvarchar Type
        nvarchar ParametersJson
        nvarchar LinkUrl
        bit IsRead
        datetime2 CreatedAtUtc
    }

    Report {
        uniqueidentifier Id PK
        uniqueidentifier ListingId FK "UK(ReporterId, ListingId)"
        uniqueidentifier ReporterId FK
        nvarchar Reason
        nvarchar Note
        nvarchar Status "Open | Closed"
        datetime2 CreatedAtUtc
    }

    AuditLog {
        uniqueidentifier Id PK
        uniqueidentifier ActorUserId FK
        nvarchar Action
        nvarchar TargetType
        nvarchar TargetId
        nvarchar Reason
        datetime2 CreatedAtUtc
    }

    RoommatePost {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        int NeighborhoodId FK
        nvarchar PostType "Offer | Request"
        nvarchar Title
        nvarchar Description
        decimal BudgetEtb "decimal(18,2)"
        nvarchar Status "Pending | Approved | Rejected | Closed"
        datetime2 CreatedAtUtc
    }

    User ||--o{ Listing : "owns"
    PropertyType ||--o{ Listing : "categorizes"
    Neighborhood ||--o{ Listing : "locates"
    Listing ||--|{ ListingPhoto : "has 1..10"
    Listing ||--o{ ListingFacility : "includes"
    Facility ||--o{ ListingFacility : "linked"

    User ||--o{ VerificationSubmission : "submits"
    User ||--o{ VerificationSubmission : "reviews (Admin)"

    User ||--o{ HousingNeed : "creates"
    HousingNeed ||--o{ HousingNeedPropertyType : "accepts"
    PropertyType ||--o{ HousingNeedPropertyType : "linked"
    HousingNeed ||--o{ HousingNeedNeighborhood : "targets"
    Neighborhood ||--o{ HousingNeedNeighborhood : "linked"
    HousingNeed ||--o{ HousingNeedFacility : "specifies"
    Facility ||--o{ HousingNeedFacility : "linked"

    HousingNeed ||--o{ MatchAlert : "generates"
    Listing ||--o{ MatchAlert : "matched in"

    Listing ||--o{ Inquiry : "receives"
    User ||--o{ Inquiry : "sends"

    User ||--o{ Favorite : "saves"
    Listing ||--o{ Favorite : "saved by"

    User ||--o{ Notification : "receives"
    Listing ||--o{ Report : "reported in"
    User ||--o{ Report : "files"
    User ||--o{ AuditLog : "performs"

    User ||--o{ RoommatePost : "posts (Should)"
    Neighborhood ||--o{ RoommatePost : "locates"
```

## Key Design Notes
- **Capabilities & Admin:** `User` uses `IsSeeker`, `IsOwner`, and `IsAdmin` flags (no `UserCapability` join table). `PosterType` (`Owner` or `Agent`) is stored on `Listing` only; approving a listing with `PosterType = Agent` requires its owner's `VerificationStatus = Verified`.
- **Nullable Email / Phone:** `User.Email` and `User.Phone` are nullable with **filtered unique indexes** (`WHERE Email IS NOT NULL` / `WHERE Phone IS NOT NULL`). Application validation requires at least one of Email or Phone.
- **Localized alerts & notifications:** `MatchAlert` and `Notification` store `Type` plus a `ParametersJson` text column; the frontend renders localized text using translation keys (`en.json` / `am.json`).
- **Reports & Admin removal:** `Report.Status` is `Open | Closed`. Open reports are closed when an Admin restores or removes a suspended listing. Admin "remove" is represented by `Listing.Status = Rejected` with `RejectionReason`.
- **HousingNeed price type:** Derived from `Purpose` (`ForRent` = `PerMonth`); no separate price-type column is needed on `HousingNeed`.
- **Exact currency:** All ETB amounts (`PriceEtb`, `MinBudgetEtb`, `MaxBudgetEtb`, `BudgetEtb`) use `decimal(18,2)`.
- **Unique constraints (SRS v1.5):**
  - `MatchAlert`: unique `(HousingNeedId, ListingId)` (`FR-NEED-02`, `BR-04`).
  - `Inquiry`: unique `(SeekerId, ListingId)` (`FR-INQ-06`, `BR-15`).
  - `Report`: unique `(ReporterId, ListingId)` (`FR-SCAM-01`).
  - `Favorite`: composite PK `(UserId, ListingId)`.
- **Reference data:** `PropertyType`, `Neighborhood`, and `Facility` are seeded via EF Core migrations (`FR-LIST-04`, `BR-09`).

## Unresolved Relationships and Assumptions
- **RoommatePost (`FR-ROOM-01`, Should):** Exact fields and moderation rules are deferred until Should scope is approved.
- **ID photo retention (`FR-VER-06`):** `PhotosDeletedAtUtc` tracks the 30-day post-decision deletion; exact background cleanup mechanism (hosted service vs scheduled job) will be decided in Phase 3.
- **User-to-user reporting (`FR-RPT-01`, Should):** Not modeled in `Report` yet; `Report` currently targets `ListingId` only (Must scope).
