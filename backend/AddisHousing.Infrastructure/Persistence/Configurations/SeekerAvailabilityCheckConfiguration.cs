using AddisHousing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class SeekerAvailabilityCheckConfiguration : IEntityTypeConfiguration<SeekerAvailabilityCheck>
{
    public void Configure(EntityTypeBuilder<SeekerAvailabilityCheck> builder)
    {
        builder.Property(x => x.AmountEtb).HasColumnType("decimal(18,2)").IsRequired();
    }
}
