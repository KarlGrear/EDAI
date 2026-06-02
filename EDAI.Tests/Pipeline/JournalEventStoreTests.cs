using EDAI.Core.Pipeline;

namespace EDAI.Tests.Pipeline;

public sealed class JournalEventStoreTests
{
    [Fact]
    public void GetSnapshot_EmptyStore_ReturnsEmptyArray()
    {
        var store = new JournalEventStore();
        Assert.Empty(store.GetSnapshot());
    }

    [Fact]
    public void Add_AppendsInChronologicalOrder()
    {
        var store = new JournalEventStore();
        store.Add("{\"event\":\"A\"}");
        store.Add("{\"event\":\"B\"}");
        store.Add("{\"event\":\"C\"}");

        var snap = store.GetSnapshot();
        Assert.Equal(3, snap.Count);
        Assert.Equal("A", snap[0]!["event"]!.GetValue<string>());
        Assert.Equal("B", snap[1]!["event"]!.GetValue<string>());
        Assert.Equal("C", snap[2]!["event"]!.GetValue<string>());
    }

    [Fact]
    public void Add_TrimsOldestWhenOverCapacity()
    {
        var store = new JournalEventStore();
        for (int i = 0; i < JournalEventStore.Capacity + 3; i++)
            store.Add($"{{\"event\":\"E{i}\"}}");

        var snap = store.GetSnapshot();
        Assert.Equal(JournalEventStore.Capacity, snap.Count);
        Assert.Equal("E3", snap[0]!["event"]!.GetValue<string>());
        Assert.Equal($"E{JournalEventStore.Capacity + 2}", snap[^1]!["event"]!.GetValue<string>());
    }

    [Fact]
    public void GetSnapshot_ReturnsIndependentCopy()
    {
        var store = new JournalEventStore();
        store.Add("{\"event\":\"A\"}");
        var snap1 = store.GetSnapshot();

        store.Add("{\"event\":\"B\"}");
        var snap2 = store.GetSnapshot();

        Assert.Single(snap1);
        Assert.Equal(2, snap2.Count);
    }

    [Fact]
    public void GetSnapshot_SkipsInvalidJson()
    {
        var store = new JournalEventStore();
        store.Add("not valid json {{");
        store.Add("{\"event\":\"A\"}");

        var snap = store.GetSnapshot();
        Assert.Single(snap);
        Assert.Equal("A", snap[0]!["event"]!.GetValue<string>());
    }

    [Fact]
    public void Add_ExactlyAtCapacity_RetainsAll()
    {
        var store = new JournalEventStore();
        for (int i = 0; i < JournalEventStore.Capacity; i++)
            store.Add($"{{\"event\":\"E{i}\"}}");

        Assert.Equal(JournalEventStore.Capacity, store.GetSnapshot().Count);
    }
}
