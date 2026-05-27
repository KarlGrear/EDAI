using System.Collections.Concurrent;
using System.Text.Json.Nodes;

namespace EDAI.Core.Globals;

/// <summary>In-memory cache with ~5-minute TTL for API global responses.</summary>
internal sealed class SimpleCache
{
    private readonly ConcurrentDictionary<string, (JsonNode? Value, DateTime Expires)> _store = new();
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

    public bool TryGet(string key, out JsonNode? value)
    {
        if (_store.TryGetValue(key, out var entry) && entry.Expires > DateTime.UtcNow)
        {
            value = entry.Value;
            return true;
        }
        value = null;
        return false;
    }

    public void Set(string key, JsonNode? value)
        => _store[key] = (value, DateTime.UtcNow.Add(Ttl));
}
