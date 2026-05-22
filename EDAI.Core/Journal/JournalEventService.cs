using System.Text.Json;
using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.Journal;

public sealed class JournalEventService : IJournalEventService
{
    private readonly IReadOnlyList<string> _eventNames;

    public JournalEventService(string dataDirectory, ILogger<JournalEventService> logger)
    {
        _eventNames = Load(dataDirectory, logger);
    }

    public IReadOnlyList<string> GetEventNames() => _eventNames;

    private static IReadOnlyList<string> Load(string dataDirectory, ILogger logger)
    {
        var filePath = Path.Combine(dataDirectory, "journal_events.json");
        if (!File.Exists(filePath))
        {
            logger.LogWarning("journal_events.json not found at {Path} — Trigger Event dropdown will be empty", filePath);
            return [];
        }

        try
        {
            var json = File.ReadAllText(filePath);
            var root = JsonNode.Parse(json);
            var categories = root?["categories"]?.AsArray();
            if (categories is null) return [];

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var category in categories)
            {
                var events = category?["events"]?.AsArray();
                if (events is null) continue;
                foreach (var ev in events)
                {
                    var name = ev?.GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(name))
                        names.Add(name);
                }
            }

            return names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load journal_events.json from {Path}", filePath);
            return [];
        }
    }
}
