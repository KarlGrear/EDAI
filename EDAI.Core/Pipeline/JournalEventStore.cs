using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;

namespace EDAI.Core.Pipeline;

public sealed class JournalEventStore : IJournalEventStore
{
    /// <summary>
    /// Maximum number of events retained. MainWindowViewModel.MaxEventLogItems matches this value.
    /// </summary>
    public const int Capacity = 500;

    private readonly object _lock = new();
    private readonly List<string> _entries = new();

    public void Add(string rawJson)
    {
        lock (_lock)
        {
            _entries.Add(rawJson);
            if (_entries.Count > Capacity)
                _entries.RemoveAt(0);
        }
    }

    public JsonArray GetSnapshot()
    {
        List<string> copy;
        lock (_lock)
            copy = [.._entries];

        var array = new JsonArray();
        foreach (var raw in copy)
        {
            try
            {
                var node = JsonNode.Parse(raw);
                if (node is not null)
                    array.Add(node);
            }
            catch { }
        }
        return array;
    }
}
