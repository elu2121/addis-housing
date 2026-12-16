using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class VerificationSubmissionConfiguration : IEntityTypeConfiguration<VerificationSubmission>
{
    public void Configure(EntityTypeBuilder<VerificationSubmission> builder)
    {
        builder.ToTable("VerificationSubmissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DocumentType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.FrontPhotoPath).IsRequired().HasMaxLength(500);
        builder.Property(x => x.BackPhotoPath).HasMaxLength(500);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(VerificationStatus.Pending);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ReviewedByAdmin)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ListingReportConfiguration : IEntityTypeConfiguration<ListingReport>
{
    public void Configure(EntityTypeBuilder<ListingReport> builder)
    {
        builder.ToTable("ListingReports");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Reason).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(1000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(ReportStatus.Open);

        builder.HasIndex(x => new { x.ReporterId, x.ListingId }).IsUnique();

        builder.HasOne(x => x.Listing)
            .WithMany()
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Reporter)
            .WithMany()
            .HasForeignKey(x => x.ReporterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Action).IsRequired().HasMaxLength(100);
        builder.Property(x => x.TargetType).IsRequired().HasMaxLength(50);
        builder.Property(x => x.TargetId).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Reason).HasMaxLength(500);

        builder.HasOne(x => x.ActorUser)
            .WithMany()
            .HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
