using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;

namespace EDAI.Core.Pipeline;

internal sealed class NullJournalEventBus : IJournalEventBus
{
    public static readonly NullJournalEventBus Instance = new();
    private NullJournalEventBus() { }

    public void Publish(string eventType, JsonNode eventData) { }
    public Task<JsonNode?> WhenNextAsync(string eventType, int timeoutMs, CancellationToken ct = default) => Task.FromResult<JsonNode?>(null);
    public Task<JsonNode?> WhenNextAnyAsync(string[] eventTypes, int timeoutMs, CancellationToken ct = default) => Task.FromResult<JsonNode?>(null);
}
