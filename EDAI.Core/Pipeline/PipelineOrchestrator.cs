using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Core.Scripting;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.Pipeline;

/// <summary>
/// Routes incoming journal events through the full AI pipeline.
/// Maintains one <see cref="ConfigPipeline"/> queue per configuration so that
/// rapid re-triggers for the same config are processed in order without overlap.
/// Multiple configs run concurrently; triggers within a config are serialized.
/// </summary>
public sealed class PipelineOrchestrator : IPipelineOrchestrator
{
    private readonly ITriggerMatcher _triggerMatcher;
    private readonly IPromptBuilder _promptBuilder;
    private readonly IOpenAIService _openAiService;
    private readonly IClaudeService _claudeService;
    private readonly IGeminiService _geminiService;
    private readonly ISettingsRepository _settingsRepo;
    private readonly IResponseParser _responseParser;
    private readonly IOutputDispatcher _outputDispatcher;
    private readonly IErrorService _errorService;
    private readonly IJournalAuxFileReader _auxReader;
    private readonly IScriptingService _scriptingService;
    private readonly ISessionService _sessionService;
    private readonly IAppVarRepository _appVarRepo;
    private readonly IJournalEventBus _journalEventBus;
    private readonly IJournalEventStore _journalEventStore;
    private readonly IBindsReader _bindsReader;
    private readonly IClipboardService _clipboardService;
    private readonly ILogger<PipelineOrchestrator> _logger;

    public event EventHandler<ParsedJournalEvent>? EventReceived;

    private readonly ConcurrentDictionary<int, ConfigPipeline> _pipelines = new();
    private readonly Dictionary<int, DateTime> _lastTriggerTimes = [];
    private readonly object _cooldownLock = new();

    public PipelineOrchestrator(
        ITriggerMatcher triggerMatcher,
        IPromptBuilder promptBuilder,
        IOpenAIService openAiService,
        IClaudeService claudeService,
        IGeminiService geminiService,
        ISettingsRepository settingsRepo,
        IResponseParser responseParser,
        IOutputDispatcher outputDispatcher,
        IErrorService errorService,
        IJournalAuxFileReader auxReader,
        IScriptingService scriptingService,
        ISessionService sessionService,
        IAppVarRepository appVarRepo,
        IJournalEventBus journalEventBus,
        IJournalEventStore journalEventStore,
        IBindsReader bindsReader,
        IClipboardService clipboardService,
        ILogger<PipelineOrchestrator> logger)
    {
        _triggerMatcher   = triggerMatcher;
        _promptBuilder    = promptBuilder;
        _openAiService    = openAiService;
        _claudeService    = claudeService;
        _geminiService    = geminiService;
        _settingsRepo     = settingsRepo;
        _responseParser   = responseParser;
        _outputDispatcher = outputDispatcher;
        _errorService     = errorService;
        _auxReader        = auxReader;
        _scriptingService = scriptingService;
        _sessionService   = sessionService;
        _appVarRepo       = appVarRepo;
        _journalEventBus  = journalEventBus;
        _journalEventStore = journalEventStore;
        _bindsReader      = bindsReader;
        _clipboardService = clipboardService;
        _logger           = logger;
    }

    public async Task ProcessAsync(ParsedJournalEvent journalEvent, CancellationToken cancellationToken = default)
    {
        EventReceived?.Invoke(this, journalEvent);
        PublishToEventBus(journalEvent);
        _journalEventStore.Add(journalEvent.RawJson);

        IReadOnlyList<EventConfigurationModel> matches;
        try
        {
            matches = await _triggerMatcher.FindMatchesAsync(journalEvent, cancellationToken)
                                           .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _errorService.ReportMinor(nameof(PipelineOrchestrator),
                $"Trigger matching failed: {ex.Message}", ex);
            return;
        }

        foreach (var config in matches)
        {
            if (IsCooldownActive(journalEvent.EventType, config)) continue;

            var pipeline = _pipelines.GetOrAdd(config.Id, _ => new ConfigPipeline());
            pipeline.Enqueue(config, journalEvent);
            pipeline.EnsureRunning(RunAsync, cancellationToken);
        }
    }

    public Task ProcessWithConfigAsync(
        ParsedJournalEvent journalEvent,
        EventConfigurationModel config,
        CancellationToken cancellationToken = default)
    {
        EventReceived?.Invoke(this, journalEvent);

        if (IsCooldownActive(journalEvent.EventType, config)) return Task.CompletedTask;

        var pipeline = _pipelines.GetOrAdd(config.Id, _ => new ConfigPipeline());
        pipeline.Enqueue(config, journalEvent);
        pipeline.EnsureRunning(RunAsync, cancellationToken);
        return Task.CompletedTask;
    }

    public async Task<AiResponse?> RunDirectAsync(
        ParsedJournalEvent journalEvent,
        EventConfigurationModel config,
        CancellationToken cancellationToken = default)
    {
        EventReceived?.Invoke(this, journalEvent);

        if (IsCooldownActive(journalEvent.EventType, config)) return null;

        return await RunAsync(config, journalEvent).ConfigureAwait(false);
    }

    private async Task<AiResponse?> RunAsync(EventConfigurationModel config, ParsedJournalEvent triggeringEvent)
    {
        _logger.LogInformation("Pipeline: {Config} triggered by {Event} (cooldown={CooldownMs}ms)",
            config.Title, triggeringEvent.EventType, config.TriggerTimeoutMs);
        try
        {
            // ── 1. Trigger condition (script only) ────────────────────────────────
            if (!string.IsNullOrWhiteSpace(config.TriggerConditionScript))
            {
                var globals = await BuildScriptGlobalsAsync(triggeringEvent, isConditionScript: true).ConfigureAwait(false);
                var (triggerPassed, conditionError) = await _scriptingService
                    .EvaluateConditionAsync(config.TriggerConditionScript, globals, CancellationToken.None)
                    .ConfigureAwait(false);

                if (conditionError != null)
                {
                    _logger.LogWarning("Pipeline: {Config} condition script error: {Error}", config.Title, conditionError);
                    await DispatchScriptErrorAsync(config, triggeringEvent,
                        $"Condition script error — {config.Title}\n{conditionError}").ConfigureAwait(false);
                    return null;
                }

                if (!triggerPassed)
                {
                    _logger.LogDebug("Pipeline: {Config} trigger condition false, skipping", config.Title);
                    return null;
                }
            }

            var context = new PipelineContext
            {
                Config          = config,
                TriggeringEvent = triggeringEvent,
            };

            // ── 2. Process ────────────────────────────────────────────────────────
            switch (config.ProcessingType)
            {
                case ScriptProcessingType.Ai:
                    _promptBuilder.Build(context);
                    context.RawAiResponse = await SendAiAsync(context.BuiltPrompt!, config.ModelOverride)
                        .ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(context.RawAiResponse)) return null;
                    break;

                case ScriptProcessingType.Script:
                    if (string.IsNullOrWhiteSpace(config.ProcessScript)) return null;
                    var scriptGlobals = await BuildScriptGlobalsAsync(triggeringEvent, isConditionScript: false).ConfigureAwait(false);
                    var scriptResult = await _scriptingService
                        .RunProcessScriptAsync(config.ProcessScript, scriptGlobals, CancellationToken.None)
                        .ConfigureAwait(false);
                    if (scriptResult.Error != null)
                    {
                        _logger.LogWarning("Pipeline: {Config} process script error: {Error}", config.Title, scriptResult.Error);
                        await DispatchScriptErrorAsync(config, triggeringEvent,
                            $"Process script error — {config.Title}\n{scriptResult.Error}").ConfigureAwait(false);
                        return null;
                    }
                    context.RawAiResponse = scriptResult.ToJson();
                    break;

                // ScriptProcessingType.None: context.RawAiResponse stays null
            }

            // ── 3. Parse + dispatch ───────────────────────────────────────────────
            context.ParsedResponse = _responseParser.Parse(context.RawAiResponse);

            await _outputDispatcher
                .DispatchAsync(context, CancellationToken.None)
                .ConfigureAwait(false);

            return context.ParsedResponse;
        }
        catch (Exception ex)
        {
            _errorService.ReportMinor(nameof(PipelineOrchestrator),
                $"Pipeline run failed for '{config.Title}': {ex.Message}", ex);
            return null;
        }
    }

    private Task DispatchScriptErrorAsync(
        EventConfigurationModel config,
        ParsedJournalEvent triggeringEvent,
        string message)
    {
        var context = new PipelineContext
        {
            Config           = config,
            TriggeringEvent  = triggeringEvent,
            ParsedResponse   = new AiResponse { DisplayedOutput = message },
            SkipResponseLog  = true,
        };
        return _outputDispatcher.DispatchAsync(context, CancellationToken.None);
    }

    private async Task<string> SendAiAsync(string prompt, string? modelOverride)
    {
        string? resolvedModel = modelOverride;
        if (string.IsNullOrWhiteSpace(resolvedModel))
        {
            var settings = await _settingsRepo.GetAsync().ConfigureAwait(false);
            resolvedModel = settings.OpenAiModel;
        }

        if (resolvedModel.StartsWith("claude-", StringComparison.OrdinalIgnoreCase))
            return await _claudeService.SendAsync(prompt, modelOverride, CancellationToken.None).ConfigureAwait(false);

        if (resolvedModel.StartsWith("gemini-", StringComparison.OrdinalIgnoreCase))
            return await _geminiService.SendAsync(prompt, modelOverride, CancellationToken.None).ConfigureAwait(false);

        return await _openAiService.SendAsync(prompt, modelOverride, CancellationToken.None).ConfigureAwait(false);
    }

    private async Task<ScriptGlobals> BuildScriptGlobalsAsync(ParsedJournalEvent trigger, bool isConditionScript = false)
    {
        static JsonNode? ParseOrNull(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonNode.Parse(json); } catch { return null; }
        }

        IReadOnlyDictionary<string, string?> appVars;
        try
        {
            var vars = await _appVarRepo.GetAllAsync().ConfigureAwait(false);
            appVars = vars.ToDictionary(v => v.Key, v => v.Value);
        }
        catch
        {
            appVars = new Dictionary<string, string?>();
        }

        var gameInputAllowed = _scriptingService.IsGameInputAllowed;
        var waitMultiplier   = _scriptingService.WaitMultiplier;

        return new ScriptGlobals(_sessionService)
        {
            Trigger     = ParseOrNull(trigger.RawJson),
            NavRoute    = ParseOrNull(_auxReader.Read("navroute")),
            Status      = ParseOrNull(_auxReader.Read("status")),
            Market      = ParseOrNull(_auxReader.Read("market")),
            Outfitting  = ParseOrNull(_auxReader.Read("outfitting")),
            Shipyard    = ParseOrNull(_auxReader.Read("shipyard")),
            ShipLocker  = ParseOrNull(_auxReader.Read("shipLocker")),
            ModulesInfo = ParseOrNull(_auxReader.Read("modulesinfo")),
            AppVars     = appVars,
            EventHistory = _journalEventStore.GetSnapshot(),
            Binds       = _bindsReader,
            Input       = new ScriptInputGlobal(_bindsReader, _clipboardService, waitMultiplier, isConditionScript, gameInputAllowed),
            Journal     = new ScriptJournalGlobal(_journalEventBus, isConditionScript, gameInputAllowed),
        };
    }

    private void PublishToEventBus(ParsedJournalEvent journalEvent)
    {
        try
        {
            JsonNode data = string.IsNullOrWhiteSpace(journalEvent.RawJson)
                ? new JsonObject()
                : JsonNode.Parse(journalEvent.RawJson) ?? new JsonObject();
            _journalEventBus.Publish(journalEvent.EventType, data);
        }
        catch { /* event bus publish must never throw into the pipeline */ }
    }

    internal bool IsCooldownActive(string eventType, EventConfigurationModel config)
    {
        if (config.TriggerTimeoutMs <= 0) return false;

        lock (_cooldownLock)
        {
            var now = DateTime.UtcNow;
            if (_lastTriggerTimes.TryGetValue(config.Id, out var lastFired))
            {
                var elapsed = now - lastFired;
                if (elapsed.TotalMilliseconds < config.TriggerTimeoutMs)
                {
                    var remaining = TimeSpan.FromMilliseconds(config.TriggerTimeoutMs - elapsed.TotalMilliseconds);
                    _logger.LogInformation(
                        "Trigger '{Event}' suppressed by cooldown for '{Config}' — {Remaining} remaining",
                        eventType, config.Title, FormatTimeRemaining(remaining));
                    return true;
                }
            }
            _lastTriggerTimes[config.Id] = now;
        }
        return false;
    }

    private static string FormatTimeRemaining(TimeSpan remaining)
    {
        if (remaining.TotalHours >= 1)
        {
            var h = (int)remaining.TotalHours;
            var m = remaining.Minutes;
            return m > 0
                ? $"{h} hour{(h == 1 ? "" : "s")} {m} minute{(m == 1 ? "" : "s")}"
                : $"{h} hour{(h == 1 ? "" : "s")}";
        }
        if (remaining.TotalMinutes >= 1)
        {
            var m = (int)remaining.TotalMinutes;
            var s = remaining.Seconds;
            return s > 0
                ? $"{m} minute{(m == 1 ? "" : "s")} {s} second{(s == 1 ? "" : "s")}"
                : $"{m} minute{(m == 1 ? "" : "s")}";
        }
        var secs = (int)Math.Ceiling(remaining.TotalSeconds);
        return secs > 0 ? $"{secs} second{(secs == 1 ? "" : "s")}" : "less than a second";
    }
}
