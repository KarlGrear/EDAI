using EDAI.Data.Entities;
using EDAI.Tests.Data;

namespace EDAI.Tests.Data.Repositories;

public sealed class ConversationHistoryRepositoryTests : IDisposable
{
    private readonly SqliteDbFixture _db = new();

    public void Dispose() => _db.Dispose();

    private ConversationHistoryRepository MakeRepo() =>
        new(_db.Factory);

    [Fact]
    public async Task AddAsync_ThenGetWindow_ReturnsEntry()
    {
        var repo = MakeRepo();
        var entry = new ConversationHistoryModel
        {
            Role      = "user",
            Content   = "Hello",
            Timestamp = DateTime.UtcNow,
        };

        await repo.AddAsync(entry);
        var window = await repo.GetWindowAsync(maxTurns: 10, maxAgeHours: 24);

        Assert.Single(window);
        Assert.Equal("user", window[0].Role);
        Assert.Equal("Hello", window[0].Content);
    }

    [Fact]
    public async Task GetWindowAsync_RespectsMaxTurns()
    {
        var repo = MakeRepo();
        var now = DateTime.UtcNow;
        for (int i = 0; i < 10; i++)
        {
            await repo.AddAsync(new ConversationHistoryModel
            {
                Role      = "user",
                Content   = $"msg {i}",
                Timestamp = now.AddSeconds(i),
            });
        }

        var window = await repo.GetWindowAsync(maxTurns: 3, maxAgeHours: 24);
        Assert.Equal(3, window.Count);
    }

    [Fact]
    public async Task GetWindowAsync_ReturnsChronologicalOrder()
    {
        var repo = MakeRepo();
        var now = DateTime.UtcNow;
        await repo.AddAsync(new ConversationHistoryModel { Role = "user",      Content = "first",  Timestamp = now });
        await repo.AddAsync(new ConversationHistoryModel { Role = "assistant", Content = "second", Timestamp = now.AddSeconds(1) });
        await repo.AddAsync(new ConversationHistoryModel { Role = "user",      Content = "third",  Timestamp = now.AddSeconds(2) });

        var window = await repo.GetWindowAsync(maxTurns: 10, maxAgeHours: 24);

        Assert.Equal(3, window.Count);
        Assert.Equal("first",  window[0].Content);
        Assert.Equal("second", window[1].Content);
        Assert.Equal("third",  window[2].Content);
    }

    [Fact]
    public async Task GetWindowAsync_FiltersOutOldEntries()
    {
        var repo = MakeRepo();
        var old = DateTime.UtcNow.AddHours(-5);
        var recent = DateTime.UtcNow;

        await repo.AddAsync(new ConversationHistoryModel { Role = "user", Content = "old",    Timestamp = old    });
        await repo.AddAsync(new ConversationHistoryModel { Role = "user", Content = "recent", Timestamp = recent });

        var window = await repo.GetWindowAsync(maxTurns: 10, maxAgeHours: 2);

        Assert.Single(window);
        Assert.Equal("recent", window[0].Content);
    }

    [Fact]
    public async Task GetWindowAsync_MaxTurnsOfMostRecent()
    {
        var repo = MakeRepo();
        var now = DateTime.UtcNow;
        for (int i = 0; i < 5; i++)
        {
            await repo.AddAsync(new ConversationHistoryModel
            {
                Role      = "user",
                Content   = $"msg {i}",
                Timestamp = now.AddSeconds(i),
            });
        }

        var window = await repo.GetWindowAsync(maxTurns: 3, maxAgeHours: 24);

        Assert.Equal(3, window.Count);
        // should be the most recent 3
        Assert.Equal("msg 2", window[0].Content);
        Assert.Equal("msg 3", window[1].Content);
        Assert.Equal("msg 4", window[2].Content);
    }

    [Fact]
    public async Task ClearAllAsync_RemovesAllEntries()
    {
        var repo = MakeRepo();
        await repo.AddAsync(new ConversationHistoryModel { Role = "user", Content = "a", Timestamp = DateTime.UtcNow });
        await repo.AddAsync(new ConversationHistoryModel { Role = "user", Content = "b", Timestamp = DateTime.UtcNow });

        await repo.ClearAllAsync();
        var window = await repo.GetWindowAsync(maxTurns: 100, maxAgeHours: 9999);
        Assert.Empty(window);
    }

    [Fact]
    public async Task TrimAsync_RemovesOldEntriesBeyondMaxTurns()
    {
        var repo = MakeRepo();
        var now = DateTime.UtcNow;
        for (int i = 0; i < 10; i++)
        {
            await repo.AddAsync(new ConversationHistoryModel
            {
                Role      = "user",
                Content   = $"msg {i}",
                Timestamp = now.AddSeconds(i),
            });
        }

        await repo.TrimAsync(maxTurns: 3, maxAgeHours: 9999);
        var window = await repo.GetWindowAsync(maxTurns: 100, maxAgeHours: 9999);
        Assert.Equal(3, window.Count);
    }

    [Fact]
    public async Task TrimAsync_RemovesAgedOutEntries()
    {
        var repo = MakeRepo();
        var old    = DateTime.UtcNow.AddHours(-10);
        var recent = DateTime.UtcNow;

        await repo.AddAsync(new ConversationHistoryModel { Role = "user", Content = "old",    Timestamp = old    });
        await repo.AddAsync(new ConversationHistoryModel { Role = "user", Content = "recent", Timestamp = recent });

        await repo.TrimAsync(maxTurns: 100, maxAgeHours: 2);
        var window = await repo.GetWindowAsync(maxTurns: 100, maxAgeHours: 9999);
        Assert.Single(window);
        Assert.Equal("recent", window[0].Content);
    }
}
