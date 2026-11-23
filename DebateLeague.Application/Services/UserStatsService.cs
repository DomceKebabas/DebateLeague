using DebateLeague.Application.Interfaces;
using DebateLeague.Application.Services.Scoring;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebateLeague.Application.Services;

public class UserStatsService : IUserStatsService
{
    private readonly IAppDbContext _db;
    private readonly ILogger<UserStatsService> _logger;

    public UserStatsService(IAppDbContext db, ILogger<UserStatsService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<StatsRecomputeSummary> RecomputeAllAsync(CancellationToken ct = default)
    {
        var users = await _db.Users.ToListAsync(ct);
        foreach (var user in users)
            user.ResetStats();

        var evaluatedDebateIds = await _db.DebateRounds
            .Where(d => d.Status == DebateStatus.Evaluated)
            .Select(d => d.Id)
            .ToListAsync(ct);

        var applied = 0;
        foreach (var debateId in evaluatedDebateIds)
        {
            // Pre-Phase-2 data can contain duplicates; the earliest row is the one that counts.
            var result = await _db.AIResults
                .Where(r => r.DebateRoundId == debateId)
                .OrderBy(r => r.Id)
                .FirstOrDefaultAsync(ct);
            if (result == null)
                continue;

            var pointsByUser = (await _db.IndividualEvaluations
                    .Where(e => e.DebateRoundId == debateId)
                    .OrderBy(e => e.Id)
                    .ToListAsync(ct))
                .GroupBy(e => e.UserId)
                .ToDictionary(g => g.Key, g => g.First().TotalScore);

            // Users are already tracked from the ToListAsync above, so these members share
            // the same User instances that were just reset.
            var members = await _db.TeamMembers
                .Include(m => m.Team)
                .Include(m => m.User)
                .Where(m => m.Team.DebateRoundId == debateId)
                .ToListAsync(ct);

            PlayerStats.ApplyDebateOutcome(members, pointsByUser, result.ProScore, result.ConScore);
            applied++;
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Recomputed stats for {Users} users from {Debates} evaluated debates", users.Count, applied);

        return new StatsRecomputeSummary(users.Count, applied);
    }
}
