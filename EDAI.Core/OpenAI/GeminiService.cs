using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.OpenAI;

public sealed class GeminiService : IGeminiService
{
    private readonly ISettingsRepository _settings;
    private readonly IErrorService _errorService;
    private readonly ILogger<GeminiService> _logger;
    private readonly HttpClient _http;

    private bool _missingKeyDialogShown;

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public GeminiService(
        ISettingsRepository settings,
        IErrorService errorService,
        ILogger<GeminiService> logger)
    {
        _settings     = settings;
        _errorService = errorService;
        _logger       = logger;
        _http         = new HttpClient { BaseAddress = new Uri("https://generativelanguage.googleapis.com") };
    }

    public async Task<string> SendAsync(string prompt, string? modelOverride = null, CancellationToken cancellationToken = default)
    {
        var settingsModel = await _settings.GetAsync().ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(settingsModel.GeminiApiKey))
        {
            const string msg = "Gemini API key is not configured. Open Settings → AI to enter your Google AI API key.";
            if (!_missingKeyDialogShown)
            {
                _missingKeyDialogShown = true;
                _errorService.ReportCritical(nameof(GeminiService), msg);
            }
            else
            {
                _errorService.ReportMinor(nameof(GeminiService), msg);
            }
            return string.Empty;
        }

        var model = !string.IsNullOrWhiteSpace(modelOverride) ? modelOverride : settingsModel.OpenAiModel;

        var requestBody = new
        {
            systemInstruction = new { parts = new[] { new { text = settingsModel.SystemPersona } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
            generationConfig = new { responseMimeType = "application/json" }
        };

        var url = $"/v1beta/models/{model}:generateContent";

        var sw = System.Diagnostics.Stopwatch.StartNew();

        _logger.LogInformation(
            "Gemini Request | Model: {Model} | URL: https://generativelanguage.googleapis.com{Url}\n" +
            "--- System ---\n{System}\n--- User ---\n{Prompt}",
            model, url, settingsModel.SystemPersona, prompt);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("x-goog-api-key", settingsModel.GeminiApiKey);
            request.Content = JsonContent.Create(requestBody, options: _jsonOptions);

            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            sw.Stop();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Gemini Error | Model: {Model} | Status: {Status} | Elapsed: {ElapsedMs}ms | {Body}",
                    model, (int)response.StatusCode, (long)sw.Elapsed.TotalMilliseconds, responseBody);
                _errorService.ReportMinor(nameof(GeminiService),
                    $"Gemini API returned {(int)response.StatusCode}: {response.ReasonPhrase}");
                return string.Empty;
            }

            var json = JsonNode.Parse(responseBody);
            var text = json?["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.GetValue<string>() ?? string.Empty;

            _logger.LogInformation(
                "Gemini Response | Model: {Model} | Elapsed: {ElapsedMs}ms\n--- Response ---\n{Response}",
                model, (long)sw.Elapsed.TotalMilliseconds, text);

            _missingKeyDialogShown = false;
            return text;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex,
                "Gemini Error | Model: {Model} | Elapsed: {ElapsedMs}ms | {Message}",
                model, (long)sw.Elapsed.TotalMilliseconds, ex.Message);
            _errorService.ReportMinor(nameof(GeminiService), $"Gemini call failed: {ex.Message}", ex);
            return string.Empty;
        }
    }
}
