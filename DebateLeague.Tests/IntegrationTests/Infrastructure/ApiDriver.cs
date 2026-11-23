using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DebateLeague.Application.DTOs.Argument;
using DebateLeague.Application.DTOs.DebateRound;
using DebateLeague.Application.DTOs.Group;
using DebateLeague.Application.DTOs.Invitation;
using DebateLeague.Application.DTOs.Team;
using DebateLeague.Application.DTOs.Turn;
using DebateLeague.Application.DTOs.User;
using DebateLeague.Domain.Enums;

namespace DebateLeague.Tests.IntegrationTests.Infrastructure;

public record AuthResponse(UserReadDto User, string Token);

/// <summary>A registered user plus an HttpClient authenticated as that user.</summary>
public record TestUser(string Id, string Username, string Email, string Password, HttpClient Client);

/// <summary>
/// Thin typed wrapper over the HTTP API, mirroring how the React frontend calls it.
/// Uses the same JSON conventions as the API: camelCase and enums as strings.
/// </summary>
public class ApiDriver
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly DebateLeagueApiFactory _factory;

    public ApiDriver(DebateLeagueApiFactory factory) => _factory = factory;

    public HttpClient AnonymousClient() => _factory.CreateClient();

    /// <summary>Prefix + 12 random hex chars, so tests sharing one database never collide.</summary>
    public static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N")[..12];

    public async Task<TestUser> RegisterAsync(string prefix = "user")
    {
        var username = Unique(prefix);
        var email = $"{username}@example.test";
        const string password = "Correct-Horse-1";

        var response = await AnonymousClient().PostAsJsonAsync("/api/Auth/register",
            new { username, email, password }, Json);
        await EnsureSuccessAsync(response, "register");
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return new TestUser(auth.User.Id, username, email, password, client);
    }

    public async Task<GroupReadDto> CreateGroupAsync(TestUser owner, params TestUser[] members)
    {
        var response = await owner.Client.PostAsJsonAsync("/api/Group", new { name = Unique("group") }, Json);
        await EnsureSuccessAsync(response, "create group");
        var group = (await response.Content.ReadFromJsonAsync<GroupReadDto>(Json))!;

        foreach (var member in members)
        {
            var invite = await owner.Client.PostAsJsonAsync("/api/Invitation/invite-user",
                new { groupId = group.Id, username = member.Username }, Json);
            await EnsureSuccessAsync(invite, $"invite {member.Username}");

            // Invite-by-username creates a pending invitation (D7); the member accepts it.
            var mine = await member.Client.GetFromJsonAsync<List<InvitationReadDto>>("/api/Invitation/mine", Json);
            var pending = mine!.Single(i => i.GroupId == group.Id);
            var accept = await member.Client.PostAsync($"/api/Invitation/{pending.Code}/accept", null);
            await EnsureSuccessAsync(accept, $"{member.Username} accepts the invitation");
        }

        return group;
    }

    public async Task<DebateRoundReadDto> CreateActiveDebateAsync(TestUser owner, int groupId, string topic = "Cats are better than dogs")
    {
        var now = DateTime.UtcNow;
        var response = await owner.Client.PostAsJsonAsync("/api/Debate", new
        {
            topic,
            startDate = now,
            endDate = now.AddHours(1),
            groupId = groupId.ToString()
        }, Json);
        await EnsureSuccessAsync(response, "create debate");
        return (await response.Content.ReadFromJsonAsync<DebateRoundReadDto>(Json))!;
    }

    public async Task VoteAsync(TestUser user, int debateId, bool isPro)
    {
        var response = await user.Client.PostAsJsonAsync($"/api/Debate/{debateId}/vote", new { isPro }, Json);
        await EnsureSuccessAsync(response, $"vote by {user.Username}");
    }

    public async Task<List<TeamReadDto>> CreateTeamsAsync(TestUser user, int debateId)
    {
        var response = await user.Client.PostAsync($"/api/Team/debate/{debateId}/create-teams", null);
        await EnsureSuccessAsync(response, "create teams");
        return (await response.Content.ReadFromJsonAsync<List<TeamReadDto>>(Json))!;
    }

    public async Task<TurnReadDto> InitializeTurnsAsync(TestUser user, int debateId)
    {
        var response = await user.Client.PostAsync($"/api/Turn/debate/{debateId}/initialize", null);
        await EnsureSuccessAsync(response, "initialize turns");
        return (await response.Content.ReadFromJsonAsync<TurnReadDto>(Json))!;
    }

    public Task<HttpResponseMessage> SubmitArgumentAsync(TestUser user, int debateId, string content, bool isPro) =>
        user.Client.PostAsJsonAsync("/api/Argument", new { debateRoundId = debateId, content, isPro }, Json);

    public async Task<ArgumentReadDto> SubmitArgumentOkAsync(TestUser user, int debateId, string content, bool isPro)
    {
        var response = await SubmitArgumentAsync(user, debateId, content, isPro);
        await EnsureSuccessAsync(response, $"argument by {user.Username}");
        return (await response.Content.ReadFromJsonAsync<ArgumentReadDto>(Json))!;
    }

    public async Task<DebateRoundReadDto> GetDebateAsync(TestUser user, int debateId) =>
        (await user.Client.GetFromJsonAsync<DebateRoundReadDto>($"/api/Debate/{debateId}", Json))!;

    /// <summary>
    /// Evaluation runs in a fire-and-forget Task.Run after the last argument, so poll for it.
    /// </summary>
    public async Task<DebateRoundReadDto> WaitForStatusAsync(TestUser user, int debateId, DebateStatus status,
        TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        DebateRoundReadDto debate;
        do
        {
            debate = await GetDebateAsync(user, debateId);
            if (debate.Status == status) return debate;
            await Task.Delay(100);
        } while (DateTime.UtcNow < deadline);

        throw new TimeoutException($"Debate {debateId} did not reach {status} (last status: {debate.Status}).");
    }

    /// <summary>
    /// Sets up a debate with one PRO player (the group owner) and one CON player, with teams
    /// created and the first turn initialized. This is the standard two-player scenario.
    /// </summary>
    public async Task<(TestUser Pro, TestUser Con, DebateRoundReadDto Debate)> SetUpTwoPlayerDebateAsync()
    {
        var pro = await RegisterAsync("pro");
        var con = await RegisterAsync("con");
        var group = await CreateGroupAsync(pro, con);
        var debate = await CreateActiveDebateAsync(pro, group.Id);
        await VoteAsync(pro, debate.Id, isPro: true);
        await VoteAsync(con, debate.Id, isPro: false);
        await CreateTeamsAsync(pro, debate.Id);
        await InitializeTurnsAsync(pro, debate.Id);
        return (pro, con, debate);
    }

    /// <summary>Plays the two-player debate to the end: PRO then CON submit an argument.</summary>
    public async Task<(TestUser Pro, TestUser Con, DebateRoundReadDto Debate)> PlayTwoPlayerDebateAsync()
    {
        var (pro, con, debate) = await SetUpTwoPlayerDebateAsync();
        await SubmitArgumentOkAsync(pro, debate.Id, "Cats are independent, clean and quiet.", isPro: true);
        await SubmitArgumentOkAsync(con, debate.Id, "Dogs are loyal, protective and fun.", isPro: false);
        return (pro, con, debate);
    }

    public static async Task EnsureSuccessAsync(HttpResponseMessage response, string step)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync();
        throw new HttpRequestException(
            $"Step '{step}' failed with {(int)response.StatusCode} {response.StatusCode}: {Truncate(body)}",
            null, response.StatusCode);
    }

    public static string Truncate(string s, int max = 400) => s.Length <= max ? s : s[..max] + "…";

    public static bool IsClientError(HttpStatusCode code) => (int)code is >= 400 and < 500;
}
