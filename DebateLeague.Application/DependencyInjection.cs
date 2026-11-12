using DebateLeague.Application.Interfaces;
using DebateLeague.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DebateLeague.Application;

public static class DependencyInjection
{
    /// <summary>Registers the application use-case services.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IInvitationService, InvitationService>();
        services.AddScoped<IDebateService, DebateService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<ITurnService, TurnService>();
        services.AddScoped<IArgumentService, ArgumentService>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<ILeaderboardService, LeaderboardService>();
        services.AddScoped<IAIService, AIService>();

        return services;
    }
}
