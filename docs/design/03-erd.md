# 03 — Entity-Relationship Diagram (ERD)

Read directly from `AppDbContext.cs` and `backend/AddisHousing.Domain/Entities/`.

```mermaid
erDiagram
  User ||--o{ Listing : owns
  User ||--o{ ListingPayment : pays
  User ||--o{ ListingInspection : inspects
  User ||--o{ VerificationSubmission : submits
  User ||--o{ HousingNeed : creates
  User ||--o{ Inquiry : sends
  User ||--o{ Favorite : saves
  User ||--o{ Notification : receives
  User ||--o{ ListingReport : reports
  User ||--o{ SeekerAvailabilityCheck : requests
  User ||--o{ ContactMessage : sends

  PropertyType ||--o{ Listing : classifies
  Neighborhood ||--o{ Listing : locates
  Listing ||--o{ ListingPhoto : has
  Listing ||--o{ ListingFacility : offers
  Facility ||--o{ ListingFacility : tagged_in
  Listing ||--o{ ListingPayment : billed_by
  Listing ||--o{ ListingInspection : inspected_by
  Listing ||--o{ Inquiry : receives
  Listing ||--o{ Favorite : bookmarked_in
  Listing ||--o{ ListingReport : flagged_by
  Listing ||--o{ MatchAlert : matched_in
  Listing ||--o{ SeekerAvailabilityCheck : checked_by

  HousingNeed ||--o{ HousingNeedPropertyType : accepts
  HousingNeed ||--o{ HousingNeedNeighborhood : targets
  HousingNeed ||--o{ HousingNeedFacility : requires_or_prefers
  HousingNeed ||--o{ MatchAlert : generates

  User {
    Guid Id PK
    string FullName
    string Email
    string Phone
    bool IsSeeker
    bool IsOwner
    bool IsAdmin
    bool IsChecker
    bool IsTrustedOrganization
    VerificationStatus VerificationStatus
    string PreferredLanguage
  }

  Listing {
    Guid Id PK
    Guid OwnerId FK
    int PropertyTypeId FK
    int NeighborhoodId FK
    string Title
    ListingPurpose Purpose
    decimal PriceEtb
    PriceType PriceType
    int Bedrooms
    int Bathrooms
    decimal AreaSqm
    ListingStatus Status
    ListingTier Tier
    bool IsPaid
    bool IsExpress
    InspectionStatus InspectionStatus
    int PriceChangeCount
    decimal PendingPriceEtb
    DateTime ExpiresAtUtc
    bool IsDorm
  }

  ListingPayment {
    Guid Id PK
    Guid ListingId FK
    Guid OwnerId FK
    string TxRef
    int PeriodDays
    decimal BaseAmountEtb
    int DiscountPercent
    ListingTier RequestedTier
    decimal TierAddOnAmountEtb
    bool IsExpress
    decimal ExpressAddOnAmountEtb
    decimal AmountEtb
    PaymentStatus Status
  }

  ListingInspection {
    Guid Id PK
    Guid ListingId FK
    Guid CheckerId FK
    DateOnly VisitDate
    bool AvailabilityConfirmed
    bool PriceConfirmed
    bool RightToTransactConfirmed
    decimal OldAreaSqm
    decimal NewAreaSqm
    InspectionStatus Status
  }

  FeeSetting {
    string Key PK
    decimal Value
    bool IsPercent
    DateTime UpdatedAtUtc
  }

  FeeSettingChangeLog {
    Guid Id PK
    string Key
    decimal OldValue
    decimal NewValue
    string Reason
    Guid ChangedByAdminId
  }

  SeekerAvailabilityCheck {
    Guid Id PK
    Guid ListingId FK
    Guid SeekerId FK
    Guid AssignedCheckerId
    string TxRef
    decimal AmountEtb
    bool IsPaid
    SeekerCheckStatus Status
  }

  ContactMessage {
    Guid Id PK
    string Name
    string ContactInfo
    string Subject
    string Message
    ContactMessageStatus Status
  }
```
