using EDAI.Tests.Data;

namespace EDAI.Tests.Data.Repositories;

public sealed class CategoryRepositoryTests
{
    private static (CategoryRepository repo, SqliteDbFixture db) Create()
    {
        var db = new SqliteDbFixture();
        return (new CategoryRepository(db.Factory), db);
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ReturnsAlphabeticalOrder()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync("Zeta");
            await repo.AddAsync("Alpha");
            await repo.AddAsync("Navigation");

            var result = await repo.GetAllAsync();

            Assert.Equal(["Alpha", "Navigation", "Zeta"], result.Select(c => c.Name));
        }
    }

    // ── AddAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_ReturnsPersistedModel()
    {
        var (repo, db) = Create();
        using (db)
        {
            var result = await repo.AddAsync("Navigation");

            Assert.True(result.Id > 0);
            Assert.Equal("Navigation", result.Name);
        }
    }

    [Fact]
    public async Task AddAsync_DuplicateName_ThrowsDbUpdateException()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync("Navigation");

            await Assert.ThrowsAsync<DbUpdateException>(() => repo.AddAsync("Navigation"));
        }
    }

    // ── RenameAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task RenameAsync_UpdatesName()
    {
        var (repo, db) = Create();
        using (db)
        {
            var cat = await repo.AddAsync("Old Name");

            await repo.RenameAsync(cat.Id, "New Name");

            var all = await repo.GetAllAsync();
            Assert.Single(all);
            Assert.Equal("New Name", all[0].Name);
        }
    }

    [Fact]
    public async Task RenameAsync_NonExistentId_Throws()
    {
        var (repo, db) = Create();
        using (db)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => repo.RenameAsync(999, "X"));
        }
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_RemovesCategory()
    {
        var (repo, db) = Create();
        using (db)
        {
            var cat = await repo.AddAsync("Navigation");

            await repo.DeleteAsync(cat.Id);

            Assert.Empty(await repo.GetAllAsync());
        }
    }

    [Fact]
    public async Task DeleteAsync_NonExistentId_IsNoOp()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync("Navigation");

            await repo.DeleteAsync(999);

            Assert.Single(await repo.GetAllAsync());
        }
    }

    [Fact]
    public async Task DeleteAsync_SetsNullOnAssignedEventConfigurations()
    {
        var (repo, db) = Create();
        using (db)
        {
            var cat = await repo.AddAsync("Navigation");

            await using var ctx = new EdaiDbContext(db.Options);
            var config = new EDAI.Data.Entities.EventConfigurationEntity
            {
                Title = "Jump Briefing",
                TriggerEvent = "FSDJump",
                CategoryId = cat.Id,
            };
            ctx.EventConfigurations.Add(config);
            await ctx.SaveChangesAsync();

            await repo.DeleteAsync(cat.Id);

            await using var verify = new EdaiDbContext(db.Options);
            var stored = await verify.EventConfigurations.FindAsync(config.Id);
            Assert.NotNull(stored);
            Assert.Null(stored.CategoryId);
        }
    }

    // ── IsInUseAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task IsInUseAsync_WhenCategoryHasConfigs_ReturnsTrue()
    {
        var (repo, db) = Create();
        using (db)
        {
            var cat = await repo.AddAsync("Navigation");

            await using var ctx = new EdaiDbContext(db.Options);
            ctx.EventConfigurations.Add(new EDAI.Data.Entities.EventConfigurationEntity
            {
                Title = "Test",
                TriggerEvent = "FSDJump",
                CategoryId = cat.Id,
            });
            await ctx.SaveChangesAsync();

            Assert.True(await repo.IsInUseAsync(cat.Id));
        }
    }

    [Fact]
    public async Task IsInUseAsync_WhenCategoryHasNoConfigs_ReturnsFalse()
    {
        var (repo, db) = Create();
        using (db)
        {
            var cat = await repo.AddAsync("Navigation");

            Assert.False(await repo.IsInUseAsync(cat.Id));
        }
    }
}
