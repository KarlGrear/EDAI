using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface IResponseParser
{
    /// <summary>
    /// Parses the raw JSON string returned by the AI or a process script and extracts
    /// the "Display" and "Announcement" fields. Both fields are case-insensitive.
    /// Returns an empty response when <paramref name="rawJson"/> is null or invalid.
    /// </summary>
    AiResponse Parse(string? rawJson);
}
