using AddisHousing.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<PropertyType> PropertyTypes => Set<PropertyType>();
    public DbSet<Neighborhood> Neighborhoods => Set<Neighborhood>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingPhoto> ListingPhotos => Set<ListingPhoto>();
    public DbSet<ListingFacility> ListingFacilities => Set<ListingFacility>();
    public DbSet<VerificationSubmission> VerificationSubmissions => Set<VerificationSubmission>();
    public DbSet<ListingReport> ListingReports => Set<ListingReport>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
