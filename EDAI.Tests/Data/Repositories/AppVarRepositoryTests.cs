using EDAI.Tests.Data;

namespace EDAI.Tests.Data.Repositories;

public sealed class AppVarRepositoryTests : IDisposable
{
    private readonly SqliteDbFixture _db = new();

    public void Dispose() => _db.Dispose();

    private AppVarRepository MakeRepo() => new(_db.Factory);

    [Fact]
    public async Task AddAsync_ThenGetAll_ReturnsEntry()
    {
        var repo = MakeRepo();
        var model = new AppVarModel { Key = "MY_KEY", Value = "hello", IsSecret = false, IsSystem = false };
        await repo.AddAsync(model);

        var all = await repo.GetAllAsync();
        Assert.Contains(all, a => a.Key == "MY_KEY" && a.Value == "hello");
    }

    [Fact]
    public async Task GetByKeyAsync_ExistingKey_ReturnsEntry()
    {
        var repo = MakeRepo();
        await repo.AddAsync(new AppVarModel { Key = "FIND_ME", Value = "val", IsSecret = false });

        var result = await repo.GetByKeyAsync("FIND_ME");
        Assert.NotNull(result);
        Assert.Equal("val", result!.Value);
    }

    [Fact]
    public async Task GetByKeyAsync_MissingKey_ReturnsNull()
    {
        var repo = MakeRepo();
        var result = await repo.GetByKeyAsync("MISSING");
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ChangesValue()
    {
        var repo = MakeRepo();
        var saved = await repo.AddAsync(new AppVarModel { Key = "UPDATE_KEY", Value = "old", IsSecret = false });

        saved.Value = "new";
        await repo.UpdateAsync(saved);

        var fetched = await repo.GetByKeyAsync("UPDATE_KEY");
        Assert.Equal("new", fetched!.Value);
    }

    [Fact]
    public async Task DeleteAsync_RemovesNonSystemEntry()
    {
        var repo = MakeRepo();
        var saved = await repo.AddAsync(new AppVarModel { Key = "DEL_ME", IsSystem = false, IsSecret = false });

        await repo.DeleteAsync(saved.Id);
        var all = await repo.GetAllAsync();
        Assert.DoesNotContain(all, a => a.Key == "DEL_ME");
    }

    [Fact]
    public async Task DeleteAsync_DoesNotRemoveSystemEntry()
    {
        var repo = MakeRepo();
        await repo.SeedSystemEntriesAsync();

        var all = await repo.GetAllAsync();
        var systemEntry = all.First(a => a.IsSystem);

        await repo.DeleteAsync(systemEntry.Id);

        var after = await repo.GetAllAsync();
        Assert.Contains(after, a => a.Key == systemEntry.Key);
    }

    [Fact]
    public async Task SeedSystemEntriesAsync_CreatesExpectedKeys()
    {
        var repo = MakeRepo();
        await repo.SeedSystemEntriesAsync();

        var all = await repo.GetAllAsync();
        Assert.Contains(all, a => a.Key == "SPANSH_API_KEY"      && a.IsSystem);
        Assert.Contains(all, a => a.Key == "EDSM_API_KEY"         && a.IsSystem);
        Assert.Contains(all, a => a.Key == "EDSM_COMMANDER_NAME"  && a.IsSystem);
        Assert.Contains(all, a => a.Key == "INARA_API_KEY"         && a.IsSystem);
    }

    [Fact]
    public async Task SeedSystemEntriesAsync_IsIdempotent()
    {
        var repo = MakeRepo();
        await repo.SeedSystemEntriesAsync();
        await repo.SeedSystemEntriesAsync();

        var all = await repo.GetAllAsync();
        var spanshCount = all.Count(a => a.Key == "SPANSH_API_KEY");
        Assert.Equal(1, spanshCount);
    }

    [Fact]
    public async Task SecretEntry_RoundTrips_Value()
    {
        var repo = MakeRepo();
        var saved = await repo.AddAsync(new AppVarModel
        {
            Key      = "SECRET_KEY",
            Value    = "my-secret-value",
            IsSecret = true,
            IsSystem = false,
        });

        var fetched = await repo.GetByKeyAsync("SECRET_KEY");
        Assert.Equal("my-secret-value", fetched!.Value);
    }

    [Fact]
    public async Task GetAllAsync_OrderedByKey()
    {
        var repo = MakeRepo();
        await repo.AddAsync(new AppVarModel { Key = "Z_KEY", IsSecret = false });
        await repo.AddAsync(new AppVarModel { Key = "A_KEY", IsSecret = false });
        await repo.AddAsync(new AppVarModel { Key = "M_KEY", IsSecret = false });

        var all = await repo.GetAllAsync();
        var keys = all.Select(a => a.Key).ToList();
        Assert.Equal(keys.OrderBy(k => k).ToList(), keys);
    }
}
