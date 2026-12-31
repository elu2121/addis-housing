using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Services;

public sealed record FakeRegistryRecord(string FullName, string FakeNationalId, string HouseNumber);

public sealed class RegistryCheckResultDto
{
    public string Banner { get; set; } = SimulatedRegistryService.SimulationBanner;
    public Guid ListingId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public string? NationalIdLast4 { get; set; }
    public DateTime RequestedAtUtc { get; set; }
    public DateTime RespondedAtUtc { get; set; }
}

public class SimulatedRegistryService
{
    public const string SimulationBanner = "Simulation - not a government system";

    // Fake records only — never real government data.
    private static readonly IReadOnlyList<FakeRegistryRecord> FakeRecords =
    [
        new("Abebe Bikila", "FAKE-1000-0001", "H-101"),
        new("Tigist Assefa", "FAKE-1000-0002", "H-202"),
        new("Dawit Bekele", "FAKE-1000-0003", "H-303")
    ];

    private readonly AppDbContext _db;

    public SimulatedRegistryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<RegistryCheckResultDto>> CheckListingAsync(
        Guid listingId,
        CancellationToken cancellationToken = default)
    {
        var listing = await _db.Listings
            .Include(x => x.Owner)
            .FirstOrDefaultAsync(x => x.Id == listingId, cancellationToken);
        if (listing is null)
            return ServiceResult<RegistryCheckResultDto>.Fail(404, "Not Found", "Listing not found.");
        if (!listing.IsPaid)
            return ServiceResult<RegistryCheckResultDto>.Fail(400, "Payment Required", "Listing must be paid before sending to the registry.");

        var requestedAt = DateTime.UtcNow;
        var rawId = listing.OwnerNationalIdPending?.Trim();
        var last4 = !string.IsNullOrEmpty(rawId)
            ? (rawId.Length >= 4 ? rawId[^4..] : rawId)
            : listing.OwnerNationalIdLast4;

        RegistryStatus status;
        string note;

        if (listing.Owner.IsTrustedOrganization)
        {
            status = RegistryStatus.SkippedTrustedOrg;
            note = "Skipped for Admin-approved Trusted Organization.";
        }
        else if (listing.PosterType == PosterType.Agent)
        {
            var houseNum = listing.HouseNumber?.Trim();
            if (string.IsNullOrWhiteSpace(houseNum))
            {
                status = RegistryStatus.NotFound;
                note = "Agent listing is missing a house number.";
            }
            else if (FakeRecords.Any(r => string.Equals(r.HouseNumber, houseNum, StringComparison.OrdinalIgnoreCase)))
            {
                status = RegistryStatus.Match;
                note = "Agent listing: house number matched simulated registry record.";
            }
            else
            {
                status = RegistryStatus.NotFound;
                note = "Agent listing: house number not found in simulated registry.";
            }
        }
        else if (string.IsNullOrWhiteSpace(rawId))
        {
            status = RegistryStatus.NotFound;
            note = "No national ID number provided for verification.";
        }
        else
        {
            var matchById = FakeRecords.FirstOrDefault(r => string.Equals(r.FakeNationalId, rawId, StringComparison.OrdinalIgnoreCase));
            if (matchById is null)
            {
                status = RegistryStatus.NotFound;
                note = "No matching record found in simulated registry.";
            }
            else if (string.Equals(matchById.FullName, listing.OwnerFullName?.Trim(), StringComparison.OrdinalIgnoreCase)
                     && string.Equals(matchById.HouseNumber, listing.HouseNumber?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                status = RegistryStatus.Match;
                note = "Owner name, ID, and house number matched simulated registry record.";
            }
            else
            {
                status = RegistryStatus.Mismatch;
                note = "Owner name or house number did not match simulated registry record.";
            }
        }

        var respondedAt = DateTime.UtcNow;

        // Never keep or log the full ID after the check — store last 4 digits only.
        listing.OwnerNationalIdLast4 = last4;
        listing.OwnerNationalIdPending = null;
        listing.RegistryStatus = status;
        listing.RegistryResultNote = note;
        listing.RegistryRequestedAtUtc = requestedAt;
        listing.RegistryRespondedAtUtc = respondedAt;
        listing.UpdatedAtUtc = respondedAt;

        if (status is RegistryStatus.Mismatch or RegistryStatus.NotFound)
        {
            listing.Status = ListingStatus.Rejected;
            listing.RejectedAtUtc = respondedAt;
            listing.RejectionReason = $"Registry check ({status}): {note} Correct and resubmit without paying again.";

            _db.Notifications.Add(new AddisHousing.Domain.Entities.Notification
            {
                Id = Guid.NewGuid(),
                UserId = listing.OwnerId,
                Type = "RegistryCheckFailed",
                ParametersJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    listingId = listing.Id,
                    listingTitle = listing.Title,
                    status = status.ToString(),
                    note
                }),
                LinkUrl = $"/owner/listings/{listing.Id}/edit",
                IsRead = false,
                CreatedAtUtc = respondedAt
            });

            _db.AuditLogs.Add(new AddisHousing.Domain.Entities.AuditLog
            {
                Id = Guid.NewGuid(),
                ActorUserId = listing.OwnerId,
                Action = "RegistryRejected",
                TargetType = nameof(AddisHousing.Domain.Entities.Listing),
                TargetId = listing.Id.ToString(),
                Reason = $"{status}: {note}",
                CreatedAtUtc = respondedAt
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<RegistryCheckResultDto>.Ok(new RegistryCheckResultDto
        {
            Banner = SimulationBanner,
            ListingId = listing.Id,
            Status = status.ToString(),
            Note = note,
            NationalIdLast4 = last4,
            RequestedAtUtc = requestedAt,
            RespondedAtUtc = respondedAt
        });
    }
}
