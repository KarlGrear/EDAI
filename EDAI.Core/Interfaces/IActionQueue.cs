using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

/// <summary>
/// Priority action queue for pipeline action-phase work (display, TTS, logging).
///
/// Items are processed highest-priority-first; within the same priority, FIFO.
/// When a higher-priority item arrives it:
///   1. Cancels the currently-executing action if it is a lower priority.
///   2. Drains pending items from sub-queues below the interrupt threshold:
///        Critical  — drains Medium + Low  (preserves High)
///        High      — drains Low           (preserves Medium)
///        Medium    — drains Low
///        Low       — drains nothing
/// </summary>
public interface IActionQueue
{
    /// <summary>
    /// Adds an action at the given priority. Thread-safe; returns immediately.
    /// <paramref name="onInterrupt"/> is called (synchronously, under the queue lock)
    /// when a higher-priority item later pre-empts the currently-executing action —
    /// use it to stop in-progress TTS hardware.
    /// </summary>
    void Enqueue(Func<CancellationToken, Task> action,
                 AnnouncementPriority priority,
                 Action? onInterrupt = null);

    /// <summary>Starts the consumer loop. Must be called once at application startup.</summary>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Signals the queue to stop accepting new items, drains remaining items,
    /// and waits for the active action to complete. Safe to call multiple times.
    /// </summary>
    Task StopAsync();
}
