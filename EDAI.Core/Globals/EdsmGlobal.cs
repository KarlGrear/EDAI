using System.Net.Http;
using System.Text.Json.Nodes;

namespace EDAI.Core.Globals;

/// <summary>
/// Script global providing read-only access to EDSM API endpoints.
/// Always available in scripts without a using statement.
/// All methods return JsonNode? — null on any error.
/// Requires Network Access permission.
/// </summary>
public static class Edsm
{
    private static readonly HttpClient _http = CreateClient();
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);
    private static readonly SimpleCache _cache = new();

    private const string Base = "https://www.edsm.net";

    public static JsonNode? GetSystem(string name)
        => Get($"{Base}/api-v1/system?systemName={E(name)}&showId=1&showCoordinates=1&showPermit=1&showInformation=1&showPrimaryStar=1");

    public static JsonNode? GetSystems(params string[] names)
        => Get($"{Base}/api-v1/systems?systemName[]={string.Join("&systemName[]=", names.Select(E))}&showId=1&showCoordinates=1");

    public static JsonNode? GetSphereSystems(string name, int radius)
        => Get($"{Base}/api-v1/sphere-systems?systemName={E(name)}&radius={radius}&showId=1&showCoordinates=1");

    public static JsonNode? GetCubeSystems(string name, int size)
        => Get($"{Base}/api-v1/cube-systems?systemName={E(name)}&size={size}&showId=1&showCoordinates=1");

    public static JsonNode? GetBodies(string name)
        => Get($"{Base}/api-system-v1/bodies?systemName={E(name)}");

    public static JsonNode? GetEstimatedValue(string name)
        => Get($"{Base}/api-system-v1/estimated-value?systemName={E(name)}");

    public static JsonNode? GetStations(string name)
        => Get($"{Base}/api-system-v1/stations?systemName={E(name)}");

    public static JsonNode? GetFactions(string name)
        => Get($"{Base}/api-system-v1/factions?systemName={E(name)}");

    public static JsonNode? GetTraffic(string name)
        => Get($"{Base}/api-system-v1/traffic?systemName={E(name)}");

    public static JsonNode? GetDeaths(string name)
        => Get($"{Base}/api-system-v1/deaths?systemName={E(name)}");

    public static JsonNode? GetCommanderPosition(string commanderName, string apiKey)
        => Get($"{Base}/api-commander-v1/get-position?commanderName={E(commanderName)}&apiKey={E(apiKey)}");

    public static JsonNode? GetCommanderCredits(string commanderName, string apiKey)
        => Get($"{Base}/api-commander-v1/get-credits?commanderName={E(commanderName)}&apiKey={E(apiKey)}");

    public static JsonNode? GetPositionFromLogs(string commanderName, string apiKey)
        => Get($"{Base}/api-logs-v1/get-position?commanderName={E(commanderName)}&apiKey={E(apiKey)}");

    private static string E(string s) => Uri.EscapeDataString(s);

    private static JsonNode? Get(string url)
    {
        if (_cache.TryGet(url, out var cached)) return cached;
        try
        {
            using var cts = new CancellationTokenSource(Timeout);
            var response = _http.GetStringAsync(url, cts.Token).GetAwaiter().GetResult();
            var node = JsonNode.Parse(response);
            _cache.Set(url, node);
            return node;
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
