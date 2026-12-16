namespace AddisHousing.Domain.Enums;

public enum VerificationDocumentType
{
    NationalId = 1,
    KebeleId = 2,
    Passport = 3,
    DrivingLicence = 4
}

public enum ReportReason
{
    SuspiciousPrice = 1,
    FakeOrStolenPhotos = 2,
    AlreadyRented = 3,
    AsksForMoneyBeforeViewing = 4,
    Other = 5
}

public enum ReportStatus
{
    Open = 1,
    Closed = 2
}
