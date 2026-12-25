using AddisHousing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class FeeSettingConfiguration : IEntityTypeConfiguration<FeeSetting>
{
    public void Configure(EntityTypeBuilder<FeeSetting> builder)
    {
        builder.Property(x => x.Value).HasColumnType("decimal(18,2)").IsRequired();
    }
}

public class FeeSettingChangeLogConfiguration : IEntityTypeConfiguration<FeeSettingChangeLog>
{
    public void Configure(EntityTypeBuilder<FeeSettingChangeLog> builder)
    {
        builder.Property(x => x.OldValue).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.NewValue).HasColumnType("decimal(18,2)").IsRequired();
    }
}
