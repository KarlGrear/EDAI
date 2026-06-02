using System.Text.Json.Nodes;

namespace EDAI.Core.Interfaces;

public interface IJournalEventStore
{
    void Add(string rawJson);
    JsonArray GetSnapshot();
}
