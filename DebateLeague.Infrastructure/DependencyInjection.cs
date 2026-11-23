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

        // Persistence (PostgreSQL, decision A3). The connection string holds the database password, so
        // like the other secrets it comes from user-secrets (dev) or ConnectionStrings__Default (prod).
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "ConnectionStrings:Default is not configured. Start the database with 'docker compose up -d db' and set it with " +
                "'dotnet user-secrets set \"ConnectionStrings:Default\" \"Host=localhost;Port=5433;Database=debateleague;Username=debateleague;Password=debateleague_dev\"' " +
                "(or the ConnectionStrings__Default environment variable).");
        services.AddDbContext<DebateDbContext>(options => options.UseNpgsql(connectionString));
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
