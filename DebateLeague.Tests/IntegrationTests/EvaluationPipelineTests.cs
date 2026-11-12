using System.Net;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Enums;
using DebateLeague.Infrastructure.AI;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>
/// Guarantees of the Phase 2 evaluation pipeline (decisions D3–D5): a debate is evaluated
/// exactly once, by the worker, and player stats are recorded exactly once.
/// </summary>
public class EvaluationPipelineTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public EvaluationPipelineTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    // Formerly KnownBugTests.Evaluation_TriggeredAgain_DoesNotDuplicateResultsOrScores (fixed in Phase 2).
    [Fact]
    public async Task Evaluation_TriggeredAgain_DoesNotDuplicateResultsOrScores()
    {
        var (pro, con, debate) = await _api.PlayTwoPlayerDebateAsync();
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        var again = await pro.Client.PostAsync($"/api/AI/evaluate/{debate.Id}", null);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        await Task.Delay(1500); // give the worker a full poll cycle to (not) do anything
        await AssertEvaluatedExactlyOnceAsync(debate.Id, pro, con);
    }

    // Formerly KnownBugTests.Evaluation_UpdatesWinsLossesAndDebateCount (fixed in Phase 2).
    [Fact]
    public async Task Evaluation_UpdatesWinsLossesAndDebateCount()
    {
        var (pro, con, debate) = await _api.PlayTwoPlayerDebateAsync();
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        var proUser = await _factory.QueryDbAsync(db => db.Users.SingleAsync(u => u.Id == pro.Id));
        var conUser = await _factory.QueryDbAsync(db => db.Users.SingleAsync(u => u.Id == con.Id));

        // The mock scorer always scores PRO 650, CON 550.
        Assert.Equal((1, 1, 0), (proUser.TotalDebates, proUser.Wins, proUser.Losses));
        Assert.Equal((1, 0, 1), (conUser.TotalDebates, conUser.Wins, conUser.Losses));
    }

    [Fact]
    public async Task Evaluation_StoresMockTeamScores_AndEachPlayersOwnTotal()
    {
        var (pro, con, debate) = await _api.PlayTwoPlayerDebateAsync();
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        var result = await _factory.QueryDbAsync(db => db.AIResults.SingleAsync(r => r.DebateRoundId == debate.Id));
        Assert.Equal((MockDebateScorer.MockProScore, MockDebateScorer.MockConScore), (result.ProScore, result.ConScore));
        await AssertEvaluatedExactlyOnceAsync(debate.Id, pro, con);
    }

    [Fact]
    public async Task ConcurrentEvaluationAttempts_EvaluateExactlyOnce()
    {
        // Regression test for the pre-Phase-2 race (several Task.Runs evaluating one debate).
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        await _api.SubmitArgumentOkAsync(pro, debate.Id, "PRO opening.", isPro: true);
        await _api.SubmitArgumentOkAsync(con, debate.Id, "CON reply.", isPro: false);

        // Re-arm the same debate (whether or not the worker already ran) and fire 8 simultaneous
        // claims at it, with the worker also running. Exactly one may win.
        await ResetEvaluationAsync(pro, debate.Id);

        var attempts = Enumerable.Range(0, 8).Select(async _ =>
        {
            using var scope = _factory.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IDebateEvaluationService>().TryEvaluateAsync(debate.Id);
        });
        var wins = (await Task.WhenAll(attempts)).Count(won => won);

        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);
        Assert.True(wins <= 1, $"{wins} concurrent attempts claimed the same debate");
        await AssertEvaluatedExactlyOnceAsync(debate.Id, pro, con);
    }

    [Fact]
    public async Task RequestEvaluation_ByNonOwner_IsForbidden()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync(); // pro owns the group
        await _api.SubmitArgumentOkAsync(pro, debate.Id, "PRO opening.", isPro: true);

        var response = await con.Client.PostAsync($"/api/AI/evaluate/{debate.Id}", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(DebateStatus.Active, (await _api.GetDebateAsync(pro, debate.Id)).Status);
    }

    [Fact]
    public async Task RequestEvaluation_WithoutArguments_IsConflict()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var response = await pro.Client.PostAsync($"/api/AI/evaluate/{debate.Id}", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task RequestEvaluation_ByOwner_EndsDebateEarly_AndEvaluatesIt()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();
        await _api.SubmitArgumentOkAsync(pro, debate.Id, "PRO opening.", isPro: true); // CON never argues

        var response = await pro.Client.PostAsync($"/api/AI/evaluate/{debate.Id}", null);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);
        Assert.Equal(1, await _factory.QueryDbAsync(db => db.AIResults.CountAsync(r => r.DebateRoundId == debate.Id)));
    }

    [Fact]
    public async Task ExpiredDebate_WithArguments_IsEvaluatedByTheWorker()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        await _api.SubmitArgumentOkAsync(pro, debate.Id, "PRO opening.", isPro: true);

        await ExpireAsync(debate.Id);

        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        // CON never argued: no individual evaluation, but the debate still counts (as a loss).
        var conUser = await _factory.QueryDbAsync(db => db.Users.SingleAsync(u => u.Id == con.Id));
        Assert.Equal((0, 1, 1), (conUser.TotalScore, conUser.TotalDebates, conUser.Losses));
        Assert.False(await _factory.QueryDbAsync(db =>
            db.IndividualEvaluations.AnyAsync(e => e.DebateRoundId == debate.Id && e.UserId == con.Id)));
    }

    [Fact]
    public async Task ExpiredDebate_WithoutArguments_IsClosed()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();

        await ExpireAsync(debate.Id);

        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Closed);
        Assert.False(await _factory.QueryDbAsync(db => db.AIResults.AnyAsync(r => r.DebateRoundId == debate.Id)));
    }

    [Fact]
    public async Task InterruptedEvaluation_IsRecovered_AndCompleted()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();
        await _api.SubmitArgumentOkAsync(pro, debate.Id, "PRO opening.", isPro: true);
        // Simulate a crash mid-scoring: the debate is stuck in Evaluating with no results.
        await _factory.QueryDbAsync(db => db.DebateRounds.Where(d => d.Id == debate.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DebateStatus.Evaluating)));

        using (var scope = _factory.Services.CreateScope())
        {
            var recovered = await scope.ServiceProvider.GetRequiredService<IDebateEvaluationService>().RecoverInterruptedAsync();
            Assert.True(recovered >= 1);
        }

        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);
        Assert.Equal(1, await _factory.QueryDbAsync(db => db.AIResults.CountAsync(r => r.DebateRoundId == debate.Id)));
    }

    [Fact]
    public async Task RecomputeStats_RepairsDoubleCountedCounters()
    {
        var (pro, con, debate) = await _api.PlayTwoPlayerDebateAsync();
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        // Simulate pre-Phase-2 corruption: scores and wins counted several times.
        await _factory.QueryDbAsync(db => db.Users.Where(u => u.Id == pro.Id || u.Id == con.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.TotalScore, u => u.TotalScore * 3)
                .SetProperty(u => u.Wins, 7)
                .SetProperty(u => u.TotalDebates, 9)));

        using (var scope = _factory.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<IUserStatsService>().RecomputeAllAsync();

        await AssertEvaluatedExactlyOnceAsync(debate.Id, pro, con);
        var proUser = await _factory.QueryDbAsync(db => db.Users.SingleAsync(u => u.Id == pro.Id));
        Assert.Equal((1, 1), (proUser.TotalDebates, proUser.Wins));
    }

    private Task ExpireAsync(int debateId) =>
        _factory.QueryDbAsync(db => db.DebateRounds.Where(d => d.Id == debateId)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.EndDate, DateTime.UtcNow.AddMinutes(-1))));

    /// <summary>Deletes results and puts the debate back in the queue, as if never evaluated.</summary>
    private async Task ResetEvaluationAsync(TestUser viewer, int debateId)
    {
        await _api.WaitForStatusAsync(viewer, debateId, DebateStatus.Evaluated);
        await _factory.QueryDbAsync(async db =>
        {
            var userIds = await db.IndividualEvaluations.Where(e => e.DebateRoundId == debateId)
                .Select(e => e.UserId).ToListAsync();
            await db.AIResults.Where(r => r.DebateRoundId == debateId).ExecuteDeleteAsync();
            await db.IndividualEvaluations.Where(e => e.DebateRoundId == debateId).ExecuteDeleteAsync();
            await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteUpdateAsync(s => s
                .SetProperty(u => u.TotalScore, 0).SetProperty(u => u.Wins, 0)
                .SetProperty(u => u.Losses, 0).SetProperty(u => u.TotalDebates, 0));
            return await db.DebateRounds.Where(d => d.Id == debateId)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, DebateStatus.AwaitingEvaluation));
        });
    }

    private async Task AssertEvaluatedExactlyOnceAsync(int debateId, params TestUser[] players)
    {
        Assert.Equal(1, await _factory.QueryDbAsync(db => db.AIResults.CountAsync(r => r.DebateRoundId == debateId)));

        foreach (var player in players)
        {
            var evaluation = Assert.Single(await _factory.QueryDbAsync(db => db.IndividualEvaluations
                .Where(e => e.DebateRoundId == debateId && e.UserId == player.Id).ToListAsync()));
            var user = await _factory.QueryDbAsync(db => db.Users.SingleAsync(u => u.Id == player.Id));
            Assert.Equal(evaluation.TotalScore, user.TotalScore);
        }
    }
}
