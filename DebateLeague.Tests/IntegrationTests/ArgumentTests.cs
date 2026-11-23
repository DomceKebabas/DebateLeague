using System.Net.Http.Json;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>
/// Phase 3 (D8): one argument per player per debate. The server decides who wrote it and
/// which side it is on, so a client cannot lie about either.
/// </summary>
public class ArgumentTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public ArgumentTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    [Fact]
    public async Task ArgumentSide_ComesFromTheCallersTeam_NotFromTheRequest()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        // PRO claims to be CON, and tries to pass the argument off as AI-written under another user.
        var response = await pro.Client.PostAsJsonAsync("/api/Argument", new
        {
            debateRoundId = debate.Id,
            content = "PRO opening.",
            isPro = false,
            isAI = true,
            userId = con.Id
        }, ApiDriver.Json);
        await ApiDriver.EnsureSuccessAsync(response, "argument");

        var stored = await _factory.QueryDbAsync(db => db.Arguments.SingleAsync(a => a.DebateRoundId == debate.Id));
        Assert.Equal((pro.Id, true, false), (stored.UserId, stored.IsPro, stored.IsAI));
    }

    // Formerly KnownBugTests.OutOfTurnArgument_Returns4xx_Not500 (fixed in Phase 4 by the exception handler).
    [Fact]
    public async Task OutOfTurnArgument_Returns4xx_Not500()
    {
        var (_, con, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var response = await _api.SubmitArgumentAsync(con, debate.Id, "Out of turn.", isPro: false);

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SecondArgumentInTheSameDebate_IsRejected()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();
        await _api.SubmitArgumentOkAsync(pro, debate.Id, "First.", isPro: true);

        var again = await _api.SubmitArgumentAsync(pro, debate.Id, "Second.", isPro: true);

        Assert.False(again.IsSuccessStatusCode);
        Assert.Equal(1, await _factory.QueryDbAsync(db => db.Arguments.CountAsync(a => a.DebateRoundId == debate.Id)));
    }
}
