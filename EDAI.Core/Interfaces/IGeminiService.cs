namespace EDAI.Core.Interfaces;

/// <summary>
/// Sends a prompt to the Google Gemini API and returns the raw JSON response string.
/// Each call is stateless — no conversation history is maintained.
/// The model and API key are read from <see cref="ISettingsRepository"/> on every call
/// so that settings changes take effect immediately without restarting.
/// </summary>
public interface IGeminiService
{
    Task<string> SendAsync(string prompt, string? modelOverride = null, CancellationToken cancellationToken = default);
}
