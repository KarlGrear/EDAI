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

    public async Task SeedApiSnippetsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        if (await context.CodeSnippets.AnyAsync(s => s.Name == "Spansh" && s.ItemType == 1))
            return;

        var maxSort = await context.CodeSnippets.MaxAsync(s => (int?)s.SortOrder) ?? 42;
        var next = maxSort + 1;

        var snippets = new CodeSnippetEntity[]
        {
            // Spansh
            Sep("Spansh", next++),
            Row("Autocomplete System", "var results = Spansh.AutocompleteSystem(\"Sol\");\nvar first = results?.AsArray()?[0]?[\"name\"]?.GetValue<string>();", next++),
            Row("Nearest Populated", "var x = Status?[\"Pos\"]?[\"x\"]?.GetValue<double>() ?? 0.0;\nvar y = Status?[\"Pos\"]?[\"y\"]?.GetValue<double>() ?? 0.0;\nvar z = Status?[\"Pos\"]?[\"z\"]?.GetValue<double>() ?? 0.0;\nvar nearest = Spansh.NearestPopulated(x, y, z);\nvar name = nearest?[\"system\"]?[\"name\"]?.GetValue<string>();", next++),
            Row("Neutron Route", "var route = Spansh.NeutronRoute(\"Sol\", \"Colonia\");\nvar jumps = route?[\"jumps\"]?.GetValue<int>() ?? 0;", next++),
            Row("Road to Riches", "var body = JsonNode.Parse(\"\"\"\n{\"reference_system\":\"Sol\",\"max_distance\":500,\"min_value\":300000,\"max_results\":10}\n\"\"\")!;\nvar result = Spansh.RoadToRiches(body);\nvar systems = result?[\"systems\"]?.AsArray();", next++),
            Row("Exobiology Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"max_distance_from_route\":500,\"max_results\":10,\"species\":[]}\n\"\"\")!;\nvar result = Spansh.ExobiologyRoute(body);", next++),
            Row("Fleet Carrier Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"ending_system\":\"Colonia\",\"carrier_fuel\":1000,\"used_capacity\":0}\n\"\"\")!;\nvar result = Spansh.FleetCarrierRoute(body);\nvar jumps = result?[\"result\"]?[\"jumps\"]?.AsArray();", next++),
            Row("Tourist Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"range\":10,\"systems\":[]}\n\"\"\")!;\nvar result = Spansh.TouristRoute(body);", next++),
            Row("Ammonia World Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"radius\":500,\"max_results\":5}\n\"\"\")!;\nvar result = Spansh.AmmoniaRoute(body);\nvar count = result?[\"results\"]?.AsArray()?.Count ?? 0;", next++),
            Row("Generic Stars Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"range\":10,\"max_results\":10,\"spectral_classes\":[\"A\",\"B\"]}\n\"\"\")!;\nvar result = Spansh.GenericStarsRoute(body);", next++),
            Row("Search Systems", "var body = JsonNode.Parse(\"\"\"\n{\"filters\":{\"allegiance\":{\"value\":[\"Federation\"]}},\"sort\":[{\"distance\":{\"direction\":\"asc\"}}],\"size\":10,\"page\":0,\"reference_system\":\"Sol\"}\n\"\"\")!;\nvar result = Spansh.SearchSystems(body);\nvar systems = result?[\"results\"]?.AsArray();", next++),
            Row("Search Bodies", "var body = JsonNode.Parse(\"\"\"\n{\"filters\":{\"subtype\":{\"value\":[\"Ammonia world\"]}},\"sort\":[{\"distance\":{\"direction\":\"asc\"}}],\"size\":10,\"page\":0,\"reference_system\":\"Sol\"}\n\"\"\")!;\nvar result = Spansh.SearchBodies(body);", next++),
            Row("Search Stations", "var body = JsonNode.Parse(\"\"\"\n{\"filters\":{\"has_large_pad\":{\"value\":true}},\"sort\":[{\"distance\":{\"direction\":\"asc\"}}],\"size\":10,\"page\":0,\"reference_system\":\"Sol\"}\n\"\"\")!;\nvar result = Spansh.SearchStations(body);", next++),

            // EDSM
            Sep("EDSM", next++),
            Row("Get System Info", "var system = Edsm.GetSystem(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar allegiance = system?[\"information\"]?[\"allegiance\"]?.GetValue<string>();", next++),
            Row("Get Sphere Systems", "var currentSystem = Status?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\";\nvar nearby = Edsm.GetSphereSystems(currentSystem, 20);\nvar count = nearby?.AsArray()?.Count ?? 0;", next++),
            Row("Get Cube Systems", "var cube = Edsm.GetCubeSystems(\"Sol\", 100);\nvar systems = cube?.AsArray();", next++),
            Row("Get System Bodies", "var bodies = Edsm.GetBodies(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar bodyList = bodies?[\"bodies\"]?.AsArray();", next++),
            Row("Get Estimated Value", "var value = Edsm.GetEstimatedValue(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar estimated = value?[\"estimatedValue\"]?.GetValue<long>() ?? 0L;", next++),
            Row("Get System Stations", "var stations = Edsm.GetStations(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar stationList = stations?[\"stations\"]?.AsArray();", next++),
            Row("Get System Factions", "var factions = Edsm.GetFactions(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar controlling = factions?[\"controllingFaction\"]?[\"name\"]?.GetValue<string>();", next++),
            Row("Get System Traffic", "var traffic = Edsm.GetTraffic(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar total = traffic?[\"traffic\"]?[\"total\"]?.GetValue<int>() ?? 0;", next++),
            Row("Get System Deaths", "var deaths = Edsm.GetDeaths(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar total = deaths?[\"deaths\"]?[\"total\"]?.GetValue<int>() ?? 0;", next++),
            Row("Get Commander Position", "var cmdrName = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\";\nvar apiKey = AppVars.GetValueOrDefault(\"EDSM_API_KEY\") ?? \"\";\nvar pos = Edsm.GetCommanderPosition(cmdrName, apiKey);\nvar system = pos?[\"system\"]?.GetValue<string>();", next++),
            Row("Get Commander Credits", "var cmdrName = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\";\nvar apiKey = AppVars.GetValueOrDefault(\"EDSM_API_KEY\") ?? \"\";\nvar credits = Edsm.GetCommanderCredits(cmdrName, apiKey);\nvar balance = credits?.AsArray()?[0]?[\"credits\"]?.GetValue<long>() ?? 0L;", next++),
            Row("Get Position From Logs", "var cmdrName = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\";\nvar apiKey = AppVars.GetValueOrDefault(\"EDSM_API_KEY\") ?? \"\";\nvar logs = Edsm.GetPositionFromLogs(cmdrName, apiKey);\nvar lastSystem = logs?[\"system\"]?.GetValue<string>();", next++),

            // Inara
            Sep("Inara", next++),
            Row("Get Commander Profile", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getCommanderProfile\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"), [\"eventData\"] = new JsonObject { [\"searchName\"] = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\" } }\n};\nvar result = Inara.Post(events, JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(AppVars)));\nvar profile = result?[\"events\"]?.AsArray()?[0]?[\"eventData\"];", next++),
            Row("Get Commander Squadron", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getCommanderSquadron\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"), [\"eventData\"] = new JsonObject { [\"searchName\"] = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\" } }\n};\nvar result = Inara.Post(events, JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(AppVars)));", next++),
            Row("Get Commander Fleet Carrier", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getCommanderFleetCarrier\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"), [\"eventData\"] = new JsonObject { [\"searchName\"] = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\" } }\n};\nvar result = Inara.Post(events, JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(AppVars)));", next++),
            Row("Get Community Goals", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getCommunityGoals\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"), [\"eventData\"] = new JsonObject() }\n};\nvar result = Inara.Post(events, JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(AppVars)));\nvar goals = result?[\"events\"]?.AsArray()?[0]?[\"eventData\"]?.AsArray();", next++),
            Row("Get Station Market", "var stationName = Trigger?[\"StationName\"]?.GetValue<string>() ?? \"\";\nvar systemName = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"\";\nvar events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getStationMarket\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"),\n        [\"eventData\"] = new JsonObject { [\"stationName\"] = stationName, [\"systemName\"] = systemName } }\n};\nvar result = Inara.Post(events, JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(AppVars)));", next++),
            Row("Get Station Shipyard", "var stationName = Trigger?[\"StationName\"]?.GetValue<string>() ?? \"\";\nvar systemName = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"\";\nvar events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getStationShipyard\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"),\n        [\"eventData\"] = new JsonObject { [\"stationName\"] = stationName, [\"systemName\"] = systemName } }\n};\nvar result = Inara.Post(events, JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(AppVars)));", next++),
            Row("Get Station Outfitting", "var stationName = Trigger?[\"StationName\"]?.GetValue<string>() ?? \"\";\nvar systemName = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"\";\nvar events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getStationOutfitting\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"),\n        [\"eventData\"] = new JsonObject { [\"stationName\"] = stationName, [\"systemName\"] = systemName } }\n};\nvar result = Inara.Post(events, JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(AppVars)));", next++),
            Row("Get Systems", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getSystems\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"),\n        [\"eventData\"] = new JsonArray { Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\" } }\n};\nvar result = Inara.Post(events, JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(AppVars)));\nvar systems = result?[\"events\"]?.AsArray()?[0]?[\"eventData\"]?.AsArray();", next++),
        };

        await context.CodeSnippets.AddRangeAsync(snippets);
        await context.SaveChangesAsync();

        static CodeSnippetEntity Sep(string name, int sortOrder) =>
            new() { Name = name, Code = "", SortOrder = sortOrder, ItemType = 1, IsExpanded = true };

        static CodeSnippetEntity Row(string name, string code, int sortOrder) =>
            new() { Name = name, Code = code, SortOrder = sortOrder, ItemType = 0, IsExpanded = true };
    }

    public async Task SeedGameInputSnippetsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        if (await context.CodeSnippets.AnyAsync(s => s.Name == "Game Input" && s.ItemType == 1))
            return;

        var maxSort = await context.CodeSnippets.MaxAsync(s => (int?)s.SortOrder) ?? 0;
        var next = maxSort + 1;

        var snippets = new CodeSnippetEntity[]
        {
            Sep("Game Input", next++),
            Row("Press Key",
                "// Requires: Allow Game Input permission\n" +
                "await Input.Press(\"Key_Space\");",
                next++),
            Row("Hold Key",
                "// Hold a key down for a duration (milliseconds)\n" +
                "await Input.Hold(\"Key_Space\", durationMs: 500);",
                next++),
            Row("Key Sequence",
                "// Press a sequence of keys with waits between\n" +
                "await Input.Press(\"Key_T\");\n" +
                "await Input.Wait(200);\n" +
                "await Input.Press(\"Key_UpArrow\");\n" +
                "await Input.Wait(100);",
                next++),
            Row("Press Binding",
                "// Fire using the player's configured ED binding\n" +
                "await Input.PressBinding(\"PrimaryFire\");",
                next++),
            Row("Hold Binding",
                "// Hold a binding for a duration (milliseconds)\n" +
                "await Input.HoldBinding(\"PrimaryFire\", durationMs: 2000);",
                next++),
            Row("Read Clipboard",
                "var text = Input.GetClipboard();\n" +
                "Result.Display = $\"Clipboard: {text}\";",
                next++),
            Row("Set Clipboard + Paste",
                "// Write text to clipboard then paste into focused field\n" +
                "await Input.SetClipboard(\"Hello, ARIA here!\");\n" +
                "await Input.Wait(50);\n" +
                "await Input.Paste();",
                next++),
            Row("Await Journal Event",
                "// Register BEFORE the input that triggers the event\n" +
                "var waiter = Journal.WhenNext(\"FSDJump\", timeoutMs: 30000);\n" +
                "await Input.PressBinding(\"HyperSuperCombination\");\n" +
                "var evt = await waiter;\n" +
                "if (evt != null)\n" +
                "    Result.Announcement = $\"Arrived at {evt[\\\"StarSystem\\\"]?.GetValue<string>()}\";",
                next++),
        };

        await context.CodeSnippets.AddRangeAsync(snippets);
        await context.SaveChangesAsync();

        static CodeSnippetEntity Sep(string name, int sortOrder) =>
            new() { Name = name, Code = "", SortOrder = sortOrder, ItemType = 1, IsExpanded = true };

        static CodeSnippetEntity Row(string name, string code, int sortOrder) =>
            new() { Name = name, Code = code, SortOrder = sortOrder, ItemType = 0, IsExpanded = true };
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
