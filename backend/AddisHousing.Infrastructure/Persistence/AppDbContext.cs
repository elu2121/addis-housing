using Microsoft.EntityFrameworkCore;

namespace AddisHousing.Infrastructure.Persistence;

// The AppDbContext is the bridge between the C# code and the SQL Server database.
// Each DbSet we add later becomes one table.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
}
