using System.Text.Json;

namespace EDAI.UI.Services;

public static class JsonFormatHelper
{
    public static string? TryFormat(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input.Trim();

        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
        }
        catch { }

        var lines = trimmed.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length < 2) return null;
        var parts = new List<string>(lines.Length);
        foreach (var line in lines)
        {
            try { parts.Add(JsonSerializer.Serialize(JsonDocument.Parse(line))); }
            catch { return null; }
        }
        return string.Join('\n', parts);
    }
}
