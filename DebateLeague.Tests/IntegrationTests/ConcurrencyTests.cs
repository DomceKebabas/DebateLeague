using DebateLeague.Domain.Enums;
using DebateLeague.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using DebateLeague.Infrastructure.Persistence;

namespace DebateLeague.Tests.IntegrationTests;

/// <summary>Phase 5: rows that several requests change get an optimistic concurrency token (PostgreSQL xmin).</summary>
public class ConcurrencyTests : IClassFixture<DebateLeagueApiFactory>
{
    private readonly DebateLeagueApiFactory _factory;
    private readonly ApiDriver _api;

    public ConcurrencyTests(DebateLeagueApiFactory factory)
    {
        _factory = factory;
        _api = new ApiDriver(factory);
    }

    [Fact]
    public async Task TwoStaleWriters_OfTheSameDebate_CannotBothWin()
    {
        var owner = await _api.RegisterAsync("owner");
        var group = await _api.CreateGroupAsync(owner);
        var debate = await _api.CreateActiveDebateAsync(owner, group.Id);

        using var scopeA = _factory.Services.CreateScope();
        using var scopeB = _factory.Services.CreateScope();
        var a = scopeA.ServiceProvider.GetRequiredService<DebateLeague.Infrastructure.Persistence.DebateDbContext>();
        var b = scopeB.ServiceProvider.GetRequiredService<DebateLeague.Infrastructure.Persistence.DebateDbContext>();
        var first = await a.DebateRounds.SingleAsync(d => d.Id == debate.Id);
        var second = await b.DebateRounds.SingleAsync(d => d.Id == debate.Id);

        first.MarkAwaitingEvaluation();
        await a.SaveChangesAsync();

        second.Close(); // based on the old row version
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
        Assert.Equal(DebateStatus.AwaitingEvaluation, (await _api.GetDebateAsync(owner, debate.Id)).Status);
    }

    [Fact]
    public async Task ConcurrencyConflict_IsReportedAs409()
    {
        var handler = new DebateLeague.API.Errors.ApiExceptionHandler(
            new Microsoft.Extensions.Hosting.Internal.HostingEnvironment(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<DebateLeague.API.Errors.ApiExceptionHandler>.Instance);
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(context, new DbUpdateConcurrencyException("stale"), default);

        Assert.True(handled);
        Assert.Equal(409, context.Response.StatusCode);
    }
}
