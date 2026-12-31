using AddisHousing.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();
    public DbSet<PasswordResetOtp> PasswordResetOtps => Set<PasswordResetOtp>();
    public DbSet<PropertyType> PropertyTypes => Set<PropertyType>();
    public DbSet<Neighborhood> Neighborhoods => Set<Neighborhood>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingPhoto> ListingPhotos => Set<ListingPhoto>();
    public DbSet<ListingFacility> ListingFacilities => Set<ListingFacility>();
    public DbSet<ListingPayment> ListingPayments => Set<ListingPayment>();
    public DbSet<ListingInspection> ListingInspections => Set<ListingInspection>();
    public DbSet<HousingNeed> HousingNeeds => Set<HousingNeed>();
    public DbSet<HousingNeedPropertyType> HousingNeedPropertyTypes => Set<HousingNeedPropertyType>();
    public DbSet<HousingNeedNeighborhood> HousingNeedNeighborhoods => Set<HousingNeedNeighborhood>();
    public DbSet<HousingNeedFacility> HousingNeedFacilities => Set<HousingNeedFacility>();
    public DbSet<MatchAlert> MatchAlerts => Set<MatchAlert>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Inquiry> Inquiries => Set<Inquiry>();
    public DbSet<StayRequest> StayRequests => Set<StayRequest>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<VerificationSubmission> VerificationSubmissions => Set<VerificationSubmission>();
    public DbSet<ListingReport> ListingReports => Set<ListingReport>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<SeekerAvailabilityCheck> SeekerAvailabilityChecks => Set<SeekerAvailabilityCheck>();
    public DbSet<FeeSetting> FeeSettings => Set<FeeSetting>();
    public DbSet<FeeSettingChangeLog> FeeSettingChangeLogs => Set<FeeSettingChangeLog>();
    public DbSet<NearbyNeighborhood> NearbyNeighborhoods => Set<NearbyNeighborhood>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<User>()
            .HasOne(u => u.Neighborhood)
            .WithMany()
            .HasForeignKey(u => u.NeighborhoodId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<NearbyNeighborhood>(b =>
        {
            b.HasKey(x => new { x.NeighborhoodId, x.NearbyNeighborhoodId });
            b.HasOne(x => x.Neighborhood)
                .WithMany()
                .HasForeignKey(x => x.NeighborhoodId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Nearby)
                .WithMany()
                .HasForeignKey(x => x.NearbyNeighborhoodId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
