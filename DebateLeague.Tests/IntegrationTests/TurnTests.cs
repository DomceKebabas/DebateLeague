using System.Net;
using System.Net.Http.Json;
using DebateLeague.Application.DTOs.Turn;
using DebateLeague.Domain.Enums;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>
/// The Phase 3 turn engine: who may complete or skip a turn, the "back of the line" rule,
/// forfeits, expiry auto-skip, and what happens when the sequence ends.
/// In the standard scenario PRO is the group owner and goes first; CON is a plain member.
/// </summary>
public class TurnTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public TurnTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    private static Task<TurnReadDto?> CurrentTurnAsync(TestUser viewer, int debateId) =>
        viewer.Client.GetFromJsonAsync<TurnReadDto>($"/api/Turn/debate/{debateId}/current", ApiDriver.Json);

    // Formerly KnownBugTests.CompleteTurn_ByCurrentTurnHolder_AdvancesToNextPlayer (fixed in Phase 3).
    [Fact]
    public async Task CompleteTurn_ByCurrentTurnHolder_AdvancesToNextPlayer()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var turn = await CurrentTurnAsync(pro, debate.Id);

        var response = await pro.Client.PostAsync($"/api/Turn/{turn!.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var next = await CurrentTurnAsync(pro, debate.Id);
        Assert.Equal(con.Id, next!.UserId);
    }

    // Formerly KnownBugTests.SkipTurn_ByAnotherPlayer_IsForbidden (fixed in Phase 3).
    [Fact]
    public async Task SkipTurn_ByAnotherPlayer_IsForbidden()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var turn = await CurrentTurnAsync(pro, debate.Id);

        var response = await con.Client.PostAsync($"/api/Turn/{turn!.Id}/skip", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(pro.Id, (await CurrentTurnAsync(pro, debate.Id))!.UserId);
    }

    [Fact]
    public async Task CompleteTurn_ByAnotherPlayer_IsForbidden()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var outsider = await _api.RegisterAsync("outsider");
        var turn = await CurrentTurnAsync(pro, debate.Id);

        var response = await outsider.Client.PostAsync($"/api/Turn/{turn!.Id}/complete", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GroupOwner_CanSkipAnotherPlayersTurn()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        await _api.SubmitArgumentOkAsync(pro, debate.Id, "PRO opening.", isPro: true);
        var conTurn = await CurrentTurnAsync(pro, debate.Id);
        Assert.Equal(con.Id, conTurn!.UserId);

        var response = await pro.Client.PostAsync($"/api/Turn/{conTurn.Id}/skip", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SkippedPlayer_GetsOneMoreTurnAtTheEnd()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var first = await CurrentTurnAsync(pro, debate.Id);

        await pro.Client.PostAsync($"/api/Turn/{first!.Id}/skip", null);
        Assert.Equal(con.Id, (await CurrentTurnAsync(con, debate.Id))!.UserId);

        await _api.SubmitArgumentOkAsync(con, debate.Id, "CON goes first now.", isPro: false);

        // CON is done; the skipped PRO player comes back.
        var again = await CurrentTurnAsync(pro, debate.Id);
        Assert.Equal(pro.Id, again!.UserId);
        Assert.Equal(3, again.TurnNumber);
    }

    [Fact]
    public async Task SkippedTwice_ForfeitsTheTurn_AndTheDebateIsEvaluated()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var t1 = await CurrentTurnAsync(pro, debate.Id);
        await pro.Client.PostAsync($"/api/Turn/{t1!.Id}/skip", null);
        await _api.SubmitArgumentOkAsync(con, debate.Id, "CON argues.", isPro: false);
        var t3 = await CurrentTurnAsync(pro, debate.Id);
        var second = await pro.Client.PostAsync($"/api/Turn/{t3!.Id}/skip", null);

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        // Nobody is eligible any more: the sequence is over and the debate is evaluated.
        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);
    }

    [Fact]
    public async Task EveryoneSkippingOut_WithoutArguments_ClosesTheDebate()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();

        // PRO, CON, PRO, CON each skip: both players forfeit and nobody ever argued.
        foreach (var player in new[] { pro, con, pro, con })
        {
            var turn = await CurrentTurnAsync(player, debate.Id);
            var response = await player.Client.PostAsync($"/api/Turn/{turn!.Id}/skip", null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Equal(DebateStatus.Closed, (await _api.GetDebateAsync(pro, debate.Id)).Status);
    }

    [Fact]
    public async Task ExpiredTurn_IsSkippedByTheWorker_AndTheNextPlayerGetsTheTurn()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        await _factory.QueryDbAsync(db => db.Turns.Where(t => t.DebateRoundId == debate.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TurnExpiresAt, DateTime.UtcNow.AddMinutes(-1))));

        // PRO is too late to argue even before the worker has run.
        var late = await _api.SubmitArgumentAsync(pro, debate.Id, "Too late.", isPro: true);
        Assert.True(ApiDriver.IsClientError(late.StatusCode) || late.StatusCode == HttpStatusCode.InternalServerError);

        var deadline = DateTime.UtcNow.AddSeconds(15);
        TurnReadDto? current;
        do
        {
            await Task.Delay(200);
            current = await CurrentTurnAsync(pro, debate.Id);
        } while (current?.UserId != con.Id && DateTime.UtcNow < deadline);

        Assert.Equal(con.Id, current?.UserId);
        Assert.True(await _factory.QueryDbAsync(db =>
            db.Turns.AnyAsync(t => t.DebateRoundId == debate.Id && t.TurnNumber == 1 && t.IsSkipped)));
    }
}
