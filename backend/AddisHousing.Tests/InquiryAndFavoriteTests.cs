using AddisHousing.Application.DTOs.Inquiries;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Tests;

public class InquiryAndFavoriteTests
{
    private static (AppDbContext Db, InquiryService Inquiries, FavoriteService Favorites, Guid OwnerId, Guid SeekerId, Guid ListingId) CreateSut()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        var ownerId = Guid.NewGuid();
        var seekerId = Guid.NewGuid();
        var listingId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        db.Users.AddRange(
            new User { Id = ownerId, FullName = "Owner One", Email = "owner@example.com", Phone = "+251911111111", IsOwner = true, IsActive = true, CreatedAtUtc = now },
            new User { Id = seekerId, FullName = "Abebe Bikila", Email = "abebe@example.com", Phone = "+251922222222", IsSeeker = true, IsActive = true, CreatedAtUtc = now });

        db.Listings.Add(new Listing
        {
            Id = listingId,
            OwnerId = ownerId,
            PropertyTypeId = 2,
            NeighborhoodId = 1,
            Title = "Bole Apartment",
            Description = "Nice",
            Purpose = ListingPurpose.ForRent,
            PriceEtb = 20000,
            PriceType = PriceType.PerMonth,
            Bedrooms = 2,
            AvailableFrom = DateOnly.FromDateTime(now),
            PosterType = PosterType.Owner,
            Status = ListingStatus.Approved,
            Tier = ListingTier.Free,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        db.SaveChanges();
        return (db, new InquiryService(db), new FavoriteService(db), ownerId, seekerId, listingId);
    }

    [Fact]
    public async Task SubmitAsync_OwnListing_IsRejected()
    {
        var (_, inquiries, _, ownerId, _, listingId) = CreateSut();

        var result = await inquiries.SubmitAsync(ownerId, new CreateInquiryRequest
        {
            ListingId = listingId,
            IntendedMoveInDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)),
            BudgetConfirmed = true,
            OccupantsCount = 1,
            IntendedDuration = "6 months"
        });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task SubmitAsync_DuplicateInquiry_IsRejected()
    {
        var (_, inquiries, _, _, seekerId, listingId) = CreateSut();
        var req = new CreateInquiryRequest
        {
            ListingId = listingId,
            IntendedMoveInDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)),
            BudgetConfirmed = true,
            OccupantsCount = 2,
            IntendedDuration = "1 year"
        };

        var first = await inquiries.SubmitAsync(seekerId, req);
        Assert.True(first.Succeeded);

        var second = await inquiries.SubmitAsync(seekerId, req);
        Assert.False(second.Succeeded);
        Assert.Equal(409, second.StatusCode);
    }

    [Fact]
    public async Task ContactVisibility_HiddenOnNewAndUnderReview_RevealedOnShortlistedContactedSelected()
    {
        var (_, inquiries, _, ownerId, seekerId, listingId) = CreateSut();

        var created = await inquiries.SubmitAsync(seekerId, new CreateInquiryRequest
        {
            ListingId = listingId,
            IntendedMoveInDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)),
            BudgetConfirmed = true,
            OccupantsCount = 1,
            IntendedDuration = "6 months"
        });
        Assert.True(created.Succeeded);

        var listNew = await inquiries.GetListingInquiriesForOwnerAsync(ownerId, listingId);
        Assert.Null(listNew.Data![0].SeekerPhone);
        Assert.Null(listNew.Data[0].SeekerEmail);
        Assert.Equal("Abebe", listNew.Data[0].SeekerFirstName);

        var underReview = await inquiries.UpdateStatusAsync(ownerId, created.Data!.Id, new UpdateInquiryStatusRequest { Status = InquiryStatus.UnderReview });
        Assert.Null(underReview.Data!.SeekerPhone);
        Assert.Null(underReview.Data.SeekerEmail);

        foreach (var revealStatus in new[] { InquiryStatus.Shortlisted, InquiryStatus.Contacted, InquiryStatus.Selected })
        {
            var updated = await inquiries.UpdateStatusAsync(ownerId, created.Data.Id, new UpdateInquiryStatusRequest { Status = revealStatus });
            Assert.Equal("+251922222222", updated.Data!.SeekerPhone);
            Assert.Equal("abebe@example.com", updated.Data.SeekerEmail);
        }
    }

    [Fact]
    public async Task Favorites_AddListAndRemove_WorksCorrectly()
    {
        var (_, _, favorites, _, seekerId, listingId) = CreateSut();

        var add = await favorites.AddAsync(seekerId, listingId);
        Assert.True(add.Succeeded);

        var list = await favorites.GetMyFavoritesAsync(seekerId);
        Assert.Single(list.Data!);
        Assert.Equal(listingId, list.Data![0].Id);

        var remove = await favorites.RemoveAsync(seekerId, listingId);
        Assert.True(remove.Succeeded);

        var afterRemove = await favorites.GetMyFavoritesAsync(seekerId);
        Assert.Empty(afterRemove.Data!);
    }
}
