using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.FullName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(u => u.Email)
            .HasMaxLength(256);

        builder.Property(u => u.Phone)
            .HasMaxLength(32);

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(512);

        builder.Property(u => u.VerificationStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(VerificationStatus.None);

        builder.Property(u => u.PreferredLanguage)
            .IsRequired()
            .HasMaxLength(5)
            .HasDefaultValue("en");

        builder.Property(u => u.IsEmailVerified)
            .HasDefaultValue(true);

        // ValueGeneratedNever ensures EF Core always sends IsPhoneVerified on INSERT
        // so false is never replaced by the SQL Server default (1) for existing rows.
        builder.Property(u => u.IsPhoneVerified)
            .HasDefaultValue(true)
            .ValueGeneratedNever();

        builder.Property(u => u.IsActive)
            .HasDefaultValue(true);

        builder.Property(u => u.CreatedAtUtc)
            .IsRequired();

        // Filtered unique indexes: allow multiple NULLs, enforce uniqueness when non-null.
        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasFilter("[Email] IS NOT NULL");

        builder.HasIndex(u => u.Phone)
            .IsUnique()
            .HasFilter("[Phone] IS NOT NULL");
    }
}
