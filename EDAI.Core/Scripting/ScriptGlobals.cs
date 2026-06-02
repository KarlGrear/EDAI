using System.Text.Json.Nodes;
using EDAI.Core.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;

namespace EDAI.Core.Scripting;

/// <summary>
/// Host object injected into every script as top-level variables.
/// Condition scripts receive all globals except Result.
/// Process scripts receive all globals including Result, which they populate.
/// Aux-file globals are null when the game has not yet written the file.
/// Session is always read fresh from disk at the moment of access.
/// AppVars exposes the persistent script variable store (read-only).
/// Spansh / Edsm / Inara are available as qualified type names; add
/// <c>using static Spansh;</c> (etc.) for unqualified method calls.
/// </summary>
public sealed class ScriptGlobals
{
    private readonly ISessionService _sessionService;

    public ScriptGlobals(ISessionService sessionService)
    {
        _sessionService = sessionService;
    }

    public JsonNode? Trigger     { get; init; }
    public JsonNode? NavRoute    { get; init; }
    public JsonNode? Status      { get; init; }
    public JsonNode? Market      { get; init; }
    public JsonNode? Outfitting  { get; init; }
    public JsonNode? Shipyard    { get; init; }
    public JsonNode? ShipLocker  { get; init; }
    public JsonNode? ModulesInfo { get; init; }

    /// <summary>
    /// Always reads the current session.json from disk, so changes made by a
    /// concurrently running pipeline are visible immediately on each access.
    /// Returns null when session.json does not exist or is empty.
    /// </summary>
    public JsonNode? Session => ParseOrNull(_sessionService.ReadJson());

    /// <summary>Sets a session key. Pass null to remove the key.</summary>
    public void SetSession(string key, JsonNode? value) => _sessionService.Set(key, value);

    /// <summary>Removes a session key if present.</summary>
    public void DeleteSession(string key) => _sessionService.Delete(key);

    /// <summary>Clears all session values.</summary>
    public void ClearSession() => _sessionService.Clear();

    /// <summary>
    /// Phase 7C: read-only persistent script variables.
    /// Access as: AppVars["EDSM_API_KEY"]?.GetValue&lt;string&gt;()
    /// Returns null when the key doesn't exist or has no value.
    /// </summary>
    public IReadOnlyDictionary<string, string?> AppVars { get; init; } = new Dictionary<string, string?>();

    /// <summary>
    /// Chronological snapshot of recent journal events (oldest at index 0, newest at end).
    /// Capped at 500 entries (JournalEventStore.Capacity). Available in all scripts.
    /// </summary>
    public JsonArray EventHistory { get; init; } = new JsonArray();

    /// <summary>
    /// Phase 8: read-only access to the active Elite Dangerous keyboard bindings.
    /// Does not require Allow Game Input permission. Binds["LandingGearToggle"] returns null if unbound.
    /// </summary>
    public IBindsReader Binds { get; init; } = NullBindsReader.Instance;

    /// <summary>
    /// Phase 8: keyboard input global. Most methods require process-script context and Allow Game Input permission.
    /// Input.GetClipboard() is the only method available in condition scripts without a permission gate.
    /// </summary>
    public ScriptInputGlobal Input { get; init; } = ScriptInputGlobal.Disabled;

    /// <summary>
    /// Phase 8: journal event bus for fire-and-confirm patterns (Journal.WhenNext).
    /// Only available in process scripts. Requires Allow Game Input permission.
    /// </summary>
    public ScriptJournalGlobal Journal { get; init; } = ScriptJournalGlobal.Disabled;

    /// <summary>Populated by process scripts. Ignored by condition scripts.</summary>
    public ScriptResult Result { get; } = new();

    private static JsonNode? ParseOrNull(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonNode.Parse(json); } catch { return null; }
    }
}
