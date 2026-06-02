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
        if (await context.CodeSnippets.AnyAsync(s => s.CategoryName == "Spansh"))
            return;

        var maxSort = await context.CodeSnippets.MaxAsync(s => (int?)s.SortOrder) ?? 0;
        var next = maxSort + 1;

        var snippets = new CodeSnippetEntity[]
        {
            // Spansh
            Row("Autocomplete System", "var results = await SpanshGlobal.AutocompleteSystem(\"Sol\");\nvar first = results?.AsArray()?[0]?[\"name\"]?.GetValue<string>();", "Spansh", next++),
            Row("Nearest Populated", "var x = Status?[\"Pos\"]?[\"x\"]?.GetValue<double>() ?? 0.0;\nvar y = Status?[\"Pos\"]?[\"y\"]?.GetValue<double>() ?? 0.0;\nvar z = Status?[\"Pos\"]?[\"z\"]?.GetValue<double>() ?? 0.0;\nvar nearest = await SpanshGlobal.NearestPopulated(x, y, z);\nvar name = nearest?[\"system\"]?[\"name\"]?.GetValue<string>();", "Spansh", next++),
            Row("Neutron Route", "var route = await SpanshGlobal.NeutronRoute(\"Sol\", \"Colonia\");\nvar jumps = route?[\"jumps\"]?.GetValue<int>() ?? 0;", "Spansh", next++),
            Row("Road to Riches", "var body = JsonNode.Parse(\"\"\"\n{\"reference_system\":\"Sol\",\"max_distance\":500,\"min_value\":300000,\"max_results\":10}\n\"\"\")!;\nvar result = await SpanshGlobal.RoadToRiches(body);\nvar systems = result?[\"systems\"]?.AsArray();", "Spansh", next++),
            Row("Exobiology Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"max_distance_from_route\":500,\"max_results\":10,\"species\":[]}\n\"\"\")!;\nvar result = await SpanshGlobal.ExobiologyRoute(body);", "Spansh", next++),
            Row("Fleet Carrier Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"ending_system\":\"Colonia\",\"carrier_fuel\":1000,\"used_capacity\":0}\n\"\"\")!;\nvar result = await SpanshGlobal.FleetCarrierRoute(body);\nvar jumps = result?[\"result\"]?[\"jumps\"]?.AsArray();", "Spansh", next++),
            Row("Tourist Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"range\":10,\"systems\":[]}\n\"\"\")!;\nvar result = await SpanshGlobal.TouristRoute(body);", "Spansh", next++),
            Row("Ammonia World Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"radius\":500,\"max_results\":5}\n\"\"\")!;\nvar result = await SpanshGlobal.AmmoniaRoute(body);\nvar count = result?[\"results\"]?.AsArray()?.Count ?? 0;", "Spansh", next++),
            Row("Generic Stars Route", "var body = JsonNode.Parse(\"\"\"\n{\"starting_system\":\"Sol\",\"range\":10,\"max_results\":10,\"spectral_classes\":[\"A\",\"B\"]}\n\"\"\")!;\nvar result = await SpanshGlobal.GenericStarsRoute(body);", "Spansh", next++),
            Row("Search Systems", "var body = JsonNode.Parse(\"\"\"\n{\"filters\":{\"allegiance\":{\"value\":[\"Federation\"]}},\"sort\":[{\"distance\":{\"direction\":\"asc\"}}],\"size\":10,\"page\":0,\"reference_system\":\"Sol\"}\n\"\"\")!;\nvar result = await SpanshGlobal.SearchSystems(body);\nvar systems = result?[\"results\"]?.AsArray();", "Spansh", next++),
            Row("Search Bodies", "var body = JsonNode.Parse(\"\"\"\n{\"filters\":{\"subtype\":{\"value\":[\"Ammonia world\"]}},\"sort\":[{\"distance\":{\"direction\":\"asc\"}}],\"size\":10,\"page\":0,\"reference_system\":\"Sol\"}\n\"\"\")!;\nvar result = await SpanshGlobal.SearchBodies(body);", "Spansh", next++),
            Row("Search Stations", "var body = JsonNode.Parse(\"\"\"\n{\"filters\":{\"has_large_pad\":{\"value\":true}},\"sort\":[{\"distance\":{\"direction\":\"asc\"}}],\"size\":10,\"page\":0,\"reference_system\":\"Sol\"}\n\"\"\")!;\nvar result = await SpanshGlobal.SearchStations(body);", "Spansh", next++),

            // EDSM
            Row("Get System Info", "var system = await EdsmGlobal.GetSystem(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar allegiance = system?[\"information\"]?[\"allegiance\"]?.GetValue<string>();", "EDSM", next++),
            Row("Get Sphere Systems", "var currentSystem = Status?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\";\nvar nearby = await EdsmGlobal.GetSphereSystems(currentSystem, 20);\nvar count = nearby?.AsArray()?.Count ?? 0;", "EDSM", next++),
            Row("Get Cube Systems", "var cube = await EdsmGlobal.GetCubeSystems(\"Sol\", 100);\nvar systems = cube?.AsArray();", "EDSM", next++),
            Row("Get System Bodies", "var bodies = await EdsmGlobal.GetBodies(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar bodyList = bodies?[\"bodies\"]?.AsArray();", "EDSM", next++),
            Row("Get Estimated Value", "var value = await EdsmGlobal.GetEstimatedValue(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar estimated = value?[\"estimatedValue\"]?.GetValue<long>() ?? 0L;", "EDSM", next++),
            Row("Get System Stations", "var stations = await EdsmGlobal.GetStations(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar stationList = stations?[\"stations\"]?.AsArray();", "EDSM", next++),
            Row("Get System Factions", "var factions = await EdsmGlobal.GetFactions(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar controlling = factions?[\"controllingFaction\"]?[\"name\"]?.GetValue<string>();", "EDSM", next++),
            Row("Get System Traffic", "var traffic = await EdsmGlobal.GetTraffic(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar total = traffic?[\"traffic\"]?[\"total\"]?.GetValue<int>() ?? 0;", "EDSM", next++),
            Row("Get System Deaths", "var deaths = await EdsmGlobal.GetDeaths(Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\");\nvar total = deaths?[\"deaths\"]?[\"total\"]?.GetValue<int>() ?? 0;", "EDSM", next++),
            Row("Get Commander Position", "var cmdrName = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\";\nvar apiKey = AppVars.GetValueOrDefault(\"EDSM_API_KEY\") ?? \"\";\nvar pos = await EdsmGlobal.GetCommanderPosition(cmdrName, apiKey);\nvar system = pos?[\"system\"]?.GetValue<string>();", "EDSM", next++),
            Row("Get Commander Credits", "var cmdrName = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\";\nvar apiKey = AppVars.GetValueOrDefault(\"EDSM_API_KEY\") ?? \"\";\nvar credits = await EdsmGlobal.GetCommanderCredits(cmdrName, apiKey);\nvar balance = credits?.AsArray()?[0]?[\"credits\"]?.GetValue<long>() ?? 0L;", "EDSM", next++),
            Row("Get Position From Logs", "var cmdrName = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\";\nvar apiKey = AppVars.GetValueOrDefault(\"EDSM_API_KEY\") ?? \"\";\nvar logs = await EdsmGlobal.GetPositionFromLogs(cmdrName, apiKey);\nvar lastSystem = logs?[\"system\"]?.GetValue<string>();", "EDSM", next++),

            // Inara
            Row("Get Commander Profile", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getCommanderProfile\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"), [\"eventData\"] = new JsonObject { [\"searchName\"] = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\" } }\n};\nvar result = await InaraGlobal.Post(events, AppVars);\nvar profile = result?[\"events\"]?.AsArray()?[0]?[\"eventData\"];", "Inara", next++),
            Row("Get Commander Squadron", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getCommanderSquadron\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"), [\"eventData\"] = new JsonObject { [\"searchName\"] = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\" } }\n};\nvar result = await InaraGlobal.Post(events, AppVars);", "Inara", next++),
            Row("Get Commander Fleet Carrier", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getCommanderFleetCarrier\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"), [\"eventData\"] = new JsonObject { [\"searchName\"] = AppVars.GetValueOrDefault(\"EDSM_COMMANDER_NAME\") ?? \"\" } }\n};\nvar result = await InaraGlobal.Post(events, AppVars);", "Inara", next++),
            Row("Get Community Goals", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getCommunityGoals\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"), [\"eventData\"] = new JsonObject() }\n};\nvar result = await InaraGlobal.Post(events, AppVars);\nvar goals = result?[\"events\"]?.AsArray()?[0]?[\"eventData\"]?.AsArray();", "Inara", next++),
            Row("Get Station Market", "var stationName = Trigger?[\"StationName\"]?.GetValue<string>() ?? \"\";\nvar systemName = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"\";\nvar events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getStationMarket\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"),\n        [\"eventData\"] = new JsonObject { [\"stationName\"] = stationName, [\"systemName\"] = systemName } }\n};\nvar result = await InaraGlobal.Post(events, AppVars);", "Inara", next++),
            Row("Get Station Shipyard", "var stationName = Trigger?[\"StationName\"]?.GetValue<string>() ?? \"\";\nvar systemName = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"\";\nvar events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getStationShipyard\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"),\n        [\"eventData\"] = new JsonObject { [\"stationName\"] = stationName, [\"systemName\"] = systemName } }\n};\nvar result = await InaraGlobal.Post(events, AppVars);", "Inara", next++),
            Row("Get Station Outfitting", "var stationName = Trigger?[\"StationName\"]?.GetValue<string>() ?? \"\";\nvar systemName = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"\";\nvar events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getStationOutfitting\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"),\n        [\"eventData\"] = new JsonObject { [\"stationName\"] = stationName, [\"systemName\"] = systemName } }\n};\nvar result = await InaraGlobal.Post(events, AppVars);", "Inara", next++),
            Row("Get Systems", "var events = new JsonArray {\n    new JsonObject { [\"eventName\"] = \"getSystems\", [\"eventTimestamp\"] = DateTime.UtcNow.ToString(\"o\"),\n        [\"eventData\"] = new JsonArray { Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Sol\" } }\n};\nvar result = await InaraGlobal.Post(events, AppVars);\nvar systems = result?[\"events\"]?.AsArray()?[0]?[\"eventData\"]?.AsArray();", "Inara", next++),
        };

        await context.CodeSnippets.AddRangeAsync(snippets);
        await context.SaveChangesAsync();
    }

    public async Task SeedGameInputSnippetsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        if (await context.CodeSnippets.AnyAsync(s => s.CategoryName == "Game Input"))
            return;

        var maxSort = await context.CodeSnippets.MaxAsync(s => (int?)s.SortOrder) ?? 0;
        var next = maxSort + 1;

        var snippets = new CodeSnippetEntity[]
        {
            Row("Press Key",
                "// Requires: Allow Game Input permission\n" +
                "await Input.Press(\"Key_Space\");",
                "Game Input", next++),
            Row("Hold Key",
                "// Hold a key down for a duration (milliseconds)\n" +
                "await Input.Hold(\"Key_Space\", durationMs: 500);",
                "Game Input", next++),
            Row("Key Sequence",
                "// Press a sequence of keys with waits between\n" +
                "await Input.Press(\"Key_T\");\n" +
                "await Input.Wait(200);\n" +
                "await Input.Press(\"Key_UpArrow\");\n" +
                "await Input.Wait(100);",
                "Game Input", next++),
            Row("Press Binding",
                "// Fire using the player's configured ED binding\n" +
                "await Input.PressBinding(\"PrimaryFire\");",
                "Game Input", next++),
            Row("Hold Binding",
                "// Hold a binding for a duration (milliseconds)\n" +
                "await Input.HoldBinding(\"PrimaryFire\", durationMs: 2000);",
                "Game Input", next++),
            Row("Read Clipboard",
                "var text = Input.GetClipboard();\n" +
                "Result.Display = $\"Clipboard: {text}\";",
                "Game Input", next++),
            Row("Set Clipboard + Paste",
                "// Write text to clipboard then paste into focused field\n" +
                "await Input.SetClipboard(\"Hello, ARIA here!\");\n" +
                "await Input.Wait(50);\n" +
                "await Input.Paste();",
                "Game Input", next++),
            Row("Await Journal Event",
                "// Register BEFORE the input that triggers the event\n" +
                "var waiter = Journal.WhenNext(\"FSDJump\", timeoutMs: 30000);\n" +
                "await Input.PressBinding(\"HyperSuperCombination\");\n" +
                "var evt = await waiter;\n" +
                "if (evt != null)\n" +
                "    Result.Announcement = $\"Arrived at {evt[\\\"StarSystem\\\"]?.GetValue<string>()}\";",
                "Game Input", next++),
        };

        await context.CodeSnippets.AddRangeAsync(snippets);
        await context.SaveChangesAsync();
    }

    public async Task SeedEventHistorySnippetsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        if (await context.CodeSnippets.AnyAsync(s => s.CategoryName == "Event History"))
            return;

        var maxSort = await context.CodeSnippets.MaxAsync(s => (int?)s.SortOrder) ?? 0;
        var next = maxSort + 1;

        var snippets = new CodeSnippetEntity[]
        {
            Row("First Event of Type",
                "var first = EventHistory.FirstOrDefault(n =>\n" +
                "    n?[\"event\"]?.GetValue<string>() == \"FSDJump\");\n" +
                "var system = first?[\"StarSystem\"]?.GetValue<string>() ?? \"None\";",
                "Event History", next++),
            Row("Last Event of Type",
                "var last = EventHistory.LastOrDefault(n =>\n" +
                "    n?[\"event\"]?.GetValue<string>() == \"FSSSignalDiscovered\");",
                "Event History", next++),
            Row("All Events of Type",
                "var jumps = EventHistory\n" +
                "    .Where(n => n?[\"event\"]?.GetValue<string>() == \"FSDJump\")\n" +
                "    .ToList();",
                "Event History", next++),
            Row("Count Events of Type",
                "var count = EventHistory.Count(n =>\n" +
                "    n?[\"event\"]?.GetValue<string>() == \"FSSSignalDiscovered\");",
                "Event History", next++),
            Row("Check Event Occurred",
                "var hasScanned = EventHistory.Any(n =>\n" +
                "    n?[\"event\"]?.GetValue<string>() == \"FSSDiscoveryScan\");",
                "Event History", next++),
            Row("Events Since Trigger",
                "var triggerTime = Trigger?[\"timestamp\"]?.GetValue<DateTime>() ?? DateTime.MinValue;\n" +
                "var since = EventHistory\n" +
                "    .Where(n => n?[\"timestamp\"]?.GetValue<DateTime>() > triggerTime)\n" +
                "    .ToList();",
                "Event History", next++),
            Row("Events in Last N Minutes",
                "var cutoff = DateTime.UtcNow.AddMinutes(-10);\n" +
                "var recent = EventHistory\n" +
                "    .Where(n => n?[\"timestamp\"]?.GetValue<DateTime>() > cutoff)\n" +
                "    .ToList();",
                "Event History", next++),
            Row("Time Since Last Event",
                "var last = EventHistory.LastOrDefault(n =>\n" +
                "    n?[\"event\"]?.GetValue<string>() == \"FSDJump\");\n" +
                "var ts = last?[\"timestamp\"]?.GetValue<DateTime>() ?? DateTime.UtcNow;\n" +
                "var minutes = (int)(DateTime.UtcNow - ts).TotalMinutes;",
                "Event History", next++),
            Row("Event Before Trigger",
                "var triggerTime = Trigger?[\"timestamp\"]?.GetValue<DateTime>() ?? DateTime.MaxValue;\n" +
                "var before = EventHistory\n" +
                "    .LastOrDefault(n => n?[\"timestamp\"]?.GetValue<DateTime>() < triggerTime);",
                "Event History", next++),
            Row("Systems Visited",
                "var systems = EventHistory\n" +
                "    .Where(n => n?[\"event\"]?.GetValue<string>() == \"FSDJump\")\n" +
                "    .Select(n => n?[\"StarSystem\"]?.GetValue<string>() ?? \"\")\n" +
                "    .Where(s => !string.IsNullOrEmpty(s))\n" +
                "    .Distinct()\n" +
                "    .ToList();",
                "Event History", next++),
        };

        await context.CodeSnippets.AddRangeAsync(snippets);
        await context.SaveChangesAsync();
    }

    public async Task<List<CodeSnippetModel>> GetAllAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.CodeSnippets
            .OrderBy(s => s.CategoryName)
            .ThenBy(s => s.Name)
            .Select(e => new CodeSnippetModel
            {
                Id           = e.Id,
                Name         = e.Name,
                Code         = e.Code,
                SortOrder    = e.SortOrder,
                CategoryName = e.CategoryName,
            })
            .ToListAsync();
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.CodeSnippets
            .Where(s => s.CategoryName != null)
            .Select(s => s.CategoryName!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<CodeSnippetModel> AddAsync(CodeSnippetModel model)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var maxSortOrder = await context.CodeSnippets.MaxAsync(s => (int?)s.SortOrder) ?? 0;

        var entity = new CodeSnippetEntity
        {
            Name         = model.Name,
            Code         = model.Code,
            SortOrder    = maxSortOrder + 1,
            CategoryName = model.CategoryName,
        };

        context.CodeSnippets.Add(entity);
        await context.SaveChangesAsync();

        model.Id        = entity.Id;
        model.SortOrder = entity.SortOrder;
        return model;
    }

    public async Task UpdateAsync(CodeSnippetModel model)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var entity = await context.CodeSnippets.FindAsync(model.Id);

        if (entity == null) return;

        entity.Name         = model.Name;
        entity.Code         = model.Code;
        entity.SortOrder    = model.SortOrder;
        entity.CategoryName = model.CategoryName;

        context.CodeSnippets.Update(entity);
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

        var defaults = new List<CodeSnippetEntity>
        {
            // Session
            Row("Read String with Default", "var value = Session?[\"myKey\"]?.GetValue<string>() ?? \"default\";", "Session", 1),
            Row("Read Int with Default", "var count = Session?[\"myKey\"]?.GetValue<int>() ?? 0;", "Session", 2),
            Row("Increment Counter", "var count = Session?[\"killCount\"]?.GetValue<int>() ?? 0;\nSetSession(\"killCount\", JsonValue.Create(count + 1));", "Session", 3),
            Row("Toggle Boolean Flag", "var current = Session?[\"myFlag\"]?.GetValue<bool>() ?? false;\nSetSession(\"myFlag\", JsonValue.Create(!current));", "Session", 4),
            Row("Store Timestamp", "SetSession(\"lastSeen\", JsonValue.Create(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));", "Session", 5),
            Row("Check Key Exists", "if (Session?[\"myKey\"] == null) return false;", "Session", 6),
            Row("Append to List", "var list = Session?[\"myList\"]?.AsArray()\n    ?.Select(n => n?.GetValue<string>() ?? \"\").ToList()\n    ?? new List<string>();\nlist.Add(\"newItem\");\nSetSession(\"myList\", JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(list)));", "Session", 7),

            // Trigger & JSON
            Row("Read String Field", "var system = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";", "Trigger & JSON", 8),
            Row("Read Numeric Field", "var bounty = Trigger?[\"TotalReward\"]?.GetValue<long>() ?? 0L;", "Trigger & JSON", 9),
            Row("Check Field Exists", "if (Trigger?[\"StarSystem\"] is null) return false;", "Trigger & JSON", 10),
            Row("Read Nested Field", "var bacta = Trigger?[\"ShipLockerBalance\"]?[\"Bacta\"]?.GetValue<int>() ?? 0;", "Trigger & JSON", 11),
            Row("Iterate Array Node", "foreach (var node in Trigger?[\"Materials\"]?.AsArray() ?? [])\n{\n    var name = node?[\"Name\"]?.GetValue<string>();\n    var count = node?[\"Count\"]?.GetValue<int>() ?? 0;\n}", "Trigger & JSON", 12),

            // Condition Scripts
            Row("Field Equals Value", "return Trigger?[\"event\"]?.GetValue<string>() == \"Docked\";", "Condition Scripts", 13),
            Row("Time-Based Cooldown", "var lastMs = Session?[\"lastTriggered\"]?.GetValue<long>() ?? 0L;\nvar nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();\nif (nowMs - lastMs < 60_000) return false;\nSetSession(\"lastTriggered\", JsonValue.Create(nowMs));\nreturn true;", "Condition Scripts", 14),
            Row("Match Stored System", "var current = Status?[\"StarSystem\"]?.GetValue<string>();\nvar stored = Session?[\"targetSystem\"]?.GetValue<string>();\nreturn current != null && current == stored;", "Condition Scripts", 15),
            Row("Check Status Flag", "// Flags: Docked=1, Landed=2, LandingGearDown=4, ShieldsUp=8, Supercruise=16\nvar flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 16) != 0; // Supercruise", "Condition Scripts", 16),
            Row("Counter Threshold", "var count = Session?[\"eventCount\"]?.GetValue<int>() ?? 0;\ncount++;\nSetSession(\"eventCount\", JsonValue.Create(count));\nreturn count >= 5;", "Condition Scripts", 17),

            // Process Scripts
            Row("Set Announcement", "Result.Announcement = \"Announcement text.\";", "Process Scripts", 18),
            Row("Set Display", "Result.Display = \"Display text.\";", "Process Scripts", 19),
            Row("Set Announcement & Display", "Result.Announcement = \"Announcement text.\";\nResult.Display = \"Display text.\";", "Process Scripts", 20),
            Row("Set Custom Result Field", "Result[\"systemName\"] = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";", "Process Scripts", 21),
            Row("Multi-Line Display", "var sb = new StringBuilder();\nsb.AppendLine(\"System: \" + (Status?[\"StarSystem\"]?.GetValue<string>() ?? \"\"));\nsb.AppendLine(\"Body: \" + (Status?[\"BodyName\"]?.GetValue<string>() ?? \"\"));\nResult.Display = sb.ToString().TrimEnd();", "Process Scripts", 22),

            // NavRoute
            Row("Get Destination System", "var route = NavRoute?[\"Route\"]?.AsArray();\nvar dest = route?.LastOrDefault()?[\"StarSystem\"]?.GetValue<string>() ?? \"No route\";", "NavRoute", 23),
            Row("Count Remaining Jumps", "var jumps = NavRoute?[\"Route\"]?.AsArray()?.Count ?? 0;", "NavRoute", 24),
            Row("Get Next Hop", "var nextHop = NavRoute?[\"Route\"]?[0]?[\"StarSystem\"]?.GetValue<string>() ?? \"No route\";", "NavRoute", 25),
            Row("NavRoute Null Guard", "if (NavRoute?[\"Route\"]?.AsArray()?.Count is not > 0) return;", "NavRoute", 26),

            // Status
            Row("Check Landed / Docked", "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nbool landed = (flags & 2) != 0;\nbool docked = (flags & 1) != 0;", "Status", 27),
            Row("Check Supercruise", "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 16) != 0;", "Status", 28),
            Row("Check Shields Up", "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 8) != 0;", "Status", 29),
            Row("Read Fuel Levels", "var main = Status?[\"Fuel\"]?[\"FuelMain\"]?.GetValue<double>() ?? 0.0;\nvar reservoir = Status?[\"Fuel\"]?[\"FuelReservoir\"]?.GetValue<double>() ?? 0.0;", "Status", 30),
            Row("Current System & Body", "var system = Status?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";\nvar body = Status?[\"BodyName\"]?.GetValue<string>() ?? \"Unknown\";", "Status", 31),

            // Utility
            Row("Format Credits", "var credits = Trigger?[\"TotalReward\"]?.GetValue<long>() ?? 0L;\nvar formatted = credits.ToString(\"N0\"); // e.g. \"1,234,567\"", "Utility", 32),
            Row("Clamp Value", "var value = Math.Clamp(someInt, 0, 100);", "Utility", 33),
            Row("Unix Timestamp to String", "var unix = Session?[\"lastSeen\"]?.GetValue<long>() ?? 0L;\nvar dt = DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime;\nvar formatted = dt.ToString(\"yyyy-MM-dd HH:mm\");", "Utility", 34),
            Row("JsonArray to CSV", "var csv = string.Join(\", \",\n    Trigger?[\"Materials\"]?.AsArray()\n        .Select(n => n?[\"Name\"]?.GetValue<string>() ?? \"\")\n    ?? []);", "Utility", 35),
        };

        await context.CodeSnippets.AddRangeAsync(defaults);
        await context.SaveChangesAsync();
        _seeded = true;
    }

    private static CodeSnippetEntity Row(string name, string code, string category, int sortOrder) =>
        new() { Name = name, Code = code, CategoryName = category, SortOrder = sortOrder };
}
