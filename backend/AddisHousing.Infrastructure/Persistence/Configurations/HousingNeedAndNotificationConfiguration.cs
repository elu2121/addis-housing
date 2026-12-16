using AddisHousing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class HousingNeedConfiguration : IEntityTypeConfiguration<HousingNeed>
{
    public void Configure(EntityTypeBuilder<HousingNeed> builder)
    {
        builder.ToTable("HousingNeeds");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.MinBudgetEtb).HasColumnType("decimal(18,2)");
        builder.Property(x => x.MaxBudgetEtb).HasColumnType("decimal(18,2)");
        builder.Property(x => x.IsActive).HasDefaultValue(true);

        builder.HasOne(x => x.Seeker)
            .WithMany()
            .HasForeignKey(x => x.SeekerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class HousingNeedPropertyTypeConfiguration : IEntityTypeConfiguration<HousingNeedPropertyType>
{
    public void Configure(EntityTypeBuilder<HousingNeedPropertyType> builder)
    {
        builder.ToTable("HousingNeedPropertyTypes");
        builder.HasKey(x => new { x.HousingNeedId, x.PropertyTypeId });

        builder.HasOne(x => x.HousingNeed)
            .WithMany(x => x.PropertyTypes)
            .HasForeignKey(x => x.HousingNeedId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PropertyType)
            .WithMany()
            .HasForeignKey(x => x.PropertyTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class HousingNeedNeighborhoodConfiguration : IEntityTypeConfiguration<HousingNeedNeighborhood>
{
    public void Configure(EntityTypeBuilder<HousingNeedNeighborhood> builder)
    {
        builder.ToTable("HousingNeedNeighborhoods");
        builder.HasKey(x => new { x.HousingNeedId, x.NeighborhoodId });

        builder.HasOne(x => x.HousingNeed)
            .WithMany(x => x.Neighborhoods)
            .HasForeignKey(x => x.HousingNeedId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Neighborhood)
            .WithMany()
            .HasForeignKey(x => x.NeighborhoodId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class HousingNeedFacilityConfiguration : IEntityTypeConfiguration<HousingNeedFacility>
{
    public void Configure(EntityTypeBuilder<HousingNeedFacility> builder)
    {
        builder.ToTable("HousingNeedFacilities");
        builder.HasKey(x => new { x.HousingNeedId, x.FacilityId });

        builder.HasOne(x => x.HousingNeed)
            .WithMany(x => x.Facilities)
            .HasForeignKey(x => x.HousingNeedId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Facility)
            .WithMany()
            .HasForeignKey(x => x.FacilityId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MatchAlertConfiguration : IEntityTypeConfiguration<MatchAlert>
{
    public void Configure(EntityTypeBuilder<MatchAlert> builder)
    {
        builder.ToTable("MatchAlerts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ParametersJson).IsRequired().HasMaxLength(2000);

        // BR-04: Unique per (HousingNeedId, ListingId).
        builder.HasIndex(x => new { x.HousingNeedId, x.ListingId }).IsUnique();

        builder.HasOne(x => x.HousingNeed)
            .WithMany()
            .HasForeignKey(x => x.HousingNeedId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Listing)
            .WithMany()
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ParametersJson).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.LinkUrl).HasMaxLength(300);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
