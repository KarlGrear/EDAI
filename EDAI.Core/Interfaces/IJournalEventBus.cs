using System.Text.Json.Nodes;

namespace EDAI.Core.Interfaces;

/// <summary>
/// One-shot event subscription registry used by Journal.WhenNext in process scripts.
/// PipelineOrchestrator publishes every parsed journal event here before routing to configs.
/// </summary>
public interface IJournalEventBus
{
    /// <summary>Completes any tasks waiting for this event type.</summary>
    void Publish(string eventType, JsonNode eventData);

    /// <summary>Returns a task that completes with the next occurrence of <paramref name="eventType"/>, or null on timeout.</summary>
    Task<JsonNode?> WhenNextAsync(string eventType, int timeoutMs, CancellationToken ct = default);

    /// <summary>Returns a task that completes with the first of any of the specified event types, or null on timeout.</summary>
    Task<JsonNode?> WhenNextAnyAsync(string[] eventTypes, int timeoutMs, CancellationToken ct = default);
}
