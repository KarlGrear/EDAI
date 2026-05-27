using EDAI.Tests.Data;

namespace EDAI.Tests.Data.Repositories;

public sealed class EventConfigurationRepositoryTests
{
    private static (EventConfigurationRepository repo, SqliteDbFixture db) Create()
    {
        var db = new SqliteDbFixture();
        return (new EventConfigurationRepository(db.Factory), db);
    }

    private static EventConfigurationModel MakeConfig(string title = "Test Config", string triggerEvent = "FSDJump")
        => new() { Title = title, TriggerEvent = triggerEvent };

    // ── AddAsync ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_AssignsAutoIncrementId()
    {
        var (repo, db) = Create();
        using (db)
        {
            var result = await repo.AddAsync(MakeConfig());

            Assert.True(result.Id > 0);
        }
    }

    [Fact]
    public async Task AddAsync_WithEmptyPipelineId_AutoAssignsGuid()
    {
        var (repo, db) = Create();
        using (db)
        {
            var model = MakeConfig();
            model.PipelineId = Guid.Empty;

            var result = await repo.AddAsync(model);

            Assert.NotEqual(Guid.Empty, result.PipelineId);
        }
    }

    [Fact]
    public async Task AddAsync_WithExistingPipelineId_PreservesIt()
    {
        var (repo, db) = Create();
        using (db)
        {
            var id = Guid.NewGuid();
            var model = MakeConfig();
            model.PipelineId = id;

            var result = await repo.AddAsync(model);

            Assert.Equal(id, result.PipelineId);
        }
    }

    [Fact]
    public async Task AddAsync_SetsCreatedAtAndUpdatedAt()
    {
        var (repo, db) = Create();
        using (db)
        {
            var before = DateTime.UtcNow.AddSeconds(-1);

            var result = await repo.AddAsync(MakeConfig());

            Assert.True(result.CreatedAt >= before);
            Assert.True(result.UpdatedAt >= before);
        }
    }

    [Fact]
    public async Task AddAsync_WithDefaultLastModified_SetsToNow()
    {
        var (repo, db) = Create();
        using (db)
        {
            var before = DateTime.UtcNow.AddSeconds(-1);
            var model = MakeConfig();
            model.LastModified = default;

            var result = await repo.AddAsync(model);

            Assert.True(result.LastModified >= before);
        }
    }

    // ── GetEnabledAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task GetEnabledAsync_ReturnsOnlyEnabledConfigs()
    {
        var (repo, db) = Create();
        using (db)
        {
            var enabled = MakeConfig("Enabled");
            enabled.IsEnabled = true;
            var disabled = MakeConfig("Disabled");
            disabled.IsEnabled = false;

            await repo.AddAsync(enabled);
            await repo.AddAsync(disabled);

            var result = await repo.GetEnabledAsync();

            Assert.Single(result);
            Assert.Equal("Enabled", result[0].Title);
        }
    }

    // ── GetByPipelineIdAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task GetByPipelineIdAsync_ReturnsCorrectConfig()
    {
        var (repo, db) = Create();
        using (db)
        {
            var pid = Guid.NewGuid();
            var model = MakeConfig("Jump Briefing");
            model.PipelineId = pid;
            await repo.AddAsync(model);
            await repo.AddAsync(MakeConfig("Other Config"));

            var result = await repo.GetByPipelineIdAsync(pid);

            Assert.NotNull(result);
            Assert.Equal("Jump Briefing", result.Title);
        }
    }

    [Fact]
    public async Task GetByPipelineIdAsync_UnknownId_ReturnsNull()
    {
        var (repo, db) = Create();
        using (db)
        {
            var result = await repo.GetByPipelineIdAsync(Guid.NewGuid());

            Assert.Null(result);
        }
    }

    // ── SetEnabledAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task SetEnabledAsync_TogglesEnabledState()
    {
        var (repo, db) = Create();
        using (db)
        {
            var model = MakeConfig();
            model.IsEnabled = false;
            var added = await repo.AddAsync(model);

            await repo.SetEnabledAsync(added.Id, true);

            var result = await repo.GetByIdAsync(added.Id);
            Assert.True(result!.IsEnabled);
        }
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_RemovesConfig()
    {
        var (repo, db) = Create();
        using (db)
        {
            var added = await repo.AddAsync(MakeConfig());

            await repo.DeleteAsync(added.Id);

            Assert.Null(await repo.GetByIdAsync(added.Id));
        }
    }

    [Fact]
    public async Task DeleteAsync_CascadesAssociatedResponseLogs()
    {
        var (repo, db) = Create();
        using (db)
        {
            var config = await repo.AddAsync(MakeConfig());

            await using var ctx = new EdaiDbContext(db.Options);
            ctx.ResponseLogs.Add(new EDAI.Data.Entities.ResponseLogEntity
            {
                EventConfigurationId = config.Id,
                Timestamp = DateTime.UtcNow,
                TriggeringEventJson = "{}",
                PromptSent = "test",
                RawAiResponse = "{}",
            });
            await ctx.SaveChangesAsync();

            await repo.DeleteAsync(config.Id);

            await using var verify = new EdaiDbContext(db.Options);
            Assert.Empty(await verify.ResponseLogs.ToListAsync());
        }
    }

    [Fact]
    public async Task DeleteAsync_NonExistentId_IsNoOp()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync(MakeConfig());

            await repo.DeleteAsync(999);

            Assert.Single(await repo.GetAllAsync());
        }
    }

    // ── Enum round-trip ───────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_PreservesProcessingTypeAndPriority()
    {
        var (repo, db) = Create();
        using (db)
        {
            var model = MakeConfig();
            model.ProcessingType = ScriptProcessingType.Script;
            model.Priority = AnnouncementPriority.Critical;

            var added = await repo.AddAsync(model);
            var fetched = await repo.GetByIdAsync(added.Id);

            Assert.Equal(ScriptProcessingType.Script, fetched!.ProcessingType);
            Assert.Equal(AnnouncementPriority.Critical, fetched.Priority);
        }
    }
}
