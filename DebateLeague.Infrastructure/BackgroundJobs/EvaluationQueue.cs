using System.Threading.Channels;
using DebateLeague.Application.Interfaces;

namespace DebateLeague.Infrastructure.BackgroundJobs;

/// <summary>
/// In-process wake-up signal for <see cref="DebateEvaluationWorker"/> (singleton).
/// The debate IDs themselves aren't needed: the worker always reads the durable queue
/// (debates in AwaitingEvaluation) from the database; this only cuts the wait short.
/// </summary>
public class EvaluationQueue : IEvaluationQueue
{
    private readonly Channel<int> _signals = Channel.CreateUnbounded<int>(
        new UnboundedChannelOptions { SingleReader = true });

    public void Enqueue(int debateId) => _signals.Writer.TryWrite(debateId);

    /// <summary>Waits until something is enqueued or <paramref name="timeout"/> passes, then drains all signals.</summary>
    public async Task WaitAsync(TimeSpan timeout, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout);
        try
        {
            await _signals.Reader.WaitToReadAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // poll interval elapsed
        }

        while (_signals.Reader.TryRead(out _)) { }
    }
}
