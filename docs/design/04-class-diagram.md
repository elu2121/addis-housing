# 04 — Class Diagram

Main domain classes and services (`Implemented`).

```mermaid
classDiagram
  class User {
    +Guid Id
    +string FullName
    +string? Email
    +string? Phone
    +bool IsSeeker
    +bool IsOwner
    +bool IsAdmin
    +bool IsChecker
    +bool IsTrustedOrganization
    +VerificationStatus VerificationStatus
  }

  class Listing {
    +Guid Id
    +Guid OwnerId
    +decimal PriceEtb
    +decimal AreaSqm
    +int Bedrooms
    +int Bathrooms
    +ListingStatus Status
    +ListingTier Tier
    +bool IsPaid
    +bool IsExpress
    +InspectionStatus InspectionStatus
    +int PriceChangeCount
    +decimal? PendingPriceEtb
  }

  class ListingPayment {
    +Guid Id
    +string TxRef
    +int PeriodDays
    +decimal BaseAmountEtb
    +int DiscountPercent
    +decimal TierAddOnAmountEtb
    +decimal ExpressAddOnAmountEtb
    +decimal AmountEtb
    +PaymentStatus Status
  }

  class ListingInspection {
    +Guid Id
    +Guid CheckerId
    +DateOnly VisitDate
    +bool AvailabilityConfirmed
    +bool PriceConfirmed
    +bool RightToTransactConfirmed
    +decimal? OldAreaSqm
    +decimal? NewAreaSqm
    +InspectionStatus Status
  }

  class AuthService {
    +RegisterAsync()
    +LoginAsync()
    +VerifyEmailAsync()
    +VerifyPhoneAsync()
    +ForgotPasswordAsync()
    +ResetPasswordAsync()
  }

  class ListingsService {
    +CreateListingAsync()
    +UpdateListingAsync()
    +SearchApprovedAsync()
    +ReportListingAsync()
    +ConfirmAvailabilityAsync()
  }

  class PaymentService {
    +GetFeeQuoteAsync()
    +InitializePaymentAsync()
    +VerifyPaymentAsync()
  }

  class CheckerService {
    +CreateCheckerAsync()
    +AssignCheckerAsync()
    +GetMyAssignmentsAsync()
    +SubmitInspectionAsync()
  }

  class AdminModerationService {
    +ModerateListingAsync()
    +ReviewVerificationAsync()
    +AssignListingTierAsync()
    +SetUserActiveAsync()
  }

  class MatchingService {
    +EvaluateMatchesAsync()
  }

  User "1" --> "*" Listing
  Listing "1" --> "*" ListingPayment
  Listing "1" --> "*" ListingInspection
  ListingsService ..> Listing
  PaymentService ..> ListingPayment
  CheckerService ..> ListingInspection
  AdminModerationService ..> Listing
  MatchingService ..> Listing
```
