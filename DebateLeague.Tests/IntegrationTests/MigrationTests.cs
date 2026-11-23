using DebateLeague.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>
/// Migrations against databases that already hold data, not just empty ones.
/// </summary>
public class MigrationTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"debateleague-migration-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task UniqueEvaluationPerDebate_RemovesPrePhase2Duplicates_KeepingTheEarliestRow()
    {
        await using var db = new DebateDbContext(new DbContextOptionsBuilder<DebateDbContext>()
            .UseSqlite($"Data Source={_path}").Options);
        var migrator = db.GetService<IMigrator>();

        // Schema as it was before this migration, with duplicates the old pipeline could create.
        await migrator.MigrateAsync("20261112172158_RemoveUnusedDebateFields");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Users (Id, Username, Email, PasswordHash, TotalScore, Wins, Losses, TotalDebates, CreatedAt)
                VALUES ('u1', 'alice', 'a@x.test', 'h', 0, 0, 0, 0, '2025-01-01');
            INSERT INTO Groups (Id, Name, OwnerId, CreatedAt) VALUES (1, 'g', 'u1', '2025-01-01');
            INSERT INTO DebateRounds (Id, Topic, StartDate, EndDate, Status, GroupId)
                VALUES (1, 't', '2025-01-01', '2025-01-02', 3, 1);
            INSERT INTO AIResults (Id, DebateRoundId, Summary, ProScore, ConScore, CreatedAt) VALUES
                (10, 1, 'first', 650, 550, '2025-01-02'),
                (11, 1, 'duplicate', 650, 550, '2025-01-02');
            INSERT INTO IndividualEvaluations (Id, DebateRoundId, UserId, ContentScore, StructureScore, StyleScore,
                TeamworkScore, TotalScore, ContentFeedback, StructureFeedback, StyleFeedback, TeamworkFeedback,
                Strengths, ImprovementAreas, CreatedAt) VALUES
                (20, 1, 'u1', 300, 150, 150, 150, 750, '', '', '', '', '', '', '2025-01-02'),
                (21, 1, 'u1', 300, 150, 150, 150, 750, '', '', '', '', '', '', '2025-01-02');
            """);

        await migrator.MigrateAsync(); // to latest

        Assert.Equal(new[] { 10 }, await db.AIResults.Select(r => r.Id).ToListAsync());
        Assert.Equal(new[] { 20 }, await db.IndividualEvaluations.Select(e => e.Id).ToListAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(_path); } catch (IOException) { /* best effort */ }
    }
}
