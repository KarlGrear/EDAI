using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EDAI.Data.Repositories;

public class CodeSnippetRepository : ICodeSnippetRepository
{
    private readonly IDbContextFactory<EdaiDbContext> _contextFactory;
    private bool _seeded = false;

    public CodeSnippetRepository(IDbContextFactory<EdaiDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task SeedAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await SeedDefaultsIfEmptyAsync(context);
    }

    public async Task<List<CodeSnippetModel>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.CodeSnippets
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Id)
            .Select(e => new CodeSnippetModel
            {
                Id = e.Id,
                Name = e.Name,
                Code = e.Code,
                SortOrder = e.SortOrder,
                ItemType = (CodeSnippetItemType)e.ItemType,
                IsExpanded = e.IsExpanded
            })
            .ToListAsync();
    }

    public async Task<CodeSnippetModel> AddAsync(CodeSnippetModel model)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var maxSortOrder = await context.CodeSnippets.MaxAsync(s => (int?)s.SortOrder) ?? 0;

        var entity = new CodeSnippetEntity
        {
            Name = model.Name,
            Code = model.Code,
            SortOrder = maxSortOrder + 1,
            ItemType = (int)model.ItemType,
            IsExpanded = model.IsExpanded
        };

        context.CodeSnippets.Add(entity);
        await context.SaveChangesAsync();

        model.Id = entity.Id;
        model.SortOrder = entity.SortOrder;
        return model;
    }

    public async Task UpdateAsync(CodeSnippetModel model)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var entity = await context.CodeSnippets.FindAsync(model.Id);

        if (entity == null) return;

        entity.Name = model.Name;
        entity.Code = model.Code;
        entity.SortOrder = model.SortOrder;
        entity.ItemType = (int)model.ItemType;
        entity.IsExpanded = model.IsExpanded;

        context.CodeSnippets.Update(entity);
        await context.SaveChangesAsync();
    }

    public async Task UpdateSortOrdersAsync(IEnumerable<CodeSnippetModel> models)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var ids = models.Select(m => m.Id).ToList();
        var entities = await context.CodeSnippets.Where(e => ids.Contains(e.Id)).ToListAsync();
        var lookup = models.ToDictionary(m => m.Id);

        foreach (var entity in entities)
        {
            if (lookup.TryGetValue(entity.Id, out var model))
                entity.SortOrder = model.SortOrder;
        }

        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var entity = await context.CodeSnippets.FindAsync(id);

        if (entity == null) return;

        context.CodeSnippets.Remove(entity);
        await context.SaveChangesAsync();
    }

    private async Task SeedDefaultsIfEmptyAsync(EdaiDbContext context)
    {
        if (_seeded) return;

        var count = await context.CodeSnippets.CountAsync();
        if (count > 0)
        {
            _seeded = true;
            return;
        }

        var defaults = new CodeSnippetEntity[]
        {
            // Session
            Sep("Session", 1),
            Row("Read String with Default", "var value = Session?[\"myKey\"]?.GetValue<string>() ?? \"default\";", 2),
            Row("Read Int with Default", "var count = Session?[\"myKey\"]?.GetValue<int>() ?? 0;", 3),
            Row("Increment Counter", "var count = Session?[\"killCount\"]?.GetValue<int>() ?? 0;\nSetSession(\"killCount\", JsonValue.Create(count + 1));", 4),
            Row("Toggle Boolean Flag", "var current = Session?[\"myFlag\"]?.GetValue<bool>() ?? false;\nSetSession(\"myFlag\", JsonValue.Create(!current));", 5),
            Row("Store Timestamp", "SetSession(\"lastSeen\", JsonValue.Create(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));", 6),
            Row("Check Key Exists", "if (Session?[\"myKey\"] == null) return false;", 7),
            Row("Append to List", "var list = Session?[\"myList\"]?.AsArray()\n    ?.Select(n => n?.GetValue<string>() ?? \"\").ToList()\n    ?? new List<string>();\nlist.Add(\"newItem\");\nSetSession(\"myList\", JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(list)));", 8),

            // Trigger & JSON
            Sep("Trigger & JSON", 9),
            Row("Read String Field", "var system = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";", 10),
            Row("Read Numeric Field", "var bounty = Trigger?[\"TotalReward\"]?.GetValue<long>() ?? 0L;", 11),
            Row("Check Field Exists", "if (Trigger?[\"StarSystem\"] is null) return false;", 12),
            Row("Read Nested Field", "var bacta = Trigger?[\"ShipLockerBalance\"]?[\"Bacta\"]?.GetValue<int>() ?? 0;", 13),
            Row("Iterate Array Node", "foreach (var node in Trigger?[\"Materials\"]?.AsArray() ?? [])\n{\n    var name = node?[\"Name\"]?.GetValue<string>();\n    var count = node?[\"Count\"]?.GetValue<int>() ?? 0;\n}", 14),

            // Condition Scripts
            Sep("Condition Scripts", 15),
            Row("Field Equals Value", "return Trigger?[\"event\"]?.GetValue<string>() == \"Docked\";", 16),
            Row("Time-Based Cooldown", "var lastMs = Session?[\"lastTriggered\"]?.GetValue<long>() ?? 0L;\nvar nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();\nif (nowMs - lastMs < 60_000) return false;\nSetSession(\"lastTriggered\", JsonValue.Create(nowMs));\nreturn true;", 17),
            Row("Match Stored System", "var current = Status?[\"StarSystem\"]?.GetValue<string>();\nvar stored = Session?[\"targetSystem\"]?.GetValue<string>();\nreturn current != null && current == stored;", 18),
            Row("Check Status Flag", "// Flags: Docked=1, Landed=2, LandingGearDown=4, ShieldsUp=8, Supercruise=16\nvar flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 16) != 0; // Supercruise", 19),
            Row("Counter Threshold", "var count = Session?[\"eventCount\"]?.GetValue<int>() ?? 0;\ncount++;\nSetSession(\"eventCount\", JsonValue.Create(count));\nreturn count >= 5;", 20),

            // Process Scripts
            Sep("Process Scripts", 21),
            Row("Set Announcement", "Result.Announcement = \"Announcement text.\";", 22),
            Row("Set Display", "Result.Display = \"Display text.\";", 23),
            Row("Set Announcement & Display", "Result.Announcement = \"Announcement text.\";\nResult.Display = \"Display text.\";", 24),
            Row("Set Custom Result Field", "Result[\"systemName\"] = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";", 25),
            Row("Multi-Line Display", "var sb = new StringBuilder();\nsb.AppendLine(\"System: \" + (Status?[\"StarSystem\"]?.GetValue<string>() ?? \"\"));\nsb.AppendLine(\"Body: \" + (Status?[\"BodyName\"]?.GetValue<string>() ?? \"\"));\nResult.Display = sb.ToString().TrimEnd();", 26),

            // NavRoute
            Sep("NavRoute", 27),
            Row("Get Destination System", "var route = NavRoute?[\"Route\"]?.AsArray();\nvar dest = route?.LastOrDefault()?[\"StarSystem\"]?.GetValue<string>() ?? \"No route\";", 28),
            Row("Count Remaining Jumps", "var jumps = NavRoute?[\"Route\"]?.AsArray()?.Count ?? 0;", 29),
            Row("Get Next Hop", "var nextHop = NavRoute?[\"Route\"]?[0]?[\"StarSystem\"]?.GetValue<string>() ?? \"No route\";", 30),
            Row("NavRoute Null Guard", "if (NavRoute?[\"Route\"]?.AsArray()?.Count is not > 0) return;", 31),

            // Status
            Sep("Status", 32),
            Row("Check Landed / Docked", "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nbool landed = (flags & 2) != 0;\nbool docked = (flags & 1) != 0;", 33),
            Row("Check Supercruise", "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 16) != 0;", 34),
            Row("Check Shields Up", "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 8) != 0;", 35),
            Row("Read Fuel Levels", "var main = Status?[\"Fuel\"]?[\"FuelMain\"]?.GetValue<double>() ?? 0.0;\nvar reservoir = Status?[\"Fuel\"]?[\"FuelReservoir\"]?.GetValue<double>() ?? 0.0;", 36),
            Row("Current System & Body", "var system = Status?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";\nvar body = Status?[\"BodyName\"]?.GetValue<string>() ?? \"Unknown\";", 37),

            // Utility
            Sep("Utility", 38),
            Row("Format Credits", "var credits = Trigger?[\"TotalReward\"]?.GetValue<long>() ?? 0L;\nvar formatted = credits.ToString(\"N0\"); // e.g. \"1,234,567\"", 39),
            Row("Clamp Value", "var value = Math.Clamp(someInt, 0, 100);", 40),
            Row("Unix Timestamp to String", "var unix = Session?[\"lastSeen\"]?.GetValue<long>() ?? 0L;\nvar dt = DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime;\nvar formatted = dt.ToString(\"yyyy-MM-dd HH:mm\");", 41),
            Row("JsonArray to CSV", "var csv = string.Join(\", \",\n    Trigger?[\"Materials\"]?.AsArray()\n        .Select(n => n?[\"Name\"]?.GetValue<string>() ?? \"\")\n    ?? []);", 42),
        };

        await context.CodeSnippets.AddRangeAsync(defaults);
        await context.SaveChangesAsync();
        _seeded = true;

        static CodeSnippetEntity Sep(string name, int sortOrder) =>
            new() { Name = name, Code = "", SortOrder = sortOrder, ItemType = 1, IsExpanded = true };

        static CodeSnippetEntity Row(string name, string code, int sortOrder) =>
            new() { Name = name, Code = code, SortOrder = sortOrder, ItemType = 0, IsExpanded = true };
    }
}
