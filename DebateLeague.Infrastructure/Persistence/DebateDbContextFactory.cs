using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DebateLeague.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by `dotnet ef`. It only needs the provider to generate migrations,
/// so it does not connect; `dotnet ef database update` uses ConnectionStrings__Default
/// (or --connection) and falls back to the local docker compose database.
/// </summary>
public class DebateDbContextFactory : IDesignTimeDbContextFactory<DebateDbContext>
{
    private const string LocalComposeConnection =
        "Host=localhost;Port=5433;Database=debateleague;Username=debateleague;Password=debateleague_dev";

    public DebateDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? LocalComposeConnection;
        var optionsBuilder = new DbContextOptionsBuilder<DebateDbContext>().UseNpgsql(connectionString);
        return new DebateDbContext(optionsBuilder.Options);
    }
}
