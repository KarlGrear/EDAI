using System.Net.Http;
using System.Text.Json.Nodes;

namespace EDAI.Core.Globals;

/// <summary>
/// Script global providing read-only access to Inara API.
/// The caller constructs only the events array; this class handles the envelope and auth.
/// App name, API key, and commander name are sourced from AppVars at call time.
/// All methods return JsonNode? — null on any error.
/// Requires Network Access permission.
/// </summary>
public static class Inara
{
    private static readonly HttpClient _http = CreateClient();
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);

    private const string Endpoint = "https://inara.cz/inara-api.php";
    private const string AppName    = "EDAI";
    private const string AppVersion = "1.0";

    /// <summary>
    /// Posts an events array to the Inara API.
    /// <paramref name="appVars"/> should be the AppVars global from the script context.
    /// Supported events: getCommanderProfile, getCommanderSquadron, getCommanderFleetCarrier,
    /// getCommunityGoals, getStationMarket, getStationShipyard, getStationOutfitting, getSystems.
    /// </summary>
    public static JsonNode? Post(JsonArray events, JsonNode? appVars = null)
    {
        if (events.Count == 0) return null;
        try
        {
            var apiKey         = appVars?["INARA_API_KEY"]?.GetValue<string>() ?? string.Empty;
            var commanderName  = appVars?["EDSM_COMMANDER_NAME"]?.GetValue<string>() ?? string.Empty;

            var envelope = new JsonObject
            {
                ["header"] = new JsonObject
                {
                    ["appName"]          = AppName,
                    ["appVersion"]       = AppVersion,
                    ["APIkey"]           = apiKey,
                    ["commanderName"]    = commanderName,
                    ["isDeveloped"]      = false,
                },
                ["events"] = events,
            };

            using var cts = new CancellationTokenSource(Timeout);
            var content = new StringContent(envelope.ToJsonString(), System.Text.Encoding.UTF8, "application/json");
            var resp = _http.PostAsync(Endpoint, content, cts.Token).GetAwaiter().GetResult();
            var body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return JsonNode.Parse(body);
        }
        catch { return null; }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("EDAI/1.0");
        return client;
    }
}
