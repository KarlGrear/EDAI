namespace EDAI.Tests.Pipeline;

public sealed class JournalEventBusTests
{
    private static JsonNode SomeData() => JsonNode.Parse("{\"event\":\"test\"}")!;

    [Fact]
    public void Publish_NoListeners_DoesNotThrow()
    {
        var bus = new JournalEventBus();
        bus.Publish("FSDJump", SomeData()); // must not throw
    }

    [Fact]
    public async Task WhenNextAsync_PublishBefore_ReturnsData()
    {
        var bus = new JournalEventBus();
        var task = bus.WhenNextAsync("FSDJump", timeoutMs: 5000);
        bus.Publish("FSDJump", JsonNode.Parse("{\"StarSystem\":\"Sol\"}")!);
        var result = await task;
        Assert.NotNull(result);
        Assert.Equal("Sol", result!["StarSystem"]?.GetValue<string>());
    }

    [Fact]
    public async Task WhenNextAsync_PublishAfterRegister_ReturnsData()
    {
        var bus = new JournalEventBus();
        var task = bus.WhenNextAsync("FSDJump", timeoutMs: 5000);
        await Task.Delay(10); // small gap to ensure waiter is registered
        bus.Publish("FSDJump", SomeData());
        var result = await task;
        Assert.NotNull(result);
    }

    [Fact]
    public async Task WhenNextAsync_Timeout_ReturnsNull()
    {
        var bus = new JournalEventBus();
        var result = await bus.WhenNextAsync("FSDJump", timeoutMs: 50);
        Assert.Null(result);
    }

    [Fact]
    public async Task WhenNextAsync_WrongEventType_DoesNotComplete()
    {
        var bus = new JournalEventBus();
        var task = bus.WhenNextAsync("FSDJump", timeoutMs: 100);
        bus.Publish("Docked", SomeData());
        var result = await task;
        Assert.Null(result); // timed out, wrong event type was published
    }

    [Fact]
    public async Task WhenNextAsync_CaseInsensitive_ReturnsData()
    {
        var bus = new JournalEventBus();
        var task = bus.WhenNextAsync("fsdjump", timeoutMs: 5000);
        bus.Publish("FSDJump", SomeData());
        var result = await task;
        Assert.NotNull(result);
    }

    [Fact]
    public async Task WhenNextAnyAsync_OneOfMatchingTypes_ReturnsData()
    {
        var bus = new JournalEventBus();
        var task = bus.WhenNextAnyAsync(["FSDJump", "Docked"], timeoutMs: 5000);
        bus.Publish("Docked", JsonNode.Parse("{\"event\":\"Docked\"}")!);
        var result = await task;
        Assert.NotNull(result);
    }

    [Fact]
    public async Task WhenNextAnyAsync_Timeout_ReturnsNull()
    {
        var bus = new JournalEventBus();
        var result = await bus.WhenNextAnyAsync(["FSDJump", "Docked"], timeoutMs: 50);
        Assert.Null(result);
    }

    [Fact]
    public async Task MultipleWaiters_SameEvent_AllReceiveData()
    {
        var bus = new JournalEventBus();
        var t1 = bus.WhenNextAsync("FSDJump", timeoutMs: 5000);
        var t2 = bus.WhenNextAsync("FSDJump", timeoutMs: 5000);
        bus.Publish("FSDJump", SomeData());
        var results = await Task.WhenAll(t1, t2);
        Assert.All(results, r => Assert.NotNull(r));
    }

    [Fact]
    public async Task WhenNextAsync_OnlyFiresOnce()
    {
        var bus = new JournalEventBus();
        var task = bus.WhenNextAsync("FSDJump", timeoutMs: 5000);
        bus.Publish("FSDJump", SomeData());
        bus.Publish("FSDJump", SomeData()); // second publish should not cause issues
        var result = await task;
        Assert.NotNull(result);
    }

    [Fact]
    public async Task WhenNextAsync_CancellationToken_ReturnsNull()
    {
        var bus = new JournalEventBus();
        using var cts = new CancellationTokenSource();
        var task = bus.WhenNextAsync("FSDJump", timeoutMs: 5000, cts.Token);
        cts.Cancel();
        var result = await task;
        Assert.Null(result);
    }
}
