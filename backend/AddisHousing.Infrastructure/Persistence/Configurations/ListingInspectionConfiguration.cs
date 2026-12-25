using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class ListingInspectionConfiguration : IEntityTypeConfiguration<ListingInspection>
{
    public void Configure(EntityTypeBuilder<ListingInspection> builder)
    {
        builder.ToTable("ListingInspections");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OldAreaSqm).HasColumnType("decimal(18,2)");
        builder.Property(x => x.NewAreaSqm).HasColumnType("decimal(18,2)");
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(InspectionStatus.Assigned);

        builder.HasOne(x => x.Listing)
            .WithMany()
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Checker)
            .WithMany()
            .HasForeignKey(x => x.CheckerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
