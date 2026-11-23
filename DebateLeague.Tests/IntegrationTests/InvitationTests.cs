using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using DebateLeague.Application.DTOs.Invitation;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>Phase 3 (D7): joining a group only happens through an invitation the user accepts.</summary>
public class InvitationTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public InvitationTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    private Task<bool> IsMemberAsync(int groupId, TestUser user) =>
        _factory.QueryDbAsync(db => db.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == user.Id));

    private static Task<HttpResponseMessage> InviteAsync(TestUser owner, int groupId, TestUser invitee) =>
        owner.Client.PostAsJsonAsync("/api/Invitation/invite-user",
            new { groupId, username = invitee.Username }, ApiDriver.Json);

    // Formerly KnownBugTests.JoinGroup_WithoutInvitation_IsRejected (fixed in Phase 3: the endpoint is gone).
    [Fact]
    public async Task JoinGroup_WithoutInvitation_IsRejected()
    {
        var owner = await _api.RegisterAsync("owner");
        var outsider = await _api.RegisterAsync("outsider");
        var group = await _api.CreateGroupAsync(owner);

        var response = await outsider.Client.PostAsync($"/api/Group/{group.Id}/join", null);

        Assert.False(response.IsSuccessStatusCode, "joining without an invitation should be rejected");
        Assert.False(await IsMemberAsync(group.Id, outsider));
    }

    [Fact]
    public async Task InviteByUsername_CreatesAPendingInvitation_AndDoesNotAddTheUser()
    {
        var owner = await _api.RegisterAsync("owner");
        var invitee = await _api.RegisterAsync("invitee");
        var group = await _api.CreateGroupAsync(owner);

        var response = await InviteAsync(owner, group.Id, invitee);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(await IsMemberAsync(group.Id, invitee));
        var mine = await invitee.Client.GetFromJsonAsync<List<InvitationReadDto>>("/api/Invitation/mine", ApiDriver.Json);
        var pending = Assert.Single(mine!);
        Assert.Equal(group.Id, pending.GroupId);
    }

    [Fact]
    public async Task AcceptingTheInvitation_AddsTheUser_AndItIsNoLongerPending()
    {
        var owner = await _api.RegisterAsync("owner");
        var invitee = await _api.RegisterAsync("invitee");
        var group = await _api.CreateGroupAsync(owner);
        await InviteAsync(owner, group.Id, invitee);
        var code = (await invitee.Client.GetFromJsonAsync<List<InvitationReadDto>>("/api/Invitation/mine", ApiDriver.Json))![0].Code;

        var accept = await invitee.Client.PostAsync($"/api/Invitation/{code}/accept", null);

        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        Assert.True(await IsMemberAsync(group.Id, invitee));
        Assert.Empty((await invitee.Client.GetFromJsonAsync<List<InvitationReadDto>>("/api/Invitation/mine", ApiDriver.Json))!);
    }

    [Fact]
    public async Task InvitationForOneUser_CannotBeAcceptedByAnotherUser()
    {
        var owner = await _api.RegisterAsync("owner");
        var invitee = await _api.RegisterAsync("invitee");
        var thief = await _api.RegisterAsync("thief");
        var group = await _api.CreateGroupAsync(owner);
        await InviteAsync(owner, group.Id, invitee);
        var code = (await invitee.Client.GetFromJsonAsync<List<InvitationReadDto>>("/api/Invitation/mine", ApiDriver.Json))![0].Code;

        var response = await thief.Client.PostAsync($"/api/Invitation/{code}/accept", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await IsMemberAsync(group.Id, thief));
    }

    [Fact]
    public async Task InvitingTheSameUserTwice_KeepsOnePendingInvitation()
    {
        var owner = await _api.RegisterAsync("owner");
        var invitee = await _api.RegisterAsync("invitee");
        var group = await _api.CreateGroupAsync(owner);

        await InviteAsync(owner, group.Id, invitee);
        await InviteAsync(owner, group.Id, invitee);

        Assert.Single((await invitee.Client.GetFromJsonAsync<List<InvitationReadDto>>("/api/Invitation/mine", ApiDriver.Json))!);
    }

    [Fact]
    public async Task OnlyTheOwner_CanInviteByUsername()
    {
        var owner = await _api.RegisterAsync("owner");
        var member = await _api.RegisterAsync("member");
        var invitee = await _api.RegisterAsync("invitee");
        var group = await _api.CreateGroupAsync(owner, member);

        var response = await InviteAsync(member, group.Id, invitee);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await invitee.Client.GetFromJsonAsync<List<InvitationReadDto>>("/api/Invitation/mine", ApiDriver.Json))!);
    }

    [Fact]
    public async Task ListingAGroupsInvitations_IsOwnerOnly()
    {
        var owner = await _api.RegisterAsync("owner");
        var member = await _api.RegisterAsync("member");
        var group = await _api.CreateGroupAsync(owner, member);
        await owner.Client.PostAsJsonAsync("/api/Invitation", new { groupId = group.Id }, ApiDriver.Json);

        var asMember = await member.Client.GetAsync($"/api/Invitation/group/{group.Id}");
        var asOwner = await owner.Client.GetAsync($"/api/Invitation/group/{group.Id}");
        var unknown = await owner.Client.GetAsync("/api/Invitation/group/999999");

        Assert.Equal(HttpStatusCode.Forbidden, asMember.StatusCode);
        Assert.Equal(HttpStatusCode.OK, asOwner.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task ShareableCode_IsTwelveUppercaseAlphanumerics_AndWorksOnce()
    {
        var owner = await _api.RegisterAsync("owner");
        var first = await _api.RegisterAsync("first");
        var second = await _api.RegisterAsync("second");
        var group = await _api.CreateGroupAsync(owner);
        var created = await owner.Client.PostAsJsonAsync("/api/Invitation", new { groupId = group.Id }, ApiDriver.Json);
        var code = (await created.Content.ReadFromJsonAsync<InvitationReadDto>(ApiDriver.Json))!.Code;

        Assert.Matches(new Regex("^[A-Z0-9]{12}$"), code);
        Assert.Equal(HttpStatusCode.OK, (await first.Client.PostAsync($"/api/Invitation/{code}/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await second.Client.PostAsync($"/api/Invitation/{code}/accept", null)).StatusCode);
        Assert.False(await IsMemberAsync(group.Id, second));
    }
}
