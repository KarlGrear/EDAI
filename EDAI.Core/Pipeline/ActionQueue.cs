using System.Threading.Channels;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.Pipeline;

/// <summary>
/// Priority action queue. Four internal FIFO sub-queues (one per
/// <see cref="AnnouncementPriority"/> level) are drained highest-first.
///
/// When a new item arrives with priority P while a lower-priority action is executing:
///   • The executing action's CancellationToken is cancelled (unblocks TTS awaiters).
///   • The caller-supplied <c>onInterrupt</c> callback is invoked (e.g. stop TTS hardware).
///   • Pending sub-queues below P's interrupt threshold are cleared (see drain table below).
///
/// Drain table (what gets removed from pending queue on arrival of priority P):
///   Critical  — removes Medium + Low  (preserves pending High items)
///   High      — removes Low           (preserves pending Medium items)
///   Medium    — removes Low
///   Low       — removes nothing
/// </summary>
public sealed class ActionQueue : IActionQueue, IAsyncDisposable
{
    private readonly Queue<QueueItem>[] _queues = new Queue<QueueItem>[4];
    private readonly object _lock = new();

    // Wakeup channel: each enqueue writes one token; consumer reads one per iteration.
    // Extra tokens from drained items are harmless — the consumer just finds empty queues.
    private readonly Channel<bool> _wakeup = Channel.CreateUnbounded<bool>(
        new UnboundedChannelOptions { SingleReader = true, AllowSynchronousContinuations = false });

    // Currently-executing item tracking (guarded by _lock for writes; relaxed reads are fine)
    private AnnouncementPriority _activePriority;
    private CancellationTokenSource? _activeCts;
    private Action? _activeInterruptCallback;
    private bool _hasActive;

    private readonly ILogger<ActionQueue> _logger;
    private CancellationTokenSource? _shutdownCts;
    private Task _consumerTask = Task.CompletedTask;
    private bool _stopped;

    public ActionQueue(ILogger<ActionQueue> logger)
    {
        _logger = logger;
        for (int i = 0; i < 4; i++)
            _queues[i] = new Queue<QueueItem>();
    }

    /// <inheritdoc/>
    public void Enqueue(Func<CancellationToken, Task> action,
                        AnnouncementPriority priority,
                        Action? onInterrupt = null)
    {
        lock (_lock)
        {
            // Interrupt in-progress action if it is lower priority than the new item.
            if (_hasActive && (int)priority > (int)_activePriority)
            {
                _activeInterruptCallback?.Invoke();
                _activeCts?.Cancel();
            }

            DrainQueuesFor(priority);
            _queues[(int)priority].Enqueue(new QueueItem(action, onInterrupt));
        }

        _wakeup.Writer.TryWrite(true);
    }

    /// <inheritdoc/>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        _shutdownCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _consumerTask = ConsumeAsync(_shutdownCts.Token);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task StopAsync()
    {
        if (_stopped) return;
        _stopped = true;

        _wakeup.Writer.TryComplete();
        _shutdownCts?.Cancel();
        try
        {
            await _consumerTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }

        _shutdownCts?.Dispose();
    }

    private async Task ConsumeAsync(CancellationToken shutdownCt)
    {
        await foreach (var _ in _wakeup.Reader.ReadAllAsync(shutdownCt).ConfigureAwait(false))
        {
            QueueItem? item = null;
            AnnouncementPriority priority = default;

            lock (_lock)
            {
                // Pick from the highest non-empty sub-queue.
                for (int i = 3; i >= 0; i--)
                {
                    if (_queues[i].Count > 0)
                    {
                        item     = _queues[i].Dequeue();
                        priority = (AnnouncementPriority)i;
                        break;
                    }
                }
            }

            if (item is null) continue;

            using var actionCts = CancellationTokenSource.CreateLinkedTokenSource(shutdownCt);

            lock (_lock)
            {
                _activeCts             = actionCts;
                _activePriority        = priority;
                _activeInterruptCallback = item.OnInterrupt;
                _hasActive             = true;
            }

            try
            {
                await item.Action(actionCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (shutdownCt.IsCancellationRequested)
            {
                break; // application shutting down
            }
            catch (OperationCanceledException)
            {
                // Priority interrupt — a higher-priority item pre-empted this one.
                // Continue: the higher-priority item is already in the queue.
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Action queue: action failed, continuing");
            }
            finally
            {
                lock (_lock)
                {
                    _hasActive             = false;
                    _activeCts             = null;
                    _activeInterruptCallback = null;
                }
            }
        }
    }

    // Removes pending items from sub-queues that P's interrupt rules discard.
    // Must be called under _lock.
    private void DrainQueuesFor(AnnouncementPriority priority)
    {
        // Highest index that gets cleared (inclusive). -1 means nothing is cleared.
        int drainUpTo = priority switch
        {
            AnnouncementPriority.Critical => (int)AnnouncementPriority.Medium, // clear Low + Medium
            AnnouncementPriority.High     => (int)AnnouncementPriority.Low,    // clear Low
            AnnouncementPriority.Medium   => (int)AnnouncementPriority.Low,    // clear Low
            AnnouncementPriority.Low      => -1,
            _ => -1,
        };

        for (int i = 0; i <= drainUpTo; i++)
            _queues[i].Clear();
    }

    public ValueTask DisposeAsync() => new(StopAsync());

    private sealed record QueueItem(Func<CancellationToken, Task> Action, Action? OnInterrupt);
}
