using EDAI.Core.Models;
using EDAI.Tests.Data;

namespace EDAI.Tests.Data.Repositories;

public sealed class CodeSnippetRepositoryTests
{
    private static (CodeSnippetRepository repo, SqliteDbFixture db) Create()
    {
        var db = new SqliteDbFixture();
        return (new CodeSnippetRepository(db.Factory), db);
    }

    private static CodeSnippetModel MakeSnippet(string name = "My Snippet", string code = "return true;") =>
        new() { Name = name, Code = code, ItemType = CodeSnippetItemType.Snippet };

    // ── SeedAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task SeedAsync_PopulatesDefaultSnippets()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.SeedAsync();

            var all = await repo.GetAllAsync();
            Assert.NotEmpty(all);
        }
    }

    [Fact]
    public async Task SeedAsync_CalledTwice_DoesNotDuplicate()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.SeedAsync();
            var countAfterFirst = (await repo.GetAllAsync()).Count;

            await repo.SeedAsync();

            Assert.Equal(countAfterFirst, (await repo.GetAllAsync()).Count);
        }
    }

    [Fact]
    public async Task SeedAsync_WhenSnippetsAlreadyExist_IsNoOp()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync(MakeSnippet("Existing"));
            var countBefore = (await repo.GetAllAsync()).Count;

            await repo.SeedAsync();

            Assert.Equal(countBefore, (await repo.GetAllAsync()).Count);
        }
    }

    // ── AddAsync ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_AssignsSortOrderAboveExisting()
    {
        var (repo, db) = Create();
        using (db)
        {
            var first = await repo.AddAsync(MakeSnippet("First"));
            var second = await repo.AddAsync(MakeSnippet("Second"));

            Assert.True(second.SortOrder > first.SortOrder);
        }
    }

    [Fact]
    public async Task AddAsync_WhenEmpty_AssignsSortOrderOne()
    {
        var (repo, db) = Create();
        using (db)
        {
            var snippet = await repo.AddAsync(MakeSnippet());

            Assert.Equal(1, snippet.SortOrder);
        }
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_OrdersBySortOrderThenId()
    {
        var (repo, db) = Create();
        using (db)
        {
            await using var ctx = new EdaiDbContext(db.Options);
            ctx.CodeSnippets.AddRange(
                new EDAI.Data.Entities.CodeSnippetEntity { Name = "C", SortOrder = 2 },
                new EDAI.Data.Entities.CodeSnippetEntity { Name = "A", SortOrder = 1 },
                new EDAI.Data.Entities.CodeSnippetEntity { Name = "B", SortOrder = 2 });
            await ctx.SaveChangesAsync();

            var result = await repo.GetAllAsync();

            Assert.Equal("A", result[0].Name);
            Assert.Equal(1, result[0].SortOrder);
        }
    }

    // ── UpdateSortOrdersAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task UpdateSortOrdersAsync_UpdatesBatch()
    {
        var (repo, db) = Create();
        using (db)
        {
            var a = await repo.AddAsync(MakeSnippet("A"));
            var b = await repo.AddAsync(MakeSnippet("B"));

            a.SortOrder = 10;
            b.SortOrder = 5;
            await repo.UpdateSortOrdersAsync([a, b]);

            var all = await repo.GetAllAsync();
            Assert.Equal("B", all[0].Name);
            Assert.Equal("A", all[1].Name);
        }
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_RemovesSnippet()
    {
        var (repo, db) = Create();
        using (db)
        {
            var snippet = await repo.AddAsync(MakeSnippet());

            await repo.DeleteAsync(snippet.Id);

            Assert.Empty(await repo.GetAllAsync());
        }
    }

    [Fact]
    public async Task DeleteAsync_NonExistentId_IsNoOp()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync(MakeSnippet());

            await repo.DeleteAsync(999);

            Assert.Single(await repo.GetAllAsync());
        }
    }
}
