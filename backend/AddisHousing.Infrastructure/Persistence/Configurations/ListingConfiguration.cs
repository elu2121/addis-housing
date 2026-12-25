using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.ToTable("Listings");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(4000);
        builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.PriceEtb).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.AreaSqm).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.LandAreaSqm).HasColumnType("decimal(18,2)");
        builder.Property(x => x.BuildingAreaSqm).HasColumnType("decimal(18,2)");
        builder.Property(x => x.PendingPriceEtb).HasColumnType("decimal(18,2)");
        builder.Property(x => x.DormPricePerBed).HasColumnType("decimal(18,2)");
        builder.Property(x => x.PriceType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.PosterType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(ListingStatus.Pending);
        builder.Property(x => x.Tier).HasConversion<string>().HasMaxLength(20).HasDefaultValue(ListingTier.Free);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PropertyType)
            .WithMany()
            .HasForeignKey(x => x.PropertyTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Neighborhood)
            .WithMany()
            .HasForeignKey(x => x.NeighborhoodId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ListingPhotoConfiguration : IEntityTypeConfiguration<ListingPhoto>
{
    public void Configure(EntityTypeBuilder<ListingPhoto> builder)
    {
        builder.ToTable("ListingPhotos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StoragePath).IsRequired().HasMaxLength(500);

        builder.HasOne(x => x.Listing)
            .WithMany(x => x.Photos)
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ListingFacilityConfiguration : IEntityTypeConfiguration<ListingFacility>
{
    public void Configure(EntityTypeBuilder<ListingFacility> builder)
    {
        builder.ToTable("ListingFacilities");
        builder.HasKey(x => new { x.ListingId, x.FacilityId });

        builder.HasOne(x => x.Listing)
            .WithMany(x => x.Facilities)
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Facility)
            .WithMany()
            .HasForeignKey(x => x.FacilityId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
