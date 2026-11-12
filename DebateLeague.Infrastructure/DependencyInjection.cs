using DebateLeague.Application.Interfaces;
using DebateLeague.Infrastructure.AI;
using DebateLeague.Infrastructure.Auth;
using DebateLeague.Infrastructure.Options;
using DebateLeague.Infrastructure.BackgroundJobs;
using DebateLeague.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DebateLeague.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers persistence, auth helpers, external services and background workers.
    /// Secrets are validated at startup (ValidateOnStart), so a misconfigured app fails fast.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Secrets (JWT:SigningKey, OpenAI:ApiKey) come from user-secrets (dev) or environment
        // variables (prod), never from appsettings.json.
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var aiEvaluationEnabled = configuration.GetValue<bool>("FeatureFlags:EnableAIEvaluation");
        services.AddOptions<OpenAIOptions>()
            .Bind(configuration.GetSection(OpenAIOptions.SectionName))
            .Validate(o => !aiEvaluationEnabled || !string.IsNullOrWhiteSpace(o.ApiKey),
                "OpenAI:ApiKey is required when FeatureFlags:EnableAIEvaluation is true. " +
                "Set it with 'dotnet user-secrets set \"OpenAI:ApiKey\" <value>' or the OpenAI__ApiKey environment variable.")
            .ValidateOnStart();

        // Persistence. The connection string becomes configurable in Phase 5 (PostgreSQL).
        services.AddDbContext<DebateDbContext>(options => options.UseSqlite("Data Source=debate.db"));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<DebateDbContext>());

        // Auth helpers
        services.AddScoped<ITokenService, TokenService>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

        // AI scoring: OpenAI when enabled, otherwise the offline deterministic mock.
        if (aiEvaluationEnabled)
            services.AddSingleton<IDebateScorer, OpenAIDebateScorer>();
        else
            services.AddSingleton<IDebateScorer, MockDebateScorer>();

        // Evaluation pipeline (decision D3): one worker, woken by the in-process queue.
        services.AddOptions<EvaluationOptions>()
            .Bind(configuration.GetSection(EvaluationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<EvaluationQueue>();
        services.AddSingleton<IEvaluationQueue>(sp => sp.GetRequiredService<EvaluationQueue>());
        services.AddHostedService<DebateEvaluationWorker>();

        return services;
    }
}
