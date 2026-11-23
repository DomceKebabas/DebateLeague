using System.Security.Claims;
using DebateLeague.API.Hubs;
using DebateLeague.Domain.Entities;
using DebateLeague.Infrastructure.Persistence;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DebateLeague.Tests.ApplicationTests;

/// <summary>Phase 4: hub methods check group membership before joining a room or speaking in it.</summary>
public class DebateHubAuthorizationTests
{
    private static (DebateHub Hub, Mock<IGroupManager> Groups, Mock<IClientProxy> Proxy) CreateHub(string userId, int memberOfGroup)
    {
        var options = new DbContextOptionsBuilder<DebateDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new DebateDbContext(options);
        db.GroupMembers.Add(new GroupMember { UserId = "member", GroupId = memberOfGroup });
        db.SaveChanges();

        var proxy = new Mock<IClientProxy>();
        var clients = new Mock<IHubCallerClients>();
        clients.Setup(c => c.Group(It.IsAny<string>())).Returns(proxy.Object);
        clients.Setup(c => c.OthersInGroup(It.IsAny<string>())).Returns(proxy.Object);
        var groups = new Mock<IGroupManager>();
        var context = new Mock<HubCallerContext>();
        context.Setup(c => c.ConnectionId).Returns("conn-1");
        context.Setup(c => c.User).Returns(new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, userId)
        }, "test")));

        var hub = new DebateHub(db) { Context = context.Object, Groups = groups.Object, Clients = clients.Object };
        return (hub, groups, proxy);
    }

    [Fact]
    public async Task Member_CanJoinTheirGroup_AndSpeakInIt()
    {
        var (hub, groups, proxy) = CreateHub("member", memberOfGroup: 5);

        await hub.JoinGroup(5);
        await hub.SendMessageToGroup(5, "hello");

        groups.Verify(g => g.AddToGroupAsync("conn-1", "5", default), Times.Once);
        proxy.Verify(p => p.SendCoreAsync("ReceiveMessage", It.IsAny<object?[]>(), default), Times.Once);
    }

    [Fact]
    public async Task NonMember_CannotJoinSpeakOrType()
    {
        var (hub, groups, proxy) = CreateHub("outsider", memberOfGroup: 5);

        await Assert.ThrowsAsync<HubException>(() => hub.JoinGroup(5));
        await Assert.ThrowsAsync<HubException>(() => hub.SendMessageToGroup(5, "hello"));
        await Assert.ThrowsAsync<HubException>(() => hub.NotifyTyping(5, true));
        await Assert.ThrowsAsync<HubException>(() => hub.JoinDebate(999));

        groups.Verify(g => g.AddToGroupAsync(It.IsAny<string>(), It.IsAny<string>(), default), Times.Never);
        proxy.Verify(p => p.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), default), Times.Never);
    }

    [Fact]
    public async Task Member_CannotSendAnEmptyOrHugeMessage()
    {
        var (hub, _, _) = CreateHub("member", memberOfGroup: 5);

        await Assert.ThrowsAsync<HubException>(() => hub.SendMessageToGroup(5, "  "));
        await Assert.ThrowsAsync<HubException>(() => hub.SendMessageToGroup(5, new string('x', 1001)));
    }

    [Fact]
    public void TheClientCallableBroadcastMethods_AreGone()
    {
        var methods = typeof(DebateHub).GetMethods().Select(m => m.Name).ToHashSet();

        Assert.DoesNotContain("BroadcastDebateResults", methods);
        Assert.DoesNotContain("NotifyNewArgument", methods);
        Assert.DoesNotContain("NotifyNewVote", methods);
    }
}
