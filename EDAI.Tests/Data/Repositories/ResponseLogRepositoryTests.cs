using EDAI.Tests.Data;

namespace EDAI.Tests.Data.Repositories;

public sealed class ResponseLogRepositoryTests
{
    private static (ResponseLogRepository repo, SqliteDbFixture db) Create()
    {
        var db = new SqliteDbFixture();
        return (new ResponseLogRepository(db.Factory), db);
    }

    private static async Task<int> SeedConfig(SqliteDbFixture db)
    {
        await using var ctx = new EdaiDbContext(db.Options);
        var entity = new EDAI.Data.Entities.EventConfigurationEntity
        {
            Title = "Test Config",
            TriggerEvent = "FSDJump",
        };
        ctx.EventConfigurations.Add(entity);
        await ctx.SaveChangesAsync();
        return entity.Id;
    }

    private static ResponseLogModel MakeLog(int configId, DateTime? timestamp = null) => new()
    {
        EventConfigurationId = configId,
        Timestamp = timestamp ?? DateTime.UtcNow,
        TriggeringEventJson = "{}",
        PromptSent = "test prompt",
        RawAiResponse = "{}",
    };

    // ── AddAsync ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_PersistsLog()
    {
        var (repo, db) = Create();
        using (db)
        {
            var configId = await SeedConfig(db);

            var result = await repo.AddAsync(MakeLog(configId));

            Assert.True(result.Id > 0);
            Assert.Equal(configId, result.EventConfigurationId);
        }
    }

    // ── GetRecentAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetRecentAsync_ReturnsNewestFirst()
    {
        var (repo, db) = Create();
        using (db)
        {
            var configId = await SeedConfig(db);
            var base_ = DateTime.UtcNow;
            await repo.AddAsync(MakeLog(configId, base_.AddSeconds(-2)));
            await repo.AddAsync(MakeLog(configId, base_.AddSeconds(-1)));
            await repo.AddAsync(MakeLog(configId, base_));

            var result = await repo.GetRecentAsync(10);

            Assert.Equal(3, result.Count);
            Assert.True(result[0].Timestamp >= result[1].Timestamp);
            Assert.True(result[1].Timestamp >= result[2].Timestamp);
        }
    }

    [Fact]
    public async Task GetRecentAsync_RespectsCountLimit()
    {
        var (repo, db) = Create();
        using (db)
        {
            var configId = await SeedConfig(db);
            for (int i = 0; i < 5; i++)
                await repo.AddAsync(MakeLog(configId));

            var result = await repo.GetRecentAsync(3);

            Assert.Equal(3, result.Count);
        }
    }

    // ── TrimToLimitAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task TrimToLimitAsync_DeletesOldestBeyondLimit()
    {
        var (repo, db) = Create();
        using (db)
        {
            var configId = await SeedConfig(db);
            for (int i = 0; i < 10; i++)
                await repo.AddAsync(MakeLog(configId));

            await repo.TrimToLimitAsync(5);

            var remaining = await repo.GetRecentAsync(100);
            Assert.Equal(5, remaining.Count);
        }
    }

    [Fact]
    public async Task TrimToLimitAsync_KeepsNewestRows()
    {
        var (repo, db) = Create();
        using (db)
        {
            var configId = await SeedConfig(db);
            var ids = new List<int>();
            for (int i = 0; i < 8; i++)
                ids.Add((await repo.AddAsync(MakeLog(configId))).Id);

            await repo.TrimToLimitAsync(3);

            await using var ctx = new EdaiDbContext(db.Options);
            var remaining = ctx.ResponseLogs.Select(r => r.Id).ToHashSet();
            // The 3 newest IDs should survive
            Assert.Contains(ids[7], remaining);
            Assert.Contains(ids[6], remaining);
            Assert.Contains(ids[5], remaining);
            // The oldest should be gone
            Assert.DoesNotContain(ids[0], remaining);
        }
    }

    [Fact]
    public async Task TrimToLimitAsync_WhenBelowLimit_DeletesNothing()
    {
        var (repo, db) = Create();
        using (db)
        {
            var configId = await SeedConfig(db);
            for (int i = 0; i < 3; i++)
                await repo.AddAsync(MakeLog(configId));

            await repo.TrimToLimitAsync(10);

            Assert.Equal(3, (await repo.GetRecentAsync(100)).Count);
        }
    }

    [Fact]
    public async Task TrimToLimitAsync_WhenLimitIsZero_IsNoOp()
    {
        var (repo, db) = Create();
        using (db)
        {
            var configId = await SeedConfig(db);
            for (int i = 0; i < 3; i++)
                await repo.AddAsync(MakeLog(configId));

            await repo.TrimToLimitAsync(0);

            Assert.Equal(3, (await repo.GetRecentAsync(100)).Count);
        }
    }

    [Fact]
    public async Task TrimToLimitAsync_WhenLimitIsNegative_IsNoOp()
    {
        var (repo, db) = Create();
        using (db)
        {
            var configId = await SeedConfig(db);
            for (int i = 0; i < 3; i++)
                await repo.AddAsync(MakeLog(configId));

            await repo.TrimToLimitAsync(-1);

            Assert.Equal(3, (await repo.GetRecentAsync(100)).Count);
        }
    }
}
