using Microsoft.EntityFrameworkCore.Migrations;

namespace EDAI.Data.Migrations;

public partial class SeedSnippetCategories : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DELETE FROM CodeSnippets;");

        // ── Session ──────────────────────────────────────────────────────────
        Sep(migrationBuilder, "Session", 1);
        Row(migrationBuilder, "Read String with Default",
            "var value = Session?[\"myKey\"]?.GetValue<string>() ?? \"default\";", 2);
        Row(migrationBuilder, "Read Int with Default",
            "var count = Session?[\"myKey\"]?.GetValue<int>() ?? 0;", 3);
        Row(migrationBuilder, "Increment Counter",
            "var count = Session?[\"killCount\"]?.GetValue<int>() ?? 0;\nSetSession(\"killCount\", JsonValue.Create(count + 1));", 4);
        Row(migrationBuilder, "Toggle Boolean Flag",
            "var current = Session?[\"myFlag\"]?.GetValue<bool>() ?? false;\nSetSession(\"myFlag\", JsonValue.Create(!current));", 5);
        Row(migrationBuilder, "Store Timestamp",
            "SetSession(\"lastSeen\", JsonValue.Create(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));", 6);
        Row(migrationBuilder, "Check Key Exists",
            "if (Session?[\"myKey\"] == null) return false;", 7);
        Row(migrationBuilder, "Append to List",
            "var list = Session?[\"myList\"]?.AsArray()\n    ?.Select(n => n?.GetValue<string>() ?? \"\").ToList()\n    ?? new List<string>();\nlist.Add(\"newItem\");\nSetSession(\"myList\", JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(list)));", 8);

        // ── Trigger & JSON ───────────────────────────────────────────────────
        Sep(migrationBuilder, "Trigger & JSON", 9);
        Row(migrationBuilder, "Read String Field",
            "var system = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";", 10);
        Row(migrationBuilder, "Read Numeric Field",
            "var bounty = Trigger?[\"TotalReward\"]?.GetValue<long>() ?? 0L;", 11);
        Row(migrationBuilder, "Check Field Exists",
            "if (Trigger?[\"StarSystem\"] is null) return false;", 12);
        Row(migrationBuilder, "Read Nested Field",
            "var bacta = Trigger?[\"ShipLockerBalance\"]?[\"Bacta\"]?.GetValue<int>() ?? 0;", 13);
        Row(migrationBuilder, "Iterate Array Node",
            "foreach (var node in Trigger?[\"Materials\"]?.AsArray() ?? [])\n{\n    var name = node?[\"Name\"]?.GetValue<string>();\n    var count = node?[\"Count\"]?.GetValue<int>() ?? 0;\n}", 14);

        // ── Condition Scripts ─────────────────────────────────────────────────
        Sep(migrationBuilder, "Condition Scripts", 15);
        Row(migrationBuilder, "Field Equals Value",
            "return Trigger?[\"event\"]?.GetValue<string>() == \"Docked\";", 16);
        Row(migrationBuilder, "Time-Based Cooldown",
            "var lastMs = Session?[\"lastTriggered\"]?.GetValue<long>() ?? 0L;\nvar nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();\nif (nowMs - lastMs < 60_000) return false;\nSetSession(\"lastTriggered\", JsonValue.Create(nowMs));\nreturn true;", 17);
        Row(migrationBuilder, "Match Stored System",
            "var current = Status?[\"StarSystem\"]?.GetValue<string>();\nvar stored = Session?[\"targetSystem\"]?.GetValue<string>();\nreturn current != null && current == stored;", 18);
        Row(migrationBuilder, "Check Status Flag",
            "// Flags: Docked=1, Landed=2, LandingGearDown=4, ShieldsUp=8, Supercruise=16\nvar flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 16) != 0; // Supercruise", 19);
        Row(migrationBuilder, "Counter Threshold",
            "var count = Session?[\"eventCount\"]?.GetValue<int>() ?? 0;\ncount++;\nSetSession(\"eventCount\", JsonValue.Create(count));\nreturn count >= 5;", 20);

        // ── Process Scripts ───────────────────────────────────────────────────
        Sep(migrationBuilder, "Process Scripts", 21);
        Row(migrationBuilder, "Set Announcement",
            "Result.Announcement = \"Announcement text.\";", 22);
        Row(migrationBuilder, "Set Display",
            "Result.Display = \"Display text.\";", 23);
        Row(migrationBuilder, "Set Announcement & Display",
            "Result.Announcement = \"Announcement text.\";\nResult.Display = \"Display text.\";", 24);
        Row(migrationBuilder, "Set Custom Result Field",
            "Result[\"systemName\"] = Trigger?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";", 25);
        Row(migrationBuilder, "Multi-Line Display",
            "var sb = new StringBuilder();\nsb.AppendLine(\"System: \" + (Status?[\"StarSystem\"]?.GetValue<string>() ?? \"\"));\nsb.AppendLine(\"Body: \" + (Status?[\"BodyName\"]?.GetValue<string>() ?? \"\"));\nResult.Display = sb.ToString().TrimEnd();", 26);

        // ── NavRoute ──────────────────────────────────────────────────────────
        Sep(migrationBuilder, "NavRoute", 27);
        Row(migrationBuilder, "Get Destination System",
            "var route = NavRoute?[\"Route\"]?.AsArray();\nvar dest = route?.LastOrDefault()?[\"StarSystem\"]?.GetValue<string>() ?? \"No route\";", 28);
        Row(migrationBuilder, "Count Remaining Jumps",
            "var jumps = NavRoute?[\"Route\"]?.AsArray()?.Count ?? 0;", 29);
        Row(migrationBuilder, "Get Next Hop",
            "var nextHop = NavRoute?[\"Route\"]?[0]?[\"StarSystem\"]?.GetValue<string>() ?? \"No route\";", 30);
        Row(migrationBuilder, "NavRoute Null Guard",
            "if (NavRoute?[\"Route\"]?.AsArray()?.Count is not > 0) return;", 31);

        // ── Status ────────────────────────────────────────────────────────────
        Sep(migrationBuilder, "Status", 32);
        Row(migrationBuilder, "Check Landed / Docked",
            "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nbool landed = (flags & 2) != 0;\nbool docked = (flags & 1) != 0;", 33);
        Row(migrationBuilder, "Check Supercruise",
            "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 16) != 0;", 34);
        Row(migrationBuilder, "Check Shields Up",
            "var flags = Status?[\"Flags\"]?.GetValue<int>() ?? 0;\nreturn (flags & 8) != 0;", 35);
        Row(migrationBuilder, "Read Fuel Levels",
            "var main = Status?[\"Fuel\"]?[\"FuelMain\"]?.GetValue<double>() ?? 0.0;\nvar reservoir = Status?[\"Fuel\"]?[\"FuelReservoir\"]?.GetValue<double>() ?? 0.0;", 36);
        Row(migrationBuilder, "Current System & Body",
            "var system = Status?[\"StarSystem\"]?.GetValue<string>() ?? \"Unknown\";\nvar body = Status?[\"BodyName\"]?.GetValue<string>() ?? \"Unknown\";", 37);

        // ── Utility ───────────────────────────────────────────────────────────
        Sep(migrationBuilder, "Utility", 38);
        Row(migrationBuilder, "Format Credits",
            "var credits = Trigger?[\"TotalReward\"]?.GetValue<long>() ?? 0L;\nvar formatted = credits.ToString(\"N0\"); // e.g. \"1,234,567\"", 39);
        Row(migrationBuilder, "Clamp Value",
            "var value = Math.Clamp(someInt, 0, 100);", 40);
        Row(migrationBuilder, "Unix Timestamp to String",
            "var unix = Session?[\"lastSeen\"]?.GetValue<long>() ?? 0L;\nvar dt = DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime;\nvar formatted = dt.ToString(\"yyyy-MM-dd HH:mm\");", 41);
        Row(migrationBuilder, "JsonArray to CSV",
            "var csv = string.Join(\", \",\n    Trigger?[\"Materials\"]?.AsArray()\n        .Select(n => n?[\"Name\"]?.GetValue<string>() ?? \"\")\n    ?? []);", 42);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DELETE FROM CodeSnippets;");
    }

    private static void Sep(MigrationBuilder m, string name, int sortOrder) =>
        m.InsertData("CodeSnippets",
            ["Name", "Code", "SortOrder", "ItemType", "IsExpanded"],
            new object[] { name, "", sortOrder, 1, true });

    private static void Row(MigrationBuilder m, string name, string code, int sortOrder) =>
        m.InsertData("CodeSnippets",
            ["Name", "Code", "SortOrder", "ItemType", "IsExpanded"],
            new object[] { name, code, sortOrder, 0, true });
}
