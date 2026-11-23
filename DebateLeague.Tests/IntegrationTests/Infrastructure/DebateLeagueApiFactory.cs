using DebateLeague.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Testcontainers.PostgreSql;

namespace DebateLeague.Tests.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API in-process against a throwaway PostgreSQL database.
///
/// - One PostgreSQL container (Testcontainers) is shared by the whole test run, and every factory
///   gets its own empty database in it, so test classes stay isolated. If the environment variable
///   TEST_POSTGRES_CONNECTION is set (for example a CI service container), that server is used
///   instead of starting a container.
/// - The schema is created by running the real EF migration (so the migration is tested too).
/// - AI evaluation is disabled, so the deterministic MockDebateScorer is used. Tests never call OpenAI.
/// - The real DebateEvaluationWorker runs (it is the only evaluation path), polling every
///   second instead of 30 s; submissions also wake it immediately.
/// </summary>
public class DebateLeagueApiFactory : WebApplicationFactory<Program>
{
    // 70 chars: satisfies JwtOptions' 64-char minimum. Test-only value, not a real secret.
    public const string TestSigningKey = "integration-tests-only-signing-key-0123456789-abcdefghijklmnopqrstuv";

    /// <summary>Auth requests allowed per minute. Generous by default; the rate-limit test sets it low before first use.</summary>
    public string AuthPermitPerMinute { get; set; } = "100000";

    private readonly string _databaseName = $"dl_test_{Guid.NewGuid():N}";
    private string? _connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        _connectionString = SharedPostgres.CreateDatabase(_databaseName);

        // UseSetting (host configuration) is visible to code that reads builder.Configuration
        // before Build() in Program.cs, unlike ConfigureAppConfiguration.
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("JWT:SigningKey", TestSigningKey);
        builder.UseSetting("JWT:Issuer", "DebateLeague");
        builder.UseSetting("JWT:Audience", "DebateUsers");
        builder.UseSetting("FeatureFlags:EnableAIEvaluation", "false");
        builder.UseSetting("Evaluation:PollIntervalSeconds", "1");
        builder.UseSetting("RateLimiting:AuthPermitPerMinute", AuthPermitPerMinute);

        builder.ConfigureServices(services =>
        {
            // Hosted services start in registration order, so inserting this first guarantees
            // the schema exists before the evaluation worker's first cycle.
            services.Insert(0, ServiceDescriptor.Singleton<IHostedService, MigrateDatabaseOnStart>());
        });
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
        if (!disposing || _connectionString == null) return;

        SharedPostgres.DropDatabase(_databaseName);
    }
}

/// <summary>One PostgreSQL server for the whole test run, with a database per test class.</summary>
internal static class SharedPostgres
{
    private static readonly object Gate = new();
    private static PostgreSqlContainer? _container;
    private static string? _adminConnectionString;

    private static string AdminConnectionString()
    {
        lock (Gate)
        {
            if (_adminConnectionString != null) return _adminConnectionString;

            var external = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
            if (!string.IsNullOrWhiteSpace(external))
                return _adminConnectionString = external;

            // The container is stopped by Testcontainers' resource reaper when the test run ends.
            _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
            _container.StartAsync().GetAwaiter().GetResult();
            return _adminConnectionString = _container.GetConnectionString();
        }
    }

    public static string CreateDatabase(string name)
    {
        var admin = AdminConnectionString();
        using (var connection = new NpgsqlConnection(admin))
        {
            connection.Open();
            using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
            command.ExecuteNonQuery();
        }

        return new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;
    }

    public static void DropDatabase(string name)
    {
        try
        {
            NpgsqlConnection.ClearAllPools();
            using var connection = new NpgsqlConnection(AdminConnectionString());
            connection.Open();
            using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", connection);
            command.ExecuteNonQuery();
        }
        catch (Exception)
        {
            // Best effort: the container is thrown away at the end of the run anyway.
        }
    }
}

/// <summary>Applies the real EF migrations to the test database before anything else starts.</summary>
internal sealed class MigrateDatabaseOnStart(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DebateDbContext>().Database.MigrateAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
