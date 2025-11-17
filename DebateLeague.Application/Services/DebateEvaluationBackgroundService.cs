using DebateLeague.Application.Data;
using DebateLeague.Application.Interfaces;
using DebateLeague.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DebateLeague.API.Services;

/// <summary>
/// Background service that automatically evaluates debates when time expires
/// Runs every 5 minutes to check for debates needing evaluation
/// </summary>
public class DebateEvaluationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DebateEvaluationBackgroundService> _logger;

    public DebateEvaluationBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<DebateEvaluationBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Debate Evaluation Background Service started");
        
        // Wait 1 minute before first check
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAndEvaluateDebatesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in debate evaluation background service");
            }

            // Check every 5 minutes
            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
        
        _logger.LogInformation("Debate Evaluation Background Service stopped");
    }

    private async Task CheckAndEvaluateDebatesAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DebateDbContext>();
        var aiService = scope.ServiceProvider.GetRequiredService<IAIService>();
        var leaderboardService = scope.ServiceProvider.GetRequiredService<ILeaderboardService>();

        var now = DateTime.UtcNow;
        
        // Find active debates past their end date
        var debatesToEvaluate = await context.DebateRounds
            .Where(d => d.Status == DebateStatus.Active && d.EndDate <= now)
            .ToListAsync();

        if (debatesToEvaluate.Any())
        {
            _logger.LogInformation($"Found {debatesToEvaluate.Count} debates to evaluate");
        }

        foreach (var debate in debatesToEvaluate)
        {
            try
            {
                _logger.LogInformation($"Auto-evaluating debate {debate.Id}: '{debate.Topic}'");
                
                // Check if there are any arguments
                var hasArguments = await context.Arguments
                    .AnyAsync(a => a.DebateRoundId == debate.Id && !a.IsAI);
                
                if (!hasArguments)
                {
                    _logger.LogWarning($"Debate {debate.Id} has no arguments, marking as closed");
                    debate.Status = DebateStatus.Closed;
                    await context.SaveChangesAsync();
                    continue;
                }
                
                // Update status to Evaluated
                debate.Status = DebateStatus.Evaluated;
                await context.SaveChangesAsync();
                
                // Perform AI evaluation
                var result = await aiService.EvaluateDebateAsync(debate.Id);
                
                if (result != null)
                {
                    _logger.LogInformation($"Debate {debate.Id} evaluated - PRO: {result.ProScore}, CON: {result.ConScore}");
                    
                    // Evaluate individuals
                    var individualEvaluations = await aiService.EvaluateIndividualsAsync(debate.Id);
                    _logger.LogInformation($"Evaluated {individualEvaluations.Count} participants");
                    
                    // Update leaderboard
                    await leaderboardService.UpdateUserStatsAfterDebateAsync(debate.Id);
                    
                    _logger.LogInformation($"Successfully completed evaluation for debate {debate.Id}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to evaluate debate {debate.Id}");
                
                // Revert status for retry
                try
                {
                    var debateToRevert = await context.DebateRounds.FindAsync(debate.Id);
                    if (debateToRevert != null)
                    {
                        debateToRevert.Status = DebateStatus.Active;
                        await context.SaveChangesAsync();
                    }
                }
                catch (Exception revertEx)
                {
                    _logger.LogError(revertEx, $"Failed to revert status for debate {debate.Id}");
                }
            }
        }
    }
}