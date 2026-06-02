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

    private static CodeSnippetModel MakeSnippet(string name = "My Snippet", string code = "return true;",
        string? category = "General") =>
        new() { Name = name, Code = code, CategoryName = category };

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
            var first  = await repo.AddAsync(MakeSnippet("First"));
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

    [Fact]
    public async Task AddAsync_PreservesCategoryName()
    {
        var (repo, db) = Create();
        using (db)
        {
            var snippet = await repo.AddAsync(MakeSnippet(category: "MyCategory"));

            Assert.Equal("MyCategory", snippet.CategoryName);
        }
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_OrdersByCategoryThenName()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync(MakeSnippet("Zebra",   category: "Alpha"));
            await repo.AddAsync(MakeSnippet("Apple",   category: "Beta"));
            await repo.AddAsync(MakeSnippet("Mango",   category: "Alpha"));

            var result = await repo.GetAllAsync();

            // Alpha category comes first, sorted by name within category
            Assert.Equal("Alpha", result[0].CategoryName);
            Assert.Equal("Mango", result[0].Name);
            Assert.Equal("Alpha", result[1].CategoryName);
            Assert.Equal("Zebra", result[1].Name);

            // Beta follows Alpha
            Assert.Equal("Beta",  result[2].CategoryName);
            Assert.Equal("Apple", result[2].Name);
        }
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllSnippets_WithoutSeparators()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync(MakeSnippet("A", category: "C1"));
            await repo.AddAsync(MakeSnippet("B", category: "C2"));

            var all = await repo.GetAllAsync();

            Assert.Equal(2, all.Count);
            Assert.All(all, s => Assert.NotNull(s.Name));
        }
    }

    // ── GetCategoriesAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task GetCategoriesAsync_ReturnsDistinctSortedCategories()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync(MakeSnippet("S1", category: "Zebra"));
            await repo.AddAsync(MakeSnippet("S2", category: "Alpha"));
            await repo.AddAsync(MakeSnippet("S3", category: "Alpha"));

            var cats = await repo.GetCategoriesAsync();

            Assert.Equal(["Alpha", "Zebra"], cats);
        }
    }

    [Fact]
    public async Task GetCategoriesAsync_ExcludesNullCategories()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.AddAsync(MakeSnippet("S1", category: null));
            await repo.AddAsync(MakeSnippet("S2", category: "Named"));

            var cats = await repo.GetCategoriesAsync();

            Assert.DoesNotContain(null, cats!);
            Assert.Single(cats);
            Assert.Equal("Named", cats[0]);
        }
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_PersistsChanges()
    {
        var (repo, db) = Create();
        using (db)
        {
            var snippet = await repo.AddAsync(MakeSnippet("Original", category: "OldCat"));
            snippet.Name         = "Updated";
            snippet.CategoryName = "NewCat";
            snippet.Code         = "new code";
            await repo.UpdateAsync(snippet);

            var all = await repo.GetAllAsync();
            var updated = Assert.Single(all);
            Assert.Equal("Updated", updated.Name);
            Assert.Equal("NewCat",  updated.CategoryName);
            Assert.Equal("new code", updated.Code);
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
