using AddisHousing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class StayRequestConfiguration : IEntityTypeConfiguration<StayRequest>
{
    public void Configure(EntityTypeBuilder<StayRequest> builder)
    {
        builder.ToTable("StayRequests");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Message).HasMaxLength(1000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(x => x.Listing)
            .WithMany()
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Seeker)
            .WithMany()
            .HasForeignKey(x => x.SeekerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
