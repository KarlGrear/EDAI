using System.Text.Json;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.OpenAI;

public sealed class ResponseParser : IResponseParser
{
    private readonly ILogger<ResponseParser> _logger;

    public ResponseParser(ILogger<ResponseParser> logger)
    {
        _logger = logger;
    }

    public AiResponse Parse(string? rawJson)
    {
        var response = new AiResponse();

        if (string.IsNullOrWhiteSpace(rawJson))
            return response;

        var json = StripMarkdownCodeFence(rawJson);

        try
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Value.ValueKind != JsonValueKind.String) continue;
                var value = prop.Value.GetString();
                if (string.IsNullOrEmpty(value)) continue;

                if (prop.Name.Equals("Display", StringComparison.OrdinalIgnoreCase))
                    response.DisplayedOutput = value;
                else if (prop.Name.Equals("Announcement", StringComparison.OrdinalIgnoreCase))
                    response.AnnouncedOutput = value;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse AI response JSON");
        }

        return response;
    }

    private static string StripMarkdownCodeFence(string raw)
    {
        var trimmed = raw.Trim();
        if (!trimmed.StartsWith("```")) return raw;
        var firstNewline = trimmed.IndexOf('\n');
        if (firstNewline < 0) return raw;
        var body = trimmed[(firstNewline + 1)..];
        var closingFence = body.LastIndexOf("```");
        return closingFence >= 0 ? body[..closingFence].Trim() : body.Trim();
    }
}
