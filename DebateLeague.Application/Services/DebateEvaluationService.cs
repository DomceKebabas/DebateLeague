using DebateLeague.Application.DTOs.Evaluation;
using DebateLeague.Application.Interfaces;
using DebateLeague.Application.Services.Scoring;
using DebateLeague.Domain.Entities;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebateLeague.Application.Services;

/// <summary>
/// The single evaluation path (decision D3). Replaces the three racing triggers from before
/// Phase 2 (a Task.Run per argument, POST /api/AI/evaluate, and a 5-minute timer), which
/// could evaluate one debate several times and double-count player scores.
/// </summary>
public class DebateEvaluationService : IDebateEvaluationService
{
    private readonly IAppDbContext _db;
    private readonly IDebateScorer _scorer;
    private readonly IDebateNotifier _notifier;
    private readonly IEvaluationQueue _queue;
    private readonly TimeProvider _time;
    private readonly ILogger<DebateEvaluationService> _logger;

    public DebateEvaluationService(
        IAppDbContext db,
        IDebateScorer scorer,
        IDebateNotifier notifier,
        IEvaluationQueue queue,
        TimeProvider time,
        ILogger<DebateEvaluationService> logger)
    {
        _db = db;
        _scorer = scorer;
        _notifier = notifier;
        _queue = queue;
        _time = time;
        _logger = logger;
    }

    public async Task<bool> TryEvaluateAsync(int debateId, CancellationToken ct = default)
    {
        // Atomic claim: a single conditional UPDATE. If two callers race, exactly one sees 1 row.
        var claimed = await _db.DebateRounds
            .Where(d => d.Id == debateId && d.Status == DebateStatus.AwaitingEvaluation)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DebateStatus.Evaluating), ct);

        if (claimed == 0)
            return false;

        int groupId;
        try
        {
            groupId = await EvaluateClaimedAsync(debateId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Evaluation of debate {DebateId} failed; returning it to the queue", debateId);
            await _db.DebateRounds
                .Where(d => d.Id == debateId && d.Status == DebateStatus.Evaluating)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DebateStatus.AwaitingEvaluation), CancellationToken.None);
            throw;
        }

        try
        {
            await _notifier.DebateEvaluatedAsync(groupId, debateId);
        }
        catch (Exception ex)
        {
            // Results are already saved; clients also poll, so a missed push is not fatal.
            _logger.LogWarning(ex, "Debate {DebateId} evaluated but the DebateEvaluated notification failed", debateId);
        }

        return true;
    }

    /// <summary>Scores the claimed debate and saves everything in ONE SaveChanges (atomic).</summary>
    private async Task<int> EvaluateClaimedAsync(int debateId, CancellationToken ct)
    {
        var debate = await _db.DebateRounds.SingleAsync(d => d.Id == debateId, ct);

        var arguments = await _db.Arguments
            .Include(a => a.User)
            .Where(a => a.DebateRoundId == debateId && !a.IsAI)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(ct);

        if (arguments.Count == 0)
        {
            _logger.LogWarning("Debate {DebateId} has no arguments; closing it without a result", debateId);
            debate.Close();
            await _db.SaveChangesAsync(ct);
            return debate.GroupId;
        }

        var scoringArguments = arguments
            .Select(a => new ScoringArgument(a.UserId, a.User?.Username ?? "Unknown", a.IsPro, a.Content))
            .ToList();

        var teamScores = await _scorer.ScoreTeamsAsync(debate.Topic, scoringArguments, ct);

        var now = _time.GetUtcNow().UtcDateTime;
        _db.AIResults.Add(new AIResult
        {
            DebateRoundId = debateId,
            ProScore = teamScores.ProScore,
            ConScore = teamScores.ConScore,
            Summary = teamScores.Summary,
            CreatedAt = now
        });

        var pointsByUser = new Dictionary<string, int>();
        foreach (var userId in arguments.Select(a => a.UserId).Distinct())
        {
            var scores = await _scorer.ScoreParticipantAsync(debate.Topic, userId, scoringArguments, ct);
            pointsByUser[userId] = scores.TotalScore;

            _db.IndividualEvaluations.Add(new IndividualEvaluation
            {
                DebateRoundId = debateId,
                UserId = userId,
                ContentScore = scores.ContentScore,
                StructureScore = scores.StructureScore,
                StyleScore = scores.StyleScore,
                TeamworkScore = scores.TeamworkScore,
                TotalScore = scores.TotalScore,
                ContentFeedback = scores.ContentFeedback,
                StructureFeedback = scores.StructureFeedback,
                StyleFeedback = scores.StyleFeedback,
                TeamworkFeedback = scores.TeamworkFeedback,
                Strengths = scores.Strengths,
                ImprovementAreas = scores.ImprovementAreas,
                CreatedAt = now
            });
        }

        var members = await _db.TeamMembers
            .Include(m => m.Team)
            .Include(m => m.User)
            .Where(m => m.Team.DebateRoundId == debateId)
            .ToListAsync(ct);

        PlayerStats.ApplyDebateOutcome(members, pointsByUser, teamScores.ProScore, teamScores.ConScore);

        debate.CompleteEvaluation();
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Evaluated debate {DebateId}: PRO {ProScore}, CON {ConScore}, {Participants} participants",
            debateId, teamScores.ProScore, teamScores.ConScore, pointsByUser.Count);

        return debate.GroupId;
    }

    public async Task<EvaluationRequestResult> RequestEvaluationAsync(int debateId, string requesterId)
    {
        var debate = await _db.DebateRounds
            .Include(d => d.Group)
            .FirstOrDefaultAsync(d => d.Id == debateId);

        if (debate == null)
            return EvaluationRequestResult.NotFound;

        if (debate.Group.OwnerId != requesterId)
            return EvaluationRequestResult.Forbidden;

        switch (debate.Status)
        {
            case DebateStatus.Evaluated:
                return EvaluationRequestResult.AlreadyEvaluated;

            case DebateStatus.AwaitingEvaluation:
            case DebateStatus.Evaluating:
                _queue.Enqueue(debateId);
                return EvaluationRequestResult.Queued;

            case DebateStatus.Active:
                var hasArguments = await _db.Arguments.AnyAsync(a => a.DebateRoundId == debateId && !a.IsAI);
                if (!hasArguments)
                    return EvaluationRequestResult.NotReady;

                debate.MarkAwaitingEvaluation();
                await _db.SaveChangesAsync();
                _queue.Enqueue(debateId);
                return EvaluationRequestResult.Queued;

            default: // Upcoming, Closed
                return EvaluationRequestResult.NotReady;
        }
    }

    public async Task<int> QueueExpiredDebatesAsync(CancellationToken ct = default)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var expired = await _db.DebateRounds
            .Where(d => d.Status == DebateStatus.Active && d.EndDate <= now)
            .ToListAsync(ct);

        foreach (var debate in expired)
        {
            var hasArguments = await _db.Arguments.AnyAsync(a => a.DebateRoundId == debate.Id && !a.IsAI, ct);
            if (hasArguments)
            {
                debate.MarkAwaitingEvaluation();
                _logger.LogInformation("Debate {DebateId} expired; queued for evaluation", debate.Id);
            }
            else
            {
                debate.Close();
                _logger.LogInformation("Debate {DebateId} expired with no arguments; closed", debate.Id);
            }
        }

        if (expired.Count > 0)
            await _db.SaveChangesAsync(ct);

        return expired.Count;
    }

    public async Task<IReadOnlyList<int>> GetQueuedDebateIdsAsync(CancellationToken ct = default) =>
        await _db.DebateRounds
            .Where(d => d.Status == DebateStatus.AwaitingEvaluation)
            .OrderBy(d => d.EndDate)
            .Select(d => d.Id)
            .ToListAsync(ct);

    public async Task<int> RecoverInterruptedAsync(CancellationToken ct = default) =>
        await _db.DebateRounds
            .Where(d => d.Status == DebateStatus.Evaluating)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DebateStatus.AwaitingEvaluation), ct);

    public async Task<IndividualEvaluationReadDto?> GetIndividualEvaluationAsync(int debateId, string userId)
    {
        var evaluation = await _db.IndividualEvaluations
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.DebateRoundId == debateId && e.UserId == userId);

        if (evaluation == null)
            return null;

        return new IndividualEvaluationReadDto
        {
            Id = evaluation.Id,
            DebateRoundId = evaluation.DebateRoundId,
            UserId = evaluation.UserId,
            Username = evaluation.User.Username,
            ContentScore = evaluation.ContentScore,
            StructureScore = evaluation.StructureScore,
            StyleScore = evaluation.StyleScore,
            TeamworkScore = evaluation.TeamworkScore,
            TotalScore = evaluation.TotalScore,
            PointsGained = evaluation.TotalScore,
            ContentFeedback = evaluation.ContentFeedback,
            StructureFeedback = evaluation.StructureFeedback,
            StyleFeedback = evaluation.StyleFeedback,
            TeamworkFeedback = evaluation.TeamworkFeedback,
            Strengths = evaluation.Strengths,
            ImprovementAreas = evaluation.ImprovementAreas
        };
    }
}
