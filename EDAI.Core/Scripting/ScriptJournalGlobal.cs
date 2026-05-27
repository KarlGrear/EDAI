using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;
using EDAI.Core.Pipeline;

namespace EDAI.Core.Scripting;

/// <summary>
/// Script global exposed as <c>Journal</c> in process scripts.
/// Provides fire-and-confirm patterns: register a waiter BEFORE sending input,
/// then await the result after the key sequence fires.
/// Not available in condition scripts (WhenNext would block indefinitely).
/// Requires the Allow Game Input permission.
/// </summary>
public sealed class ScriptJournalGlobal
{
    private readonly bool _isConditionScript;
    private readonly bool _gameInputAllowed;
    private readonly IJournalEventBus _bus;

    /// <summary>Default instance used when no live event bus is wired (condition globals default).</summary>
    internal static ScriptJournalGlobal Disabled { get; } = new(NullJournalEventBus.Instance, isConditionScript: true, gameInputAllowed: false);

    public ScriptJournalGlobal(IJournalEventBus bus, bool isConditionScript, bool gameInputAllowed)
    {
        _bus               = bus;
        _isConditionScript = isConditionScript;
        _gameInputAllowed  = gameInputAllowed;
    }

    /// <summary>
    /// Returns a task that completes with the next journal event of <paramref name="eventType"/>,
    /// or null if <paramref name="timeoutMs"/> elapses first.
    /// Call this BEFORE sending the key input that triggers the event.
    /// </summary>
    public Task<JsonNode?> WhenNext(string eventType, int timeoutMs)
    {
        if (_isConditionScript)
            throw new InvalidOperationException(
                "Journal.WhenNext is not available in condition scripts.");
        if (!_gameInputAllowed)
            throw new InvalidOperationException(
                "Journal.WhenNext requires the 'Allow Game Input' permission (App Settings → Scripting).");

        return _bus.WhenNextAsync(eventType, timeoutMs);
    }

    /// <summary>
    /// Returns a task that completes with the first matching event from <paramref name="eventTypes"/>,
    /// or null on timeout.
    /// </summary>
    public Task<JsonNode?> WhenNextAny(string[] eventTypes, int timeoutMs)
    {
        if (_isConditionScript)
            throw new InvalidOperationException(
                "Journal.WhenNextAny is not available in condition scripts.");
        if (!_gameInputAllowed)
            throw new InvalidOperationException(
                "Journal.WhenNextAny requires the 'Allow Game Input' permission (App Settings → Scripting).");

        return _bus.WhenNextAnyAsync(eventTypes, timeoutMs);
    }
}
