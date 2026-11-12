using System.Net;
using System.Net.Http.Json;
using DebateLeague.Application.DTOs.Turn;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>
/// Each test asserts the CORRECT behavior for a bug confirmed while running the app.
/// They are skipped by default (see <see cref="KnownBugFactAttribute"/>); run with
/// RUN_KNOWN_BUGS=1 to see them fail. When a bug is fixed, switch its test to [Fact]
/// (and move it to the test class for that area, as Phase 2 did with EvaluationPipelineTests).
/// </summary>
public class KnownBugTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public KnownBugTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    // ---------- Turn engine (Phase 3) ----------

    [KnownBugFact("AdvanceToNextTurnAsync dereferences TeamMember.Team without .Include, so POST /api/Turn/{id}/complete returns 500",
        "Phase 3")]
    public async Task CompleteTurn_ByCurrentTurnHolder_AdvancesToNextPlayer()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var turn = await pro.Client.GetFromJsonAsync<TurnReadDto>($"/api/Turn/debate/{debate.Id}/current", ApiDriver.Json);

        var response = await pro.Client.PostAsync($"/api/Turn/{turn!.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var next = await pro.Client.GetFromJsonAsync<TurnReadDto>($"/api/Turn/debate/{debate.Id}/current", ApiDriver.Json);
        Assert.Equal(con.Id, next!.UserId);
    }

    [KnownBugFact("Any authenticated user can complete or skip someone else's turn (no ownership check)", "Phase 3")]
    public async Task SkipTurn_ByAnotherPlayer_IsForbidden()
    {
        var (pro, con, debate) = await _api.SetUpTwoPlayerDebateAsync();
        var turn = await pro.Client.GetFromJsonAsync<TurnReadDto>($"/api/Turn/debate/{debate.Id}/current", ApiDriver.Json);

        var response = await con.Client.PostAsync($"/api/Turn/{turn!.Id}/skip", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ---------- Error handling and authorization (Phase 4) ----------

    [KnownBugFact("Service rule violations throw InvalidOperationException with no exception handler, so 'not your turn' becomes a 500",
        "Phase 4")]
    public async Task OutOfTurnArgument_Returns4xx_Not500()
    {
        var (_, con, debate) = await _api.SetUpTwoPlayerDebateAsync();

        var response = await _api.SubmitArgumentAsync(con, debate.Id, "Out of turn.", isPro: false);

        Assert.True(ApiDriver.IsClientError(response.StatusCode),
            $"expected 4xx, got {(int)response.StatusCode}: {ApiDriver.Truncate(await response.Content.ReadAsStringAsync())}");
    }

    [KnownBugFact("Any user can create a debate in a group they don't own", "Phase 4")]
    public async Task CreateDebate_InGroupTheUserDoesNotOwn_IsForbidden()
    {
        var owner = await _api.RegisterAsync("owner");
        var member = await _api.RegisterAsync("member");
        var group = await _api.CreateGroupAsync(owner, member);

        var response = await member.Client.PostAsJsonAsync("/api/Debate", new
        {
            topic = "Hijacked topic",
            startDate = DateTime.UtcNow,
            endDate = DateTime.UtcNow.AddHours(1),
            groupId = group.Id.ToString()
        }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [KnownBugFact("POST /api/Group/{id}/join lets anyone join any group, bypassing invitations", "Phase 3")]
    public async Task JoinGroup_WithoutInvitation_IsRejected()
    {
        var owner = await _api.RegisterAsync("owner");
        var outsider = await _api.RegisterAsync("outsider");
        var group = await _api.CreateGroupAsync(owner);

        var response = await outsider.Client.PostAsync($"/api/Group/{group.Id}/join", null);

        Assert.False(response.IsSuccessStatusCode, "joining without an invitation should be rejected");
        Assert.False(await _factory.QueryDbAsync(db =>
            db.GroupMembers.AnyAsync(m => m.GroupId == group.Id && m.UserId == outsider.Id)));
    }

    [KnownBugFact("Group member lists are readable without authentication", "Phase 4")]
    public async Task GroupMembers_RequiresAuthentication()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);

        var response = await _api.AnonymousClient().GetAsync($"/api/Group/{group.Id}/members");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [KnownBugFact("GET /api/Debate/{id}/votes returns Vote entities including User.PasswordHash and email", "Phase 4")]
    public async Task VotesEndpoint_DoesNotExposePasswordHashOrEmail()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        var debate = await _api.CreateActiveDebateAsync(owner, group.Id);
        await _api.VoteAsync(owner, debate.Id, isPro: true);

        var body = await owner.Client.GetStringAsync($"/api/Debate/{debate.Id}/votes");

        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(owner.Email, body, StringComparison.OrdinalIgnoreCase);
    }

    [KnownBugFact("UserCreateDto has no validation, so registering with empty username, email and password succeeds", "Phase 4")]
    public async Task Register_WithEmptyCredentials_Returns400()
    {
        var response = await _api.AnonymousClient().PostAsJsonAsync("/api/Auth/register",
            new { username = "", email = "", password = "" }, ApiDriver.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
