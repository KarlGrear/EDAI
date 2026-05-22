using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.OpenAI;

public sealed class ClaudeService : IClaudeService
{
    private readonly ISettingsRepository _settings;
    private readonly IErrorService _errorService;
    private readonly ILogger<ClaudeService> _logger;
    private readonly HttpClient _http;

    private bool _missingKeyDialogShown;

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public ClaudeService(
        ISettingsRepository settings,
        IErrorService errorService,
        ILogger<ClaudeService> logger)
    {
        _settings     = settings;
        _errorService = errorService;
        _logger       = logger;
        _http         = new HttpClient { BaseAddress = new Uri("https://api.anthropic.com") };
        _http.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    }

    public async Task<string> SendAsync(string prompt, string? modelOverride = null, CancellationToken cancellationToken = default)
    {
        var settingsModel = await _settings.GetAsync().ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(settingsModel.ClaudeApiKey))
        {
            const string msg = "Claude API key is not configured. Open Settings → AI to enter your Anthropic API key.";
            if (!_missingKeyDialogShown)
            {
                _missingKeyDialogShown = true;
                _errorService.ReportCritical(nameof(ClaudeService), msg);
            }
            else
            {
                _errorService.ReportMinor(nameof(ClaudeService), msg);
            }
            return string.Empty;
        }

        var model = !string.IsNullOrWhiteSpace(modelOverride) ? modelOverride : settingsModel.OpenAiModel;

        var requestBody = new
        {
            model,
            max_tokens = 8096,
            system = settingsModel.SystemPersona,
            messages = new[] { new { role = "user", content = prompt } }
        };

        var sw = System.Diagnostics.Stopwatch.StartNew();

        _logger.LogInformation(
            "Claude Request | Model: {Model} | URL: https://api.anthropic.com/v1/messages\n" +
            "--- System ---\n{System}\n--- User ---\n{Prompt}",
            model, settingsModel.SystemPersona, prompt);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/messages");
            request.Headers.Add("x-api-key", settingsModel.ClaudeApiKey);
            request.Content = JsonContent.Create(requestBody, options: _jsonOptions);

            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            sw.Stop();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Claude Error | Model: {Model} | Status: {Status} | Elapsed: {ElapsedMs}ms | {Body}",
                    model, (int)response.StatusCode, (long)sw.Elapsed.TotalMilliseconds, responseBody);
                _errorService.ReportMinor(nameof(ClaudeService),
                    $"Claude API returned {(int)response.StatusCode}: {response.ReasonPhrase}");
                return string.Empty;
            }

            var json = JsonNode.Parse(responseBody);
            var text = json?["content"]?[0]?["text"]?.GetValue<string>() ?? string.Empty;

            _logger.LogInformation(
                "Claude Response | Model: {Model} | Elapsed: {ElapsedMs}ms\n--- Response ---\n{Response}",
                model, (long)sw.Elapsed.TotalMilliseconds, text);

            _missingKeyDialogShown = false;
            return text;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex,
                "Claude Error | Model: {Model} | Elapsed: {ElapsedMs}ms | {Message}",
                model, (long)sw.Elapsed.TotalMilliseconds, ex.Message);
            _errorService.ReportMinor(nameof(ClaudeService), $"Claude call failed: {ex.Message}", ex);
            return string.Empty;
        }
    }
}
