using EDAI.Core.Models;
using EDAI.Core.Pipeline;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EDAI.Tests.Pipeline;

public sealed class ActionQueueTests : IAsyncDisposable
{
    private readonly ActionQueue _queue = new(NullLogger<ActionQueue>.Instance);

    public async ValueTask DisposeAsync() => await _queue.DisposeAsync();

    // ── Priority ordering ─────────────────────────────────────────────────────

    [Fact]
    public async Task Higher_priority_items_execute_before_lower_priority_items()
    {
        var order = new List<string>();
        var gate = new SemaphoreSlim(0); // hold consumer until all items are enqueued

        await _queue.StartAsync();

        // Enqueue a Low item that pauses until the gate is released
        _queue.Enqueue(async ct =>
        {
            await gate.WaitAsync(ct);
            lock (order) order.Add("Low");
        }, AnnouncementPriority.Low);

        // Give the consumer a moment to pick up the Low item before continuing
        await Task.Delay(50);

        // Enqueue Medium and High while Low is "executing" (paused at gate)
        _queue.Enqueue(_ => { lock (order) order.Add("Medium"); return Task.CompletedTask; }, AnnouncementPriority.Medium);
        _queue.Enqueue(_ => { lock (order) order.Add("High");   return Task.CompletedTask; }, AnnouncementPriority.High);

        gate.Release(); // let Low finish

        await _queue.StopAsync();

        // Low finishes first (already executing), then High, then Medium
        Assert.Equal(["Low", "High", "Medium"], order);
    }

    // ── Drain rules ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Critical_drains_Medium_and_Low_but_preserves_High()
    {
        var executed = new List<string>();
        var blocker = new TaskCompletionSource<bool>();

        await _queue.StartAsync();

        // Occupy the consumer with a long-running Low item
        _queue.Enqueue(async _ =>
        {
            await blocker.Task;
            lock (executed) executed.Add("Blocker");
        }, AnnouncementPriority.Low);

        await Task.Delay(50); // let consumer pick up the blocker

        // Queue items at various priorities that should be pending
        _queue.Enqueue(_ => { lock (executed) executed.Add("Low-pending");    return Task.CompletedTask; }, AnnouncementPriority.Low);
        _queue.Enqueue(_ => { lock (executed) executed.Add("Medium-pending"); return Task.CompletedTask; }, AnnouncementPriority.Medium);
        _queue.Enqueue(_ => { lock (executed) executed.Add("High-pending");   return Task.CompletedTask; }, AnnouncementPriority.High);

        // Critical arrives — should interrupt blocker, drain Low + Medium, preserve High
        _queue.Enqueue(_ => { lock (executed) executed.Add("Critical"); return Task.CompletedTask; }, AnnouncementPriority.Critical);

        // Unblock the blocker (it will complete after being interrupted)
        blocker.TrySetResult(true);

        await _queue.StopAsync();

        // Low-pending and Medium-pending are drained; High-pending and Critical execute
        Assert.Contains("High-pending", executed);
        Assert.Contains("Critical", executed);
        Assert.DoesNotContain("Low-pending", executed);
        Assert.DoesNotContain("Medium-pending", executed);
    }

    [Fact]
    public async Task High_drains_Low_but_preserves_Medium()
    {
        var executed = new List<string>();
        var blocker = new TaskCompletionSource<bool>();

        await _queue.StartAsync();

        _queue.Enqueue(async _ =>
        {
            await blocker.Task;
            lock (executed) executed.Add("Blocker");
        }, AnnouncementPriority.Low);

        await Task.Delay(50);

        _queue.Enqueue(_ => { lock (executed) executed.Add("Low-pending");    return Task.CompletedTask; }, AnnouncementPriority.Low);
        _queue.Enqueue(_ => { lock (executed) executed.Add("Medium-pending"); return Task.CompletedTask; }, AnnouncementPriority.Medium);

        // High arrives — drains Low, preserves Medium
        _queue.Enqueue(_ => { lock (executed) executed.Add("High"); return Task.CompletedTask; }, AnnouncementPriority.High);

        blocker.TrySetResult(true);

        await _queue.StopAsync();

        Assert.Contains("Medium-pending", executed);
        Assert.Contains("High", executed);
        Assert.DoesNotContain("Low-pending", executed);
    }

    [Fact]
    public async Task Medium_drains_Low()
    {
        var executed = new List<string>();
        var blocker = new TaskCompletionSource<bool>();

        await _queue.StartAsync();

        _queue.Enqueue(async _ =>
        {
            await blocker.Task;
            lock (executed) executed.Add("Blocker");
        }, AnnouncementPriority.Low);

        await Task.Delay(50);

        _queue.Enqueue(_ => { lock (executed) executed.Add("Low-pending"); return Task.CompletedTask; }, AnnouncementPriority.Low);

        // Medium arrives — drains Low
        _queue.Enqueue(_ => { lock (executed) executed.Add("Medium"); return Task.CompletedTask; }, AnnouncementPriority.Medium);

        blocker.TrySetResult(true);

        await _queue.StopAsync();

        Assert.Contains("Medium", executed);
        Assert.DoesNotContain("Low-pending", executed);
    }

    [Fact]
    public async Task Low_does_not_drain_anything()
    {
        var executed = new List<string>();
        var blocker = new TaskCompletionSource<bool>();

        await _queue.StartAsync();

        _queue.Enqueue(async _ =>
        {
            await blocker.Task;
            lock (executed) executed.Add("Blocker");
        }, AnnouncementPriority.Low);

        await Task.Delay(50);

        _queue.Enqueue(_ => { lock (executed) executed.Add("Low-pending"); return Task.CompletedTask; }, AnnouncementPriority.Low);
        _queue.Enqueue(_ => { lock (executed) executed.Add("Low-pending-2"); return Task.CompletedTask; }, AnnouncementPriority.Low);

        blocker.TrySetResult(true);

        await _queue.StopAsync();

        // All Low items execute in FIFO order
        Assert.Contains("Low-pending",   executed);
        Assert.Contains("Low-pending-2", executed);
    }

    // ── Interrupt (in-progress cancellation) ─────────────────────────────────

    [Fact]
    public async Task High_interrupts_Low_in_progress_and_calls_onInterrupt()
    {
        bool interruptCalled = false;
        var  lowStarted      = new SemaphoreSlim(0);
        var  lowCompleted    = new TaskCompletionSource<bool>();

        await _queue.StartAsync();

        // Low item that blocks until its CancellationToken fires
        _queue.Enqueue(async ct =>
        {
            lowStarted.Release();
            try { await Task.Delay(Timeout.Infinite, ct); }
            catch (OperationCanceledException) { lowCompleted.TrySetResult(true); throw; }
        }, AnnouncementPriority.Low, onInterrupt: () => interruptCalled = true);

        await lowStarted.WaitAsync(TimeSpan.FromSeconds(2));

        // High item pre-empts
        _queue.Enqueue(_ => Task.CompletedTask, AnnouncementPriority.High);

        // Low item must be cancelled
        var cancelled = await Task.WhenAny(lowCompleted.Task, Task.Delay(2000)) == lowCompleted.Task;
        Assert.True(cancelled, "Low item should have been cancelled by High arrival");
        Assert.True(interruptCalled, "onInterrupt callback should be invoked");

        await _queue.StopAsync();
    }

    [Fact]
    public async Task Low_does_not_interrupt_High_in_progress()
    {
        bool interrupted = false;
        var  highRunning = new SemaphoreSlim(0);
        var  highDone    = new TaskCompletionSource<bool>();

        await _queue.StartAsync();

        _queue.Enqueue(async ct =>
        {
            highRunning.Release();
            await Task.Delay(200, ct); // completes normally
            highDone.TrySetResult(true);
        }, AnnouncementPriority.High, onInterrupt: () => interrupted = true);

        await highRunning.WaitAsync(TimeSpan.FromSeconds(2));

        // Low arrives while High is executing — should not interrupt
        _queue.Enqueue(_ => Task.CompletedTask, AnnouncementPriority.Low);

        await Task.WhenAny(highDone.Task, Task.Delay(2000));

        Assert.False(interrupted, "Low should not interrupt High");
        Assert.True(highDone.Task.IsCompletedSuccessfully, "High should complete normally");

        await _queue.StopAsync();
    }

    // ── Shutdown ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task StopAsync_is_idempotent()
    {
        await _queue.StartAsync();
        await _queue.StopAsync();
        await _queue.StopAsync(); // should not throw
    }

    [Fact]
    public async Task Actions_execute_sequentially_within_same_priority()
    {
        var order = new List<int>();
        await _queue.StartAsync();

        for (int i = 0; i < 5; i++)
        {
            var captured = i;
            _queue.Enqueue(_ => { lock (order) order.Add(captured); return Task.CompletedTask; }, AnnouncementPriority.Medium);
        }

        await _queue.StopAsync();

        Assert.Equal([0, 1, 2, 3, 4], order);
    }
}
