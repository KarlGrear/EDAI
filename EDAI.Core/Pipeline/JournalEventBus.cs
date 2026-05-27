using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;

namespace EDAI.Core.Pipeline;

/// <summary>
/// Singleton event bus that allows process scripts to await journal events via Journal.WhenNext.
/// PipelineOrchestrator calls Publish for every parsed event before routing to config pipelines.
/// Supports multiple concurrent listeners per event type; each registration is one-shot.
/// </summary>
public sealed class JournalEventBus : IJournalEventBus
{
    // eventType (case-insensitive) → id → TCS
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, TaskCompletionSource<JsonNode?>>> _waiters
        = new(StringComparer.OrdinalIgnoreCase);

    public void Publish(string eventType, JsonNode eventData)
    {
        if (!_waiters.TryGetValue(eventType, out var slots)) return;

        foreach (var (id, tcs) in slots)
        {
            if (slots.TryRemove(id, out _))
                tcs.TrySetResult(eventData);
        }
    }

    public async Task<JsonNode?> WhenNextAsync(string eventType, int timeoutMs, CancellationToken ct = default)
    {
        var id   = Guid.NewGuid();
        var tcs  = new TaskCompletionSource<JsonNode?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var slots = _waiters.GetOrAdd(eventType, _ => new ConcurrentDictionary<Guid, TaskCompletionSource<JsonNode?>>());
        slots[id] = tcs;

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linkedCts.CancelAfter(timeoutMs);

        await using var reg = linkedCts.Token.Register(() =>
        {
            slots.TryRemove(id, out _);
            tcs.TrySetResult(null);
        });

        return await tcs.Task.ConfigureAwait(false);
    }

    public async Task<JsonNode?> WhenNextAnyAsync(string[] eventTypes, int timeoutMs, CancellationToken ct = default)
    {
        var id     = Guid.NewGuid();
        var shared = new TaskCompletionSource<JsonNode?>(TaskCreationOptions.RunContinuationsAsynchronously);

        foreach (var eventType in eventTypes)
        {
            var slots = _waiters.GetOrAdd(eventType, _ => new ConcurrentDictionary<Guid, TaskCompletionSource<JsonNode?>>());
            slots[id] = shared;
        }

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linkedCts.CancelAfter(timeoutMs);

        await using var reg = linkedCts.Token.Register(() =>
        {
            Cleanup();
            shared.TrySetResult(null);
        });

        try
        {
            return await shared.Task.ConfigureAwait(false);
        }
        finally
        {
            Cleanup();
        }

        void Cleanup()
        {
            foreach (var eventType in eventTypes)
            {
                if (_waiters.TryGetValue(eventType, out var slots))
                    slots.TryRemove(id, out _);
            }
        }
    }
}
