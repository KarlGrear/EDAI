using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.Pipeline;

/// <summary>
/// Final pipeline stage. Enqueues an action to the global <see cref="IActionQueue"/>
/// so that display, TTS, and logging for every completed pipeline run execute
/// sequentially in FIFO order.
///
/// Trigger and Processing phases complete concurrently across configurations;
/// only the Action phase is serialised, preventing simultaneous announcements.
///
/// Routing rules:
///   Display — fires when Result.Display is non-empty or DisplayTitle is set.
///   Announce — fires when Result.Announcement is non-empty.
///   Both determined entirely by what the processor populated; no conditions needed.
/// </summary>
public sealed class OutputDispatcher : IOutputDispatcher
{
    private readonly ITtsService _tts;
    private readonly IActionQueue _actionQueue;
    private readonly IResponseLogRepository _logRepo;
    private readonly ISessionHistoryRepository _sessionRepo;
    private readonly ISettingsRepository _settingsRepo;
    private readonly ILogger<OutputDispatcher> _logger;

    public event EventHandler<AiResponseReceivedEventArgs>? ResponseReceived;

    public OutputDispatcher(
        ITtsService tts,
        IActionQueue actionQueue,
        IResponseLogRepository logRepo,
        ISessionHistoryRepository sessionRepo,
        ISettingsRepository settingsRepo,
        ILogger<OutputDispatcher> logger)
    {
        _tts          = tts;
        _actionQueue  = actionQueue;
        _logRepo      = logRepo;
        _sessionRepo  = sessionRepo;
        _settingsRepo = settingsRepo;
        _logger       = logger;
    }

    /// <summary>
    /// Enqueues the completed pipeline context as an action. Returns immediately;
    /// the actual display, TTS, and log write happen on the action queue consumer.
    /// </summary>
    public Task DispatchAsync(PipelineContext context, CancellationToken cancellationToken = default)
    {
        _actionQueue.Enqueue(
            ct => ExecuteActionAsync(context, ct),
            context.Config.Priority,
            onInterrupt: _tts.Stop);
        return Task.CompletedTask;
    }

    // ── Action phase ─────────────────────────────────────────────────────────
    // Runs on the action queue's single consumer. Steps execute in order:
    //   1. Display — raise ResponseReceived for UI / tray when content is present
    //   2. Announce — await TTS (blocks next action until speech finishes)
    //   3. Write ResponseLog to SQLite
    private async Task ExecuteActionAsync(PipelineContext context, CancellationToken ct)
    {
        var parsed = context.ParsedResponse;
        if (parsed == null) return;

        var now    = DateTime.UtcNow;
        var config = context.Config;

        // ── 1. Display ────────────────────────────────────────────────────────
        if (!string.IsNullOrWhiteSpace(parsed.DisplayedOutput) || config.DisplayTitle)
        {
            ResponseReceived?.Invoke(this, new AiResponseReceivedEventArgs
            {
                ConfigTitle          = config.Title,
                DisplayTitle         = config.DisplayTitle,
                DisplayedOutput      = parsed.DisplayedOutput,
                AnnouncedOutput      = parsed.AnnouncedOutput,
                Timestamp            = now,
                ShowOverlayNotification = config.ShowOverlayNotification,
                Priority             = config.Priority,
                PromptSent           = context.BuiltPrompt   ?? string.Empty,
                RawAiResponse        = context.RawAiResponse ?? string.Empty,
                TriggeringEventType  = context.Config.TriggerEvent,
                TriggeringEventJson  = context.TriggeringEvent.RawJson,
            });
        }

        // ── 2. Announce (awaited — next action waits for speech to finish) ────
        if (!string.IsNullOrWhiteSpace(parsed.AnnouncedOutput))
        {
            ApplyVoiceOverride(config);

            var ttsText = config.AnnounceTitle
                ? $"{config.Title}. {parsed.AnnouncedOutput}"
                : parsed.AnnouncedOutput;

            try
            {
                await _tts.SpeakAndWaitAsync(ttsText, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "TTS announce failed for '{Config}'", config.Title);
            }
        }

        // ── 3. Persist response log ───────────────────────────────────────────
        // Skip when: explicitly flagged (script error notifications) or synthetic config never saved to DB (voice AI).
        if (context.SkipResponseLog || config.Id == 0) return;
        try
        {
            var session  = await _sessionRepo.GetCurrentSessionAsync().ConfigureAwait(false);
            var settings = await _settingsRepo.GetAsync().ConfigureAwait(false);

            await _logRepo.AddAsync(new ResponseLogModel
            {
                SessionHistoryId     = session?.Id,
                EventConfigurationId = config.Id,
                Timestamp            = now,
                TriggeringEventJson  = context.TriggeringEvent.RawJson,
                SecondaryEventsJson  = null,
                PromptSent           = context.BuiltPrompt   ?? string.Empty,
                RawAiResponse        = context.RawAiResponse ?? string.Empty,
                DisplayedOutput      = parsed.DisplayedOutput,
                AnnouncedOutput      = parsed.AnnouncedOutput,
            }).ConfigureAwait(false);

            await _logRepo.TrimToLimitAsync(settings.ResponseLogRetentionLimit).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write response log");
        }
    }

    // Applies the per-config voice and prosody overrides before speaking.
    // Safe to call here because the action queue is single-consumer (FIFO sequential).
    private void ApplyVoiceOverride(EventConfigurationModel config)
    {
        switch (config.TtsVoiceMode)
        {
            case TtsVoiceMode.Specific when !string.IsNullOrWhiteSpace(config.TtsVoiceOverride):
                _tts.SetVoice(config.TtsVoiceOverride);
                break;

            case TtsVoiceMode.Random:
                var voices = _tts.GetAvailableVoices();
                if (voices.Count > 0)
                    _tts.SetVoice(voices[Random.Shared.Next(voices.Count)]);
                break;

            // TtsVoiceMode.SystemDefault: leave voice unchanged
        }

        var rateOffset  = config.TtsRateBase  + RandomOffset(config.TtsRateVariability);
        var pitchOffset = config.TtsPitchBase + RandomOffset(config.TtsPitchVariability);
        _tts.SetProsody(rateOffset, pitchOffset);
    }

    private static int RandomOffset(int variability)
        => variability > 0 ? Random.Shared.Next(-variability, variability + 1) : 0;
}
