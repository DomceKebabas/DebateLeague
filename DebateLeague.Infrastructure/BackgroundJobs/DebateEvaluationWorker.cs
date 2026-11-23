using DebateLeague.Application.Interfaces;
using DebateLeague.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DebateLeague.Infrastructure.BackgroundJobs;

/// <summary>
/// The only thing that evaluates debates (decision D3). Each cycle it:
///   0. starts Upcoming debates whose start date has arrived,
///      and skips turns whose time ran out (the next player gets the turn),
///   1. moves expired Active debates to AwaitingEvaluation (or Closed if nobody argued),
///   2. evaluates every AwaitingEvaluation debate, each in its own DI scope.
/// It wakes on <see cref="EvaluationQueue"/> signals or every PollIntervalSeconds.
/// Safe even if two instances run: DebateEvaluationService claims each debate atomically.
/// </summary>
public class DebateEvaluationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EvaluationQueue _queue;
    private readonly TimeSpan _pollInterval;
    private readonly ILogger<DebateEvaluationWorker> _logger;

    /// <summary>A debate whose evaluation keeps failing is given up on after this many tries (until the app restarts).</summary>
    public const int MaxEvaluationAttempts = 5;
    private readonly Dictionary<int, int> _failures = new();

    public DebateEvaluationWorker(
        IServiceScopeFactory scopeFactory,
        EvaluationQueue queue,
        IOptions<EvaluationOptions> options,
        ILogger<DebateEvaluationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _queue = queue;
        _pollInterval = TimeSpan.FromSeconds(options.Value.PollIntervalSeconds);
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Debate evaluation worker started (poll every {Interval})", _pollInterval);

        await RunSafelyAsync(async ct =>
        {
            using var scope = _scopeFactory.CreateScope();
            var recovered = await scope.ServiceProvider.GetRequiredService<IDebateEvaluationService>()
                .RecoverInterruptedAsync(ct);
            if (recovered > 0)
                _logger.LogWarning("Re-queued {Count} debate(s) left in Evaluating by a previous run", recovered);
        }, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunSafelyAsync(RunCycleAsync, stoppingToken);
            await _queue.WaitAsync(_pollInterval, stoppingToken);
        }
    }

    private async Task RunCycleAsync(CancellationToken ct)
    {
        IReadOnlyList<int> queued;
        using (var scope = _scopeFactory.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IDebateService>().ActivateStartedDebatesAsync(ct);
            await scope.ServiceProvider.GetRequiredService<ITurnService>().SkipExpiredTurnsAsync(ct);
            var service = scope.ServiceProvider.GetRequiredService<IDebateEvaluationService>();
            await service.QueueExpiredDebatesAsync(ct);
            queued = await service.GetQueuedDebateIdsAsync(ct);
        }

        foreach (var debateId in queued)
        {
            ct.ThrowIfCancellationRequested();
            if (_failures.GetValueOrDefault(debateId) >= MaxEvaluationAttempts)
                continue;

            try
            {
                // A fresh scope (and DbContext) per debate keeps failures and tracking isolated.
                using var scope = _scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IDebateEvaluationService>()
                    .TryEvaluateAsync(debateId, ct);
                _failures.Remove(debateId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Already logged and re-queued by the service; retried next cycle, up to a limit.
                var failures = _failures[debateId] = _failures.GetValueOrDefault(debateId) + 1;
                if (failures >= MaxEvaluationAttempts)
                    _logger.LogError(ex, "Debate {DebateId} failed evaluation {Attempts} times; giving up until the app restarts", debateId, failures);
                else
                    _logger.LogWarning(ex, "Debate {DebateId} failed evaluation (attempt {Attempts}); will retry next cycle", debateId, failures);
            }
        }
    }

    private async Task RunSafelyAsync(Func<CancellationToken, Task> work, CancellationToken ct)
    {
        try
        {
            await work(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // shutting down
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Debate evaluation worker cycle failed");
        }
    }
}
