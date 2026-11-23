using System.Net;
using System.Net.Http.Json;
using DebateLeague.Application.DTOs.Message;
using DebateLeague.Tests.IntegrationTests.Infrastructure;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>Phase 3: group chat is for members only, and a page of messages is the newest one.</summary>
public class MessageTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly ApiDriver _api;

    public MessageTests(DebateLeagueApiFactory factory) => _api = new ApiDriver(factory);

    private static Task<HttpResponseMessage> PostAsync(TestUser user, int groupId, string content) =>
        user.Client.PostAsJsonAsync("/api/Message", new { groupId, content }, ApiDriver.Json);

    [Fact]
    public async Task NonMember_CannotReadOrPostGroupMessages()
    {
        var owner = await _api.RegisterAsync("owner");
        var outsider = await _api.RegisterAsync("outsider");
        var group = await _api.CreateGroupAsync(owner);
        await PostAsync(owner, group.Id, "members only");

        var read = await outsider.Client.GetAsync($"/api/Message/group/{group.Id}");
        var post = await PostAsync(outsider, group.Id, "let me in");

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
        var asOwner = await owner.Client.GetFromJsonAsync<List<MessageReadDto>>($"/api/Message/group/{group.Id}", ApiDriver.Json);
        Assert.Single(asOwner!);
    }

    [Fact]
    public async Task NonMember_CannotReadASingleMessage()
    {
        var owner = await _api.RegisterAsync("owner");
        var outsider = await _api.RegisterAsync("outsider");
        var group = await _api.CreateGroupAsync(owner);
        var created = await (await PostAsync(owner, group.Id, "secret")).Content
            .ReadFromJsonAsync<MessageReadDto>(ApiDriver.Json);

        var response = await outsider.Client.GetAsync($"/api/Message/{created!.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ReadingAnUnknownGroup_Returns404()
    {
        var user = await _api.RegisterAsync("user");

        var response = await user.Client.GetAsync("/api/Message/group/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task FirstPage_IsTheNewestMessages_InChronologicalOrder()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        for (var i = 1; i <= 5; i++)
            await PostAsync(owner, group.Id, $"message {i}");

        var newest = await owner.Client.GetFromJsonAsync<List<MessageReadDto>>(
            $"/api/Message/group/{group.Id}?skip=0&take=2", ApiDriver.Json);
        var older = await owner.Client.GetFromJsonAsync<List<MessageReadDto>>(
            $"/api/Message/group/{group.Id}?skip=2&take=2", ApiDriver.Json);

        Assert.Equal(new[] { "message 4", "message 5" }, newest!.Select(m => m.Content));
        Assert.Equal(new[] { "message 2", "message 3" }, older!.Select(m => m.Content));
    }

    [Fact]
    public async Task PageSize_IsClamped()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        await PostAsync(owner, group.Id, "one");
        await PostAsync(owner, group.Id, "two");

        var page = await owner.Client.GetFromJsonAsync<List<MessageReadDto>>(
            $"/api/Message/group/{group.Id}?skip=-5&take=0", ApiDriver.Json);

        Assert.Single(page!);
        Assert.Equal("two", page![0].Content);
    }
}
