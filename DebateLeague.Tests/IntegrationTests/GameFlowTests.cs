using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DebateLeague.Application.DTOs.AIResult;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.DTOs.Evaluation;
using DebateLeague.Application.DTOs.Turn;
using DebateLeague.Domain.Enums;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>
/// Characterization tests for the main game flow, exactly as the React frontend drives it:
/// debate → vote → create teams → initialize turns → submit arguments → auto-evaluation.
/// These pin behavior that works today, so the Phase 2+ refactors can't silently break it.
/// </summary>
public class GameFlowTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public GameFlowTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    [Fact]
    public async Task TwoPlayerDebate_PlaysThroughToEvaluation()
    {
        var (pro, con, debate) = await _api.PlayTwoPlayerDebateAsync();

        await _api.WaitForStatusAsync(pro, debate.Id, DebateStatus.Evaluated);

        var result = await pro.Client.GetFromJsonAsync<AIResultReadDto>($"/api/Debate/{debate.Id}/result", ApiDriver.Json);
        Assert.NotNull(result);
        Assert.True(result!.ProScore > 0 && result.ConScore > 0, "mock scorer should give both sides points");
        Assert.False(string.IsNullOrWhiteSpace(result.Summary));

        var arguments = await pro.Client.GetFromJsonAsync<List<ArgumentReadDto>>($"/api/Debate/{debate.Id}/arguments", ApiDriver.Json);
        Assert.Equal(2, arguments!.Count);
        Assert.Equal(new[] { true, false }, arguments.Select(a => a.IsPro));

        foreach (var player in new[] { pro, con })
        {
            var evaluation = await player.Client.GetFromJsonAsync<IndividualEvaluationReadDto>(
                $"/api/AI/individual/{debate.Id}/{player.Id}", ApiDriver.Json);
            Assert.Equal(player.Id, evaluation!.UserId);
            Assert.InRange(evaluation.TotalScore, 1, 1000);
            Assert.Equal(evaluation.ContentScore + evaluation.StructureScore + evaluation.StyleScore + evaluation.TeamworkScore,
                evaluation.TotalScore);
        }
    }

    [Fact]
    public async Task Teams_AreBuiltFromVotes_WithALeaderEach()
    {
        var pro = await _api.RegisterAsync("pro");
        var con = await _api.RegisterAsync("con");
        var group = await _api.CreateGroupAsync(pro, con);
        var debate = await _api.CreateActiveDebateAsync(pro, group.Id);
        await _api.VoteAsync(pro, debate.Id, isPro: true);
        await _api.VoteAsync(con, debate.Id, isPro: false);

        var teams = await _api.CreateTeamsAsync(pro, debate.Id);

        Assert.Equal(2, teams.Count);
        var proTeam = Assert.Single(teams, t => t.IsPro);
        var conTeam = Assert.Single(teams, t => !t.IsPro);
        Assert.Equal(pro.Id, Assert.Single(proTeam.Members).UserId);
        Assert.Equal(con.Id, Assert.Single(conTeam.Members).UserId);
        Assert.All(teams, t => Assert.True(Assert.Single(t.Members).IsLeader));
        Assert.All(teams, t => Assert.Equal(1000, t.WordLimit));
    }

    [Fact]
    public async Task CreateTeams_IsIdempotent()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var again = await _api.CreateTeamsAsync(pro, debate.Id);

        Assert.Equal(2, again.Count);
        Assert.Equal(2, await _factory.QueryDbAsync(db => db.Teams.CountAsync(t => t.DebateRoundId == debate.Id)));
    }

    [Fact]
    public async Task CanCreateTeams_IsFalse_WhenOnlyOneSideVoted()
    {
        var a = await _api.RegisterAsync("a");
        var b = await _api.RegisterAsync("b");
        var group = await _api.CreateGroupAsync(a, b);
        var debate = await _api.CreateActiveDebateAsync(a, group.Id);
        await _api.VoteAsync(a, debate.Id, isPro: true);
        await _api.VoteAsync(b, debate.Id, isPro: true);

        var check = await a.Client.GetFromJsonAsync<JsonElement>($"/api/Team/debate/{debate.Id}/can-create", ApiDriver.Json);

        Assert.False(check.GetProperty("canCreate").GetBoolean());
        Assert.Contains("CON", check.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Turns_StartWithProLeader_AndAlternateAfterEachArgument()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var first = await pro.Client.GetFromJsonAsync<TurnReadDto>($"/api/Turn/debate/{debate.Id}/current", ApiDriver.Json);
        Assert.Equal(pro.Id, first!.UserId);
        Assert.True(first.IsPro);
        Assert.True(await IsMyTurnAsync(pro, debate.Id));
        Assert.False(await IsMyTurnAsync(con, debate.Id));

        await _api.SubmitArgumentOkAsync(pro, debate.Id, "Opening argument for PRO.", isPro: true);

        var second = await con.Client.GetFromJsonAsync<TurnReadDto>($"/api/Turn/debate/{debate.Id}/current", ApiDriver.Json);
        Assert.Equal(con.Id, second!.UserId);
        Assert.Equal(2, second.TurnNumber);
        Assert.True(await IsMyTurnAsync(con, debate.Id));

        var history = await pro.Client.GetFromJsonAsync<List<TurnReadDto>>($"/api/Turn/debate/{debate.Id}/history", ApiDriver.Json);
        Assert.Equal(2, history!.Count);
        Assert.True(history[0].IsCompleted);
    }

    [Fact]
    public async Task Argument_OutOfTurn_IsRejected_AndNotStored()
    {
        var (_, con, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var response = await _api.SubmitArgumentAsync(con, debate.Id, "CON tries to jump the queue.", isPro: false);

        // Currently a 500 (see KnownBugTests.OutOfTurnArgument_Returns4xx_Not500); only pin "rejected" here.
        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(0, await _factory.QueryDbAsync(db => db.Arguments.CountAsync(a => a.DebateRoundId == debate.Id)));
    }

    [Fact]
    public async Task Argument_OverPersonalWordLimit_IsRejected()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var tooLong = string.Join(' ', Enumerable.Repeat("word", 301)); // allocation is 300 words

        var response = await _api.SubmitArgumentAsync(pro, debate.Id, tooLong, isPro: true);

        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(0, await _factory.QueryDbAsync(db => db.Arguments.CountAsync(a => a.DebateRoundId == debate.Id)));
    }

    [Fact]
    public async Task Argument_UpdatesWordUsage()
    {
        var (pro, _, debate) = await _api.SetUpTwoPlayerDebateAsync();

        await _api.SubmitArgumentOkAsync(pro, debate.Id, "one two three four five", isPro: true);

        var member = await _factory.QueryDbAsync(db => db.TeamMembers.Include(m => m.Team)
            .SingleAsync(m => m.UserId == pro.Id && m.Team.DebateRoundId == debate.Id));
        Assert.Equal(5, member.WordsUsed);
        Assert.Equal(5, member.Team.TotalWordsUsed);
    }

    [Fact]
    public async Task Vote_Twice_IsRejected()
    {
        var a = await _api.RegisterAsync("a");
        var group = await _api.CreateGroupAsync(a);
        var debate = await _api.CreateActiveDebateAsync(a, group.Id);
        await _api.VoteAsync(a, debate.Id, isPro: true);

        var second = await a.Client.PostAsJsonAsync($"/api/Debate/{debate.Id}/vote", new { isPro = false }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Vote_ByNonMember_IsRejected()
    {
        var owner = await _api.RegisterAsync("owner");
        var outsider = await _api.RegisterAsync("outsider");
        var group = await _api.CreateGroupAsync(owner);
        var debate = await _api.CreateActiveDebateAsync(owner, group.Id);

        var response = await outsider.Client.PostAsJsonAsync($"/api/Debate/{debate.Id}/vote", new { isPro = true }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Debate_CreatedWithCurrentStartDate_IsActive_AndListedForGroup()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);

        var debate = await _api.CreateActiveDebateAsync(owner, group.Id, "Tea is better than coffee");

        Assert.Equal(DebateStatus.Active, debate.Status);
        var active = await owner.Client.GetFromJsonAsync<List<JsonElement>>($"/api/Debate/active?groupId={group.Id}", ApiDriver.Json);
        Assert.Contains(active!, d => d.GetProperty("id").GetInt32() == debate.Id);
    }

    // Formerly KnownBugTests.VotesEndpoint_DoesNotExposePasswordHashOrEmail (fixed in Phase 2).
    [Fact]
    public async Task VotesEndpoint_ReturnsVoterAndSide_WithoutPasswordHashOrEmail()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        var debate = await _api.CreateActiveDebateAsync(owner, group.Id);
        await _api.VoteAsync(owner, debate.Id, isPro: true);

        var body = await owner.Client.GetStringAsync($"/api/Debate/{debate.Id}/votes");

        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(owner.Email, body, StringComparison.OrdinalIgnoreCase);
        // The frontend reads userId and isPro (DebateRoomScreen "You voted: PRO").
        var vote = Assert.Single(JsonSerializer.Deserialize<List<JsonElement>>(body)!);
        Assert.Equal(owner.Id, vote.GetProperty("userId").GetString());
        Assert.True(vote.GetProperty("isPro").GetBoolean());
        Assert.Equal(owner.Username, vote.GetProperty("username").GetString());
    }

    private static async Task<bool> IsMyTurnAsync(TestUser user, int debateId)
    {
        var json = await user.Client.GetFromJsonAsync<JsonElement>($"/api/Turn/debate/{debateId}/is-my-turn", ApiDriver.Json);
        return json.GetProperty("isYourTurn").GetBoolean();
    }
}
