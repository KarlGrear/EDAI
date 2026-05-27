using EDAI.Tests.Data;

namespace EDAI.Tests.Data.Repositories;

public sealed class SessionHistoryRepositoryTests
{
    private static (SessionHistoryRepository repo, SqliteDbFixture db) Create()
    {
        var db = new SqliteDbFixture();
        return (new SessionHistoryRepository(db.Factory), db);
    }

    // ── StartSessionAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task StartSessionAsync_CreatesSessionWithNullEnd()
    {
        var (repo, db) = Create();
        using (db)
        {
            var session = await repo.StartSessionAsync("CMDR Shepard", "Journal.log");

            Assert.True(session.Id > 0);
            Assert.Equal("CMDR Shepard", session.CommanderName);
            Assert.Equal("Journal.log", session.JournalFileName);
            Assert.Null(session.SessionEnd);
        }
    }

    [Fact]
    public async Task StartSessionAsync_SetsSessionStartToUtcNow()
    {
        var (repo, db) = Create();
        using (db)
        {
            var before = DateTime.UtcNow.AddSeconds(-1);

            var session = await repo.StartSessionAsync("CMDR Test", "Journal.log");

            Assert.True(session.SessionStart >= before);
        }
    }

    // ── EndSessionAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task EndSessionAsync_SetsSessionEnd()
    {
        var (repo, db) = Create();
        using (db)
        {
            var session = await repo.StartSessionAsync("CMDR Test", "Journal.log");
            var before = DateTime.UtcNow.AddSeconds(-1);

            await repo.EndSessionAsync(session.Id);

            var current = await repo.GetCurrentSessionAsync();
            Assert.Null(current); // ended sessions are not returned

            await using var ctx = new EdaiDbContext(db.Options);
            var entity = await ctx.SessionHistories.FindAsync(session.Id);
            Assert.NotNull(entity!.SessionEnd);
            Assert.True(entity.SessionEnd >= before);
        }
    }

    [Fact]
    public async Task EndSessionAsync_NonExistentId_IsNoOp()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.EndSessionAsync(999);
        }
    }

    // ── GetCurrentSessionAsync ────────────────────────────────────────────────

    [Fact]
    public async Task GetCurrentSessionAsync_ReturnsOpenSession()
    {
        var (repo, db) = Create();
        using (db)
        {
            var session = await repo.StartSessionAsync("CMDR Test", "Journal.log");

            var current = await repo.GetCurrentSessionAsync();

            Assert.NotNull(current);
            Assert.Equal(session.Id, current.Id);
        }
    }

    [Fact]
    public async Task GetCurrentSessionAsync_IgnoresEndedSessions()
    {
        var (repo, db) = Create();
        using (db)
        {
            var session = await repo.StartSessionAsync("CMDR Test", "Journal.log");
            await repo.EndSessionAsync(session.Id);

            var current = await repo.GetCurrentSessionAsync();

            Assert.Null(current);
        }
    }

    [Fact]
    public async Task GetCurrentSessionAsync_WhenMultipleOpen_ReturnsLatestByStart()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.StartSessionAsync("CMDR Old", "Journal.2025-01-01T00.log");
            var newest = await repo.StartSessionAsync("CMDR New", "Journal.2025-06-01T00.log");

            var current = await repo.GetCurrentSessionAsync();

            Assert.NotNull(current);
            Assert.Equal(newest.Id, current.Id);
        }
    }

    [Fact]
    public async Task GetCurrentSessionAsync_WhenNoSessions_ReturnsNull()
    {
        var (repo, db) = Create();
        using (db)
        {
            Assert.Null(await repo.GetCurrentSessionAsync());
        }
    }
}
