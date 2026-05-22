using System.Text.Json;
using EDAI.Core.Journal;

namespace EDAI.Tests.Journal;

public sealed class JournalEventServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    public JournalEventServiceTests() => Directory.CreateDirectory(_tempDir);

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [Fact]
    public void GetEventNames_ReturnsAllEventsAlphabeticallySorted()
    {
        WriteJson("""
            {
              "categories": [
                { "name": "Travel", "events": ["FSDJump", "Docked", "Undocked"] },
                { "name": "Combat", "events": ["Bounty", "Died"] }
              ]
            }
            """);

        var svc = new JournalEventService(_tempDir, NullLogger<JournalEventService>.Instance);
        var names = svc.GetEventNames();

        Assert.Equal(["Bounty", "Died", "Docked", "FSDJump", "Undocked"], names);
    }

    [Fact]
    public void GetEventNames_DeduplicatesCaseInsensitively()
    {
        WriteJson("""
            {
              "categories": [
                { "name": "A", "events": ["FSDJump", "fsdJump"] }
              ]
            }
            """);

        var svc = new JournalEventService(_tempDir, NullLogger<JournalEventService>.Instance);
        Assert.Single(svc.GetEventNames());
    }

    [Fact]
    public void GetEventNames_ReturnsEmpty_WhenFileAbsent()
    {
        var svc = new JournalEventService(_tempDir, NullLogger<JournalEventService>.Instance);
        Assert.Empty(svc.GetEventNames());
    }

    [Fact]
    public void GetEventNames_ReturnsEmpty_WhenJsonMalformed()
    {
        WriteJson("not valid json {{");
        var svc = new JournalEventService(_tempDir, NullLogger<JournalEventService>.Instance);
        Assert.Empty(svc.GetEventNames());
    }

    private void WriteJson(string content) =>
        File.WriteAllText(Path.Combine(_tempDir, "journal_events.json"), content);
}
