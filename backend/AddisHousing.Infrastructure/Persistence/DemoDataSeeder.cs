using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Services;
using AddisHousing.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AddisHousing.Infrastructure.Persistence;

public static class DemoDataSeeder
{
    // Minimal valid 1x1 PNG bytes for safe local placeholder images (never external URLs).
    private static readonly byte[] PlaceholderPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoDataSeeder");

        if (!env.IsDevelopment())
        {
            logger.LogWarning("DemoDataSeeder can only run in Development environment.");
            return;
        }

        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var demoPassword = config["Demo:Password"];
        if (string.IsNullOrWhiteSpace(demoPassword))
        {
            logger.LogWarning("Demo:Password is missing from configuration (user secrets). Skipping demo seed.");
            return;
        }

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
        var storage = scope.ServiceProvider.GetRequiredService<LocalPhotoStorage>();
        var matching = scope.ServiceProvider.GetRequiredService<IMatchingService>();

        var now = DateTime.UtcNow;

        User MakeUser(string name, string email, string phone, bool isSeeker, bool isOwner, bool isAdmin, VerificationStatus ver, string lang = "en", bool isChecker = false)
        {
            var u = new User
            {
                Id = Guid.NewGuid(),
                FullName = name,
                Email = email,
                Phone = phone,
                IsSeeker = isSeeker,
                IsOwner = isOwner,
                IsAdmin = isAdmin,
                IsChecker = isChecker,
                VerificationStatus = ver,
                PreferredLanguage = lang,
                IsEmailVerified = true,
                IsPhoneVerified = true,
                IsActive = true,
                CreatedAtUtc = now
            };
            u.PasswordHash = hasher.HashPassword(u, demoPassword);
            return u;
        }

        async Task<User> GetOrCreateUserAsync(User candidate)
        {
            var existing = await db.Users.FirstOrDefaultAsync(x => x.Email == candidate.Email, cancellationToken);
            if (existing is not null) return existing;
            db.Users.Add(candidate);
            await db.SaveChangesAsync(cancellationToken);
            return candidate;
        }

        // Seed Admin if missing
        if (!await db.Users.AnyAsync(x => x.IsAdmin, cancellationToken))
        {
            await GetOrCreateUserAsync(MakeUser("Demo Admin", "admin@demo.example", "+251900000001", false, false, true, VerificationStatus.Verified));
        }

        var owner1 = await GetOrCreateUserAsync(MakeUser("Dawit Bekele", "owner1@demo.example", "+251900000011", false, true, false, VerificationStatus.Verified, "en"));
        var owner2 = await GetOrCreateUserAsync(MakeUser("Marta Alemu", "owner2@demo.example", "+251900000012", false, true, false, VerificationStatus.None, "am"));
        var verifiedAgent = await GetOrCreateUserAsync(MakeUser("Yonas Tadesse (Agent)", "agent.verified@demo.example", "+251900000021", false, true, false, VerificationStatus.Verified, "en"));
        var unverifiedAgent = await GetOrCreateUserAsync(MakeUser("Selam Girma (Agent)", "agent.unverified@demo.example", "+251900000022", false, true, false, VerificationStatus.None, "en"));
        var seeker1 = await GetOrCreateUserAsync(MakeUser("Abebe Kebede", "seeker1@demo.example", "+251900000031", true, false, false, VerificationStatus.None, "en"));
        var seeker2 = await GetOrCreateUserAsync(MakeUser("Hanna Desta", "seeker2@demo.example", "+251900000032", true, false, false, VerificationStatus.None, "am"));
        var seeker3 = await GetOrCreateUserAsync(MakeUser("Robel Hailu", "seeker3@demo.example", "+251900000033", true, false, false, VerificationStatus.None, "en"));
        _ = await GetOrCreateUserAsync(MakeUser("Demo Checker", "checker1@demo.example", "+251900000041", false, false, false, VerificationStatus.Verified, "en", isChecker: true));

        if (await db.Listings.AnyAsync(x => x.Title.StartsWith("[Demo]"), cancellationToken))
        {
            logger.LogInformation("Demo listings already exist. Skipping duplicate seed.");
            return;
        }

        var specs = new (User Owner, int PropType, int Hood, string Title, ListingPurpose Purpose, decimal Price, PriceType PType, int Beds, PosterType Poster, ListingStatus Status, ListingTier Tier, int[] Facs)[]
        {
            (owner1, 2, 1, "[Demo] Bole Modern 2BR Apartment", ListingPurpose.ForRent, 35000, PriceType.PerMonth, 2, PosterType.Owner, ListingStatus.Approved, ListingTier.Premium, [1,2,3,4,5]),
            (owner1, 2, 4, "[Demo] Megenagna Sunny 2BR Apartment", ListingPurpose.ForRent, 22000, PriceType.PerMonth, 2, PosterType.Owner, ListingStatus.Approved, ListingTier.Featured, [1,2]),
            (verifiedAgent, 1, 2, "[Demo] CMC Family Villa 4BR", ListingPurpose.ForRent, 85000, PriceType.PerMonth, 4, PosterType.Agent, ListingStatus.Approved, ListingTier.Premium, [1,2,3,5,8]),
            (verifiedAgent, 3, 3, "[Demo] Ayat Condominium 2BR", ListingPurpose.ForRent, 18000, PriceType.PerMonth, 2, PosterType.Agent, ListingStatus.Approved, ListingTier.Free, [1,7]),
            (owner1, 4, 5, "[Demo] Kazanchis Cozy Studio", ListingPurpose.ForRent, 16000, PriceType.PerMonth, 1, PosterType.Owner, ListingStatus.Approved, ListingTier.Featured, [4,6]),
            (owner2, 2, 9, "[Demo] Sarbet 3BR Apartment", ListingPurpose.ForRent, 42000, PriceType.PerMonth, 3, PosterType.Owner, ListingStatus.Approved, ListingTier.Free, [1,2,9]),
            (verifiedAgent, 1, 12, "[Demo] Old Airport G+2 For Sale", ListingPurpose.ForSale, 28000000, PriceType.TotalForSale, 5, PosterType.Agent, ListingStatus.Approved, ListingTier.Premium, [1,2,3,5,8]),
            (owner1, 7, 8, "[Demo] Mexico Office Space", ListingPurpose.ForRent, 48000, PriceType.PerMonth, 0, PosterType.Owner, ListingStatus.Approved, ListingTier.Featured, [2,4,9]),
            (owner2, 3, 13, "[Demo] Summit 3BR Condo For Sale", ListingPurpose.ForSale, 6500000, PriceType.TotalForSale, 3, PosterType.Owner, ListingStatus.Approved, ListingTier.Free, [1,7]),
            (owner1, 11, 1, "[Demo] Bole Serviced Short-Term Suite", ListingPurpose.ForRent, 4500, PriceType.PerDay, 1, PosterType.Owner, ListingStatus.Approved, ListingTier.Featured, [4,5,6]),
            (unverifiedAgent, 2, 6, "[Demo] Piassa 1BR Pending Agent", ListingPurpose.ForRent, 15000, PriceType.PerMonth, 1, PosterType.Agent, ListingStatus.Pending, ListingTier.Free, [1]),
            (owner2, 5, 10, "[Demo] Lebu Private Room Pending", ListingPurpose.ForRent, 8000, PriceType.PerMonth, 1, PosterType.Owner, ListingStatus.Pending, ListingTier.Free, [1,4]),
            (owner1, 2, 11, "[Demo] Saris 2BR Suspended", ListingPurpose.ForRent, 19000, PriceType.PerMonth, 2, PosterType.Owner, ListingStatus.Suspended, ListingTier.Free, [1]),
            (owner1, 8, 7, "[Demo] Merkato Retail Shop Rejected", ListingPurpose.ForRent, 30000, PriceType.PerMonth, 0, PosterType.Owner, ListingStatus.Rejected, ListingTier.Free, [5]),
            (verifiedAgent, 2, 2, "[Demo] CMC Rented 2BR", ListingPurpose.ForRent, 24000, PriceType.PerMonth, 2, PosterType.Agent, ListingStatus.Rented, ListingTier.Free, [1,2])
        };

        var createdListings = new List<Listing>();
        for (var i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            var listingId = Guid.NewGuid();
            var listing = new Listing
            {
                Id = listingId,
                OwnerId = s.Owner.Id,
                PropertyTypeId = s.PropType,
                NeighborhoodId = s.Hood,
                Title = s.Title,
                Description = $"Demo listing #{i + 1} in Addis Ababa for testing.",
                Purpose = s.Purpose,
                PriceEtb = s.Price,
                PriceType = s.PType,
                Bedrooms = s.Beds,
                AvailableFrom = DateOnly.FromDateTime(now),
                PosterType = s.Poster,
                Status = s.Status,
                Tier = s.Tier,
                RejectionReason = s.Status == ListingStatus.Rejected ? "Demo rejection: incomplete photos." : null,
                ApprovedAtUtc = s.Status == ListingStatus.Approved ? now.AddHours(-i) : null,
                CreatedAtUtc = now.AddDays(-1).AddMinutes(i),
                UpdatedAtUtc = now.AddHours(-i)
            };

            var demoPhotoDir = Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "frontend", "public", "demo-photos"));
            var availableJpgs = Directory.Exists(demoPhotoDir)
                ? Directory.GetFiles(demoPhotoDir, "*.jpg").Where(f => !Path.GetFileName(f).Equals("hero.jpg", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f).ToArray()
                : [];

            var photoCount = (i % 2 == 0) ? 3 : 2;
            for (var p = 1; p <= photoCount; p++)
            {
                var photoId = Guid.NewGuid();
                if (availableJpgs.Length > 0)
                {
                    var selectedFile = availableJpgs[(i + p - 1) % availableJpgs.Length];
                    await using var fs = File.OpenRead(selectedFile);
                    var path = await storage.SavePhotoAsync(listingId, photoId, new PhotoUploadFile(Path.GetFileName(selectedFile), "image/jpeg", fs.Length, fs), cancellationToken);
                    listing.Photos.Add(new ListingPhoto { Id = photoId, ListingId = listingId, StoragePath = path, DisplayOrder = p });
                }
                else
                {
                    await using var ms = new MemoryStream(PlaceholderPng);
                    var path = await storage.SavePhotoAsync(listingId, photoId, new PhotoUploadFile($"demo-{p}.png", "image/png", ms.Length, ms), cancellationToken);
                    listing.Photos.Add(new ListingPhoto { Id = photoId, ListingId = listingId, StoragePath = path, DisplayOrder = p });
                }
            }

            foreach (var fid in s.Facs)
            {
                listing.Facilities.Add(new ListingFacility { ListingId = listingId, FacilityId = fid });
            }

            db.Listings.Add(listing);
            createdListings.Add(listing);
        }
        await db.SaveChangesAsync(cancellationToken);

        // Housing Needs (matching + non-matching) & run real matching engine
        var matchingNeed = new HousingNeed
        {
            Id = Guid.NewGuid(),
            SeekerId = seeker1.Id,
            Purpose = ListingPurpose.ForRent,
            MinBedrooms = 2,
            MaxBudgetEtb = 25000,
            IsActive = true,
            IsCompleteForMatching = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            PropertyTypes = [new HousingNeedPropertyType { PropertyTypeId = 2 }],
            Neighborhoods = [new HousingNeedNeighborhood { NeighborhoodId = 4 }, new HousingNeedNeighborhood { NeighborhoodId = 2 }],
            Facilities = [new HousingNeedFacility { FacilityId = 1, IsRequired = true }, new HousingNeedFacility { FacilityId = 2, IsRequired = true }]
        };
        var nonMatchingNeed = new HousingNeed
        {
            Id = Guid.NewGuid(),
            SeekerId = seeker2.Id,
            Purpose = ListingPurpose.ForRent,
            MinBedrooms = 3,
            MaxBudgetEtb = 12000,
            IsActive = true,
            IsCompleteForMatching = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            PropertyTypes = [new HousingNeedPropertyType { PropertyTypeId = 1 }],
            Neighborhoods = [new HousingNeedNeighborhood { NeighborhoodId = 1 }]
        };
        db.HousingNeeds.AddRange(matchingNeed, nonMatchingNeed);
        await db.SaveChangesAsync(cancellationToken);
        await matching.MatchForHousingNeedAsync(matchingNeed.Id, cancellationToken);
        await matching.MatchForHousingNeedAsync(nonMatchingNeed.Id, cancellationToken);

        // Inquiries & Favorites
        db.Inquiries.AddRange(
            new Inquiry { Id = Guid.NewGuid(), ListingId = createdListings[0].Id, SeekerId = seeker1.Id, IntendedMoveInDate = DateOnly.FromDateTime(now.AddDays(14)), BudgetConfirmed = true, OccupantsCount = 2, IntendedDuration = "12 months", Status = InquiryStatus.New, CreatedAtUtc = now, UpdatedAtUtc = now },
            new Inquiry { Id = Guid.NewGuid(), ListingId = createdListings[0].Id, SeekerId = seeker2.Id, IntendedMoveInDate = DateOnly.FromDateTime(now.AddDays(21)), BudgetConfirmed = true, OccupantsCount = 3, IntendedDuration = "6 months", Status = InquiryStatus.Shortlisted, CreatedAtUtc = now, UpdatedAtUtc = now },
            new Inquiry { Id = Guid.NewGuid(), ListingId = createdListings[1].Id, SeekerId = seeker3.Id, IntendedMoveInDate = DateOnly.FromDateTime(now.AddDays(7)), BudgetConfirmed = true, OccupantsCount = 1, IntendedDuration = "12 months", Status = InquiryStatus.Contacted, CreatedAtUtc = now, UpdatedAtUtc = now }
        );
        db.Favorites.AddRange(
            new Favorite { UserId = seeker1.Id, ListingId = createdListings[0].Id, CreatedAtUtc = now },
            new Favorite { UserId = seeker1.Id, ListingId = createdListings[1].Id, CreatedAtUtc = now }
        );

        // Reports on suspended listing (3 distinct reporters)
        var suspendedId = createdListings[12].Id;
        db.ListingReports.AddRange(
            new ListingReport { Id = Guid.NewGuid(), ListingId = suspendedId, ReporterId = seeker1.Id, Reason = ReportReason.SuspiciousPrice, Note = "SAMPLE report 1", Status = ReportStatus.Open, CreatedAtUtc = now },
            new ListingReport { Id = Guid.NewGuid(), ListingId = suspendedId, ReporterId = seeker2.Id, Reason = ReportReason.FakeOrStolenPhotos, Note = "SAMPLE report 2", Status = ReportStatus.Open, CreatedAtUtc = now },
            new ListingReport { Id = Guid.NewGuid(), ListingId = suspendedId, ReporterId = seeker3.Id, Reason = ReportReason.AsksForMoneyBeforeViewing, Note = "SAMPLE report 3", Status = ReportStatus.Open, CreatedAtUtc = now }
        );

        // Pending ID verifications with SAMPLE placeholder images
        foreach (var applicant in new[] { unverifiedAgent, owner2 })
        {
            var subId = Guid.NewGuid();
            await using var ms = new MemoryStream(PlaceholderPng);
            var frontPath = await storage.SaveVerificationPhotoAsync(subId, "front", new PhotoUploadFile("SAMPLE_ID.png", "image/png", ms.Length, ms), cancellationToken);
            applicant.VerificationStatus = VerificationStatus.Pending;
            db.VerificationSubmissions.Add(new VerificationSubmission
            {
                Id = subId,
                UserId = applicant.Id,
                DocumentType = VerificationDocumentType.NationalId,
                FrontPhotoPath = frontPath,
                Status = VerificationStatus.Pending,
                CreatedAtUtc = now
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo data seed complete.");
    }
}
