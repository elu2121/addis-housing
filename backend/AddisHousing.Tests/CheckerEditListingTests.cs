using System.Security.Claims;
using System.Text;
using AddisHousing.Api.Controllers;
using AddisHousing.Application.Interfaces;
using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using AddisHousing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AddisHousing.Tests;

public class CheckerEditListingTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"AddisHousing_CheckerEdit_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    private static CheckerController CreateController(AppDbContext db, Guid checkerId)
    {
        var controller = new CheckerController(null!, null!, db);
        var identity = new ClaimsIdentity([new Claim("sub", checkerId.ToString())], "Test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }

    [Fact]
    public async Task UpdateAssignedListingDetails_UpdatesAllowedFields_KeepsPriceAndStatus_AndWritesAuditLog()
    {
        using var db = CreateDb();
        var checkerId = Guid.NewGuid();
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = Guid.NewGuid(),
            AssignedCheckerId = checkerId,
            InspectionStatus = InspectionStatus.Assigned,
            Title = "Bole Apartment",
            Description = "Old description",
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            PriceEtb = 45000m,
            NeighborhoodId = 1,
            PropertyTypeId = 1,
            Status = ListingStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var controller = CreateController(db, checkerId);
        var res = await controller.UpdateAssignedListingDetails(
            listing.Id,
            new CheckerController.CheckerUpdateListingDetailsRequest("Updated description", 3, 2, 95m, null),
            default);

        Assert.IsType<OkObjectResult>(res);
        var updated = await db.Listings.FindAsync(listing.Id);
        Assert.Equal("Updated description", updated!.Description);
        Assert.Equal(3, updated.Bedrooms);
        Assert.Equal(2, updated.Bathrooms);
        Assert.Equal(95m, updated.AreaSqm);
        Assert.Equal(45000m, updated.PriceEtb);
        Assert.Equal(ListingStatus.Pending, updated.Status);
        Assert.Equal(4, await db.AuditLogs.CountAsync(a => a.TargetId == listing.Id.ToString() && a.ActorUserId == checkerId));
    }

    [Fact]
    public async Task UpdateAssignedListingDetails_RejectsUnassignedChecker()
    {
        using var db = CreateDb();
        var assignedCheckerId = Guid.NewGuid();
        var otherCheckerId = Guid.NewGuid();
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = Guid.NewGuid(),
            AssignedCheckerId = assignedCheckerId,
            InspectionStatus = InspectionStatus.Assigned,
            Title = "House",
            Description = "Original",
            NeighborhoodId = 1,
            PropertyTypeId = 1,
            Status = ListingStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var controller = CreateController(db, otherCheckerId);
        var res = await controller.UpdateAssignedListingDetails(
            listing.Id,
            new CheckerController.CheckerUpdateListingDetailsRequest("Hacked", null, null, null, null),
            default);

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status403Forbidden, obj.StatusCode);
        Assert.Equal("Original", (await db.Listings.FindAsync(listing.Id))!.Description);
        Assert.Empty(db.AuditLogs);
    }

    [Fact]
    public async Task UpdateAssignedListingDetails_RejectsCompletedInspection()
    {
        using var db = CreateDb();
        var checkerId = Guid.NewGuid();
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = Guid.NewGuid(),
            AssignedCheckerId = checkerId,
            InspectionStatus = InspectionStatus.Approved,
            Title = "House",
            Description = "Original",
            NeighborhoodId = 1,
            PropertyTypeId = 1,
            Status = ListingStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var controller = CreateController(db, checkerId);
        var res = await controller.UpdateAssignedListingDetails(
            listing.Id,
            new CheckerController.CheckerUpdateListingDetailsRequest("After approval", null, null, null, null),
            default);

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status400BadRequest, obj.StatusCode);
        Assert.Equal("Original", (await db.Listings.FindAsync(listing.Id))!.Description);
    }

    [Theory]
    [InlineData("   ", null, null, null)]
    [InlineData(null, -1, null, null)]
    [InlineData(null, null, -2, null)]
    [InlineData(null, null, null, 0)]
    public async Task UpdateAssignedListingDetails_RejectsInvalidInputs(
        string? desc, int? beds, int? baths, int? areaInt)
    {
        using var db = CreateDb();
        var checkerId = Guid.NewGuid();
        var listing = new Listing
        {
            Id = Guid.NewGuid(),
            OwnerId = Guid.NewGuid(),
            AssignedCheckerId = checkerId,
            InspectionStatus = InspectionStatus.Assigned,
            Title = "House",
            Description = "Valid",
            Bedrooms = 2,
            Bathrooms = 1,
            AreaSqm = 80m,
            NeighborhoodId = 1,
            PropertyTypeId = 1,
            Status = ListingStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var controller = CreateController(db, checkerId);
        var res = await controller.UpdateAssignedListingDetails(
            listing.Id,
            new CheckerController.CheckerUpdateListingDetailsRequest(desc, beds, baths, areaInt.HasValue ? (decimal)areaInt.Value : null, null),
            default);

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status400BadRequest, obj.StatusCode);
        Assert.Empty(db.AuditLogs);
    }

    private static IFormFile CreateFormFile(string fileName, string contentType, int length = 16)
    {
        var bytes = new byte[length];
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, length, "photos", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private static CheckerController CreateControllerWithStorage(AppDbContext db, Guid checkerId, IFileStorageService storage)
    {
        var controller = new CheckerController(null!, storage, db);
        var identity = new ClaimsIdentity([new Claim("sub", checkerId.ToString())], "Test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }

    [Fact]
    public async Task AddPhotos_Succeeds_AndWritesAuditLog()
    {
        using var db = CreateDb();
        var checkerId = Guid.NewGuid();
        var listing = new Listing { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), AssignedCheckerId = checkerId, InspectionStatus = InspectionStatus.Assigned, Title = "H", NeighborhoodId = 1, PropertyTypeId = 1, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var storage = new StubFileStorage();
        var controller = CreateControllerWithStorage(db, checkerId, storage);
        var res = await controller.AddPhotos(listing.Id, [CreateFormFile("room.jpg", "image/jpeg")], default);

        Assert.IsType<OkObjectResult>(res);
        Assert.Single(storage.SavedPaths);
        Assert.Single(db.ListingPhotos);
        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "CheckerAddPhoto" && a.TargetId == listing.Id.ToString() && a.ActorUserId == checkerId));
    }

    [Fact]
    public async Task AddPhotos_RejectsUnsupportedContentType()
    {
        using var db = CreateDb();
        var checkerId = Guid.NewGuid();
        var listing = new Listing { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), AssignedCheckerId = checkerId, InspectionStatus = InspectionStatus.Assigned, Title = "H", NeighborhoodId = 1, PropertyTypeId = 1, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var storage = new StubFileStorage();
        var controller = CreateControllerWithStorage(db, checkerId, storage);
        var res = await controller.AddPhotos(listing.Id, [CreateFormFile("doc.pdf", "application/pdf")], default);

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status400BadRequest, obj.StatusCode);
        Assert.Empty(storage.SavedPaths);
    }

    [Fact]
    public async Task AddPhotos_RejectsFileExceeding10Mb()
    {
        using var db = CreateDb();
        var checkerId = Guid.NewGuid();
        var listing = new Listing { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), AssignedCheckerId = checkerId, InspectionStatus = InspectionStatus.Assigned, Title = "H", NeighborhoodId = 1, PropertyTypeId = 1, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var storage = new StubFileStorage();
        var controller = CreateControllerWithStorage(db, checkerId, storage);
        var res = await controller.AddPhotos(listing.Id, [CreateFormFile("huge.jpg", "image/jpeg", (10 * 1024 * 1024) + 1)], default);

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status400BadRequest, obj.StatusCode);
        Assert.Empty(storage.SavedPaths);
    }

    [Fact]
    public async Task DeletePhoto_Succeeds_AndWritesAuditLog()
    {
        using var db = CreateDb();
        var checkerId = Guid.NewGuid();
        var photo = new ListingPhoto { Id = Guid.NewGuid(), StoragePath = "listings/p1.jpg", DisplayOrder = 0 };
        var listing = new Listing { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), AssignedCheckerId = checkerId, InspectionStatus = InspectionStatus.Assigned, Title = "H", NeighborhoodId = 1, PropertyTypeId = 1, Photos = [photo], CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        photo.ListingId = listing.Id;
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var storage = new StubFileStorage();
        var controller = CreateControllerWithStorage(db, checkerId, storage);
        var res = await controller.DeletePhoto(listing.Id, photo.Id, default);

        Assert.IsType<NoContentResult>(res);
        Assert.Contains("listings/p1.jpg", storage.DeletedPaths);
        Assert.Empty(db.ListingPhotos);
        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "CheckerDeletePhoto" && a.TargetId == listing.Id.ToString() && a.ActorUserId == checkerId));
    }

    [Fact]
    public async Task DeletePhoto_RejectsPhotoFromAnotherListing()
    {
        using var db = CreateDb();
        var checkerId = Guid.NewGuid();
        var otherPhoto = new ListingPhoto { Id = Guid.NewGuid(), StoragePath = "listings/other.jpg", DisplayOrder = 0 };
        var myListing = new Listing { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), AssignedCheckerId = checkerId, InspectionStatus = InspectionStatus.Assigned, Title = "Mine", NeighborhoodId = 1, PropertyTypeId = 1, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        var otherListing = new Listing { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), AssignedCheckerId = checkerId, InspectionStatus = InspectionStatus.Assigned, Title = "Other", NeighborhoodId = 1, PropertyTypeId = 1, Photos = [otherPhoto], CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        otherPhoto.ListingId = otherListing.Id;
        db.Listings.AddRange(myListing, otherListing);
        await db.SaveChangesAsync();

        var storage = new StubFileStorage();
        var controller = CreateControllerWithStorage(db, checkerId, storage);
        var res = await controller.DeletePhoto(myListing.Id, otherPhoto.Id, default);

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status404NotFound, obj.StatusCode);
        Assert.Empty(storage.DeletedPaths);
    }

    [Fact]
    public async Task UnassignedChecker_CannotUploadOrDeletePhotos()
    {
        using var db = CreateDb();
        var assignedCheckerId = Guid.NewGuid();
        var otherCheckerId = Guid.NewGuid();
        var photo = new ListingPhoto { Id = Guid.NewGuid(), StoragePath = "listings/p.jpg", DisplayOrder = 0 };
        var listing = new Listing { Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), AssignedCheckerId = assignedCheckerId, InspectionStatus = InspectionStatus.Assigned, Title = "H", NeighborhoodId = 1, PropertyTypeId = 1, Photos = [photo], CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow };
        photo.ListingId = listing.Id;
        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var storage = new StubFileStorage();
        var controller = CreateControllerWithStorage(db, otherCheckerId, storage);

        var addRes = Assert.IsType<ObjectResult>(await controller.AddPhotos(listing.Id, [CreateFormFile("a.jpg", "image/jpeg")], default));
        Assert.Equal(StatusCodes.Status403Forbidden, addRes.StatusCode);

        var delRes = Assert.IsType<ObjectResult>(await controller.DeletePhoto(listing.Id, photo.Id, default));
        Assert.Equal(StatusCodes.Status403Forbidden, delRes.StatusCode);
    }

    private sealed class StubFileStorage : IFileStorageService
    {
        public List<string> SavedPaths { get; } = [];
        public List<string> DeletedPaths { get; } = [];

        public Task<string> SaveAsync(string folder, string fileName, Stream content, CancellationToken cancellationToken = default)
        {
            var path = $"{folder}/{fileName}";
            SavedPaths.Add(path);
            return Task.FromResult(path);
        }

        public Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            DeletedPaths.Add(storagePath);
            return Task.CompletedTask;
        }

        public Task<Stream?> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default) =>
            Task.FromResult<Stream?>(new MemoryStream(Encoding.UTF8.GetBytes("img")));
    }
}
