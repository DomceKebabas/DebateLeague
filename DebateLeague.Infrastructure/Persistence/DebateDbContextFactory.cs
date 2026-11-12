using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DebateLeague.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for creating DbContext instances during migrations
/// </summary>
public class DebateDbContextFactory : IDesignTimeDbContextFactory<DebateDbContext>
{
    public DebateDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<DebateDbContext>();

        // Use SQLite for migrations (same as runtime)
        optionsBuilder.UseSqlite("Data Source=debate.db");

        return new DebateDbContext(optionsBuilder.Options);
    }
}
