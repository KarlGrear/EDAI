using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;

namespace EDAI.Core.Pipeline;

/// <summary>
/// Builds the user message sent to OpenAI by combining the config prompt with the
/// triggering event JSON (auto-injected as context) and a fixed schema instruction.
/// Additional context — aux journal files and selected session variables — is appended
/// based on per-config settings before the schema instruction.
/// <see cref="SystemPersona"/> is the fixed system prompt added by <see cref="IOpenAIService"/>.
/// </summary>
public sealed class PromptBuilder : IPromptBuilder
{
    public const string SystemPersona =
        "You are EDAI, the onboard computer AI of an Elite Dangerous commander. " +
        "You have access to ship telemetry, navigation data, and galactic knowledge. " +
        "Respond only with a valid JSON object. " +
        "Do not include explanation, markdown, or any text outside the JSON object.";

    private const string SchemaInstruction =
        "Respond with a JSON object containing exactly these fields:\n" +
        "{\"Display\":\"text to show in the UI\",\"Announcement\":\"text to speak aloud\"}\n" +
        "Leave a field as an empty string if that output is not applicable.";

    private static readonly JsonSerializerOptions _prettyJson = new() { WriteIndented = true };

    private readonly IJournalAuxFileReader _auxReader;
    private readonly ISessionService _sessionService;

    public PromptBuilder(IJournalAuxFileReader auxReader, ISessionService sessionService)
    {
        _auxReader      = auxReader;
        _sessionService = sessionService;
    }

    public string Build(PipelineContext context)
    {
        var sb  = new StringBuilder();
        var cfg = context.Config;

        if (!string.IsNullOrWhiteSpace(cfg.Prompt))
        {
            sb.AppendLine(cfg.Prompt);
            sb.AppendLine();
        }

        // Phase 7B: inject prior conversation turns for free-form voice queries
        if (cfg.ConversationHistory is { Count: > 0 })
        {
            sb.AppendLine("Prior conversation:");
            foreach (var turn in cfg.ConversationHistory)
            {
                var role = turn.Role == "assistant" ? "ARIA" : "Commander";
                sb.AppendLine($"{role}: {turn.Content}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("Journal event data:");
        sb.AppendLine(context.TriggeringEvent.RawJson);
        sb.AppendLine();

        AppendAuxFile(sb, cfg.AiIncludeStatus,       "status",      "Status.json");
        AppendAuxFile(sb, cfg.AiIncludeNavRoute,      "navroute",    "NavRoute.json");
        AppendAuxFile(sb, cfg.AiIncludeMarket,        "market",      "Market.json");
        AppendAuxFile(sb, cfg.AiIncludeOutfitting,    "outfitting",  "Outfitting.json");
        AppendAuxFile(sb, cfg.AiIncludeShipyard,      "shipyard",    "Shipyard.json");
        AppendAuxFile(sb, cfg.AiIncludeShipLocker,    "shipLocker",  "ShipLocker.json");
        AppendAuxFile(sb, cfg.AiIncludeModulesInfo,   "modulesinfo", "ModulesInfo.json");

        if (cfg.AiSessionKeys.Count > 0)
            AppendSessionKeys(sb, cfg.AiSessionKeys);

        sb.Append(SchemaInstruction);

        context.BuiltPrompt = sb.ToString().TrimEnd();
        return context.BuiltPrompt;
    }

    private void AppendAuxFile(StringBuilder sb, bool include, string identifier, string label)
    {
        if (!include) return;
        var json = _auxReader.Read(identifier);
        if (string.IsNullOrWhiteSpace(json)) return;
        sb.AppendLine($"{label}:");
        sb.AppendLine(json);
        sb.AppendLine();
    }

    private void AppendSessionKeys(StringBuilder sb, List<string> keys)
    {
        var sessionJson = _sessionService.ReadJson();
        if (string.IsNullOrWhiteSpace(sessionJson)) return;

        JsonObject? session;
        try { session = JsonNode.Parse(sessionJson)?.AsObject(); }
        catch { return; }
        if (session is null) return;

        var filtered = new JsonObject();
        foreach (var key in keys)
        {
            if (session.TryGetPropertyValue(key, out var val))
                filtered[key] = val?.DeepClone();
        }
        if (filtered.Count == 0) return;

        sb.AppendLine("Session variables:");
        sb.AppendLine(filtered.ToJsonString(_prettyJson));
        sb.AppendLine();
    }
}
