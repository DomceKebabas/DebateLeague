using DebateLeague.Infrastructure.BackgroundJobs;
using DebateLeague.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace DebateLeague.Tests.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API in-process against a throwaway SQLite file database.
///
/// - The schema is created by running the real EF migrations (so migrations are tested too).
/// - A temp *file* is used instead of SQLite in-memory because ArgumentService evaluates
///   debates in a fire-and-forget Task.Run with its own DbContext; separate connections
///   to one file are safe, whereas one shared in-memory connection is not thread-safe.
/// - AI evaluation is disabled, so the deterministic mock scorer is used. Tests never call OpenAI.
/// - The 5-minute DebateEvaluationBackgroundService is removed to keep tests deterministic.
/// </summary>
public class DebateLeagueApiFactory : WebApplicationFactory<Program>
{
    // 70 chars: satisfies JwtOptions' 64-char minimum. Test-only value, not a real secret.
    public const string TestSigningKey = "integration-tests-only-signing-key-0123456789-abcdefghijklmnopqrstuv";

    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"debateleague-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // UseSetting (host configuration) is visible to code that reads builder.Configuration
        // before Build() in Program.cs, unlike ConfigureAppConfiguration.
        builder.UseSetting("JWT:SigningKey", TestSigningKey);
        builder.UseSetting("JWT:Issuer", "DebateLeague");
        builder.UseSetting("JWT:Audience", "DebateUsers");
        builder.UseSetting("FeatureFlags:EnableAIEvaluation", "false");

        builder.ConfigureServices(services =>
        {
            // Replace the hard-coded "Data Source=debate.db" registration from Program.cs.
            services.RemoveAll<DbContextOptions<DebateDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<DebateDbContext>>();
            services.AddDbContext<DebateDbContext>(o => o.UseSqlite($"Data Source={_databasePath}"));

            var backgroundEvaluator = services.SingleOrDefault(d =>
                d.ServiceType == typeof(IHostedService) &&
                d.ImplementationType == typeof(DebateEvaluationBackgroundService));
            if (backgroundEvaluator != null)
                services.Remove(backgroundEvaluator);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<DebateDbContext>().Database.Migrate();

        return host;
    }

    /// <summary>Runs a query against the test database in its own scope.</summary>
    public async Task<T> QueryDbAsync<T>(Func<DebateDbContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DebateDbContext>();
        return await query(db);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;

        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _databasePath, _databasePath + "-wal", _databasePath + "-shm" })
        {
            try { File.Delete(file); } catch (IOException) { /* best effort */ }
        }
    }
}
