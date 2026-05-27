using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace EDAI.Core.Globals;

/// <summary>
/// Script global providing read-only access to Spansh API endpoints.
/// Always available in scripts without a using statement.
/// All methods return JsonNode? — null on any error (timeout, network, parse).
/// Requires Network Access permission to make outbound calls.
/// </summary>
public static class Spansh
{
    private static readonly HttpClient _http = CreateClient();
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);

    private static readonly SimpleCache _cache = new();

    public static JsonNode? AutocompleteSystem(string query)
        => Get($"https://spansh.co.uk/api/systems/autocomplete?q={Uri.EscapeDataString(query)}");

    public static JsonNode? NearestPopulated(double x, double y, double z)
        => Get($"https://spansh.co.uk/api/nearest-populated?x={x}&y={y}&z={z}");

    public static JsonNode? NeutronRoute(string from, string to)
        => Get($"https://spansh.co.uk/api/route?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}");

    public static JsonNode? RoadToRiches(JsonNode body)         => Post("https://spansh.co.uk/api/riches", body);
    public static JsonNode? ExobiologyRoute(JsonNode body)      => Post("https://spansh.co.uk/api/exobiology", body);
    public static JsonNode? FleetCarrierRoute(JsonNode body)    => Post("https://spansh.co.uk/api/fleetcarrier", body);
    public static JsonNode? TouristRoute(JsonNode body)         => Post("https://spansh.co.uk/api/tourist", body);
    public static JsonNode? AmmoniaRoute(JsonNode body)         => Post("https://spansh.co.uk/api/ammonia", body);
    public static JsonNode? GenericStarsRoute(JsonNode body)    => Post("https://spansh.co.uk/api/generic-stars", body);
    public static JsonNode? SearchSystems(JsonNode body)        => Post("https://spansh.co.uk/api/systems/search", body);
    public static JsonNode? SearchBodies(JsonNode body)         => Post("https://spansh.co.uk/api/bodies/search", body);
    public static JsonNode? SearchStations(JsonNode body)       => Post("https://spansh.co.uk/api/stations/search", body);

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

    private static JsonNode? Post(string url, JsonNode body)
    {
        var key = url + body?.ToJsonString();
        if (_cache.TryGet(key, out var cached)) return cached;
        try
        {
            using var cts = new CancellationTokenSource(Timeout);
            var content = new StringContent(body?.ToJsonString() ?? "{}", System.Text.Encoding.UTF8, "application/json");
            var resp = _http.PostAsync(url, content, cts.Token).GetAwaiter().GetResult();
            var response = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            var node = JsonNode.Parse(response);
            _cache.Set(key, node);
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
