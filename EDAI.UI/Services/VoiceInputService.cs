using System.IO;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Core.Pipeline;
using Microsoft.Extensions.Logging;
using NAudio.Wave;

namespace EDAI.UI.Services;

/// <summary>
/// Implements push-to-talk (toggle) voice input:
///   1. Hotkey press starts recording (NAudio WaveInEvent).
///   2. Second hotkey press (or max-duration timeout) stops recording.
///   3. Audio is transcribed by WhisperSpeechEngine (with SapiSpeechEngine as fallback).
///   4a. If the transcribed text matches a voice-triggered config, that config's pipeline runs.
///   4b. Otherwise, text is fed into the free-form AI pipeline with conversation history.
/// </summary>
public sealed class VoiceInputService : IVoiceInputService, IDisposable
{
    private readonly IGlobalHotkeyService _hotkey;
    private readonly ISpeechRecognitionEngine _primaryStт;
    private readonly ISpeechRecognitionEngine _fallbackStт;
    private readonly IPipelineOrchestrator _orchestrator;
    private readonly IVoiceTriggerMatcher _voiceTriggerMatcher;
    private readonly IConversationHistoryRepository _conversationHistory;
    private readonly ISettingsRepository _settings;
    private readonly ITtsService _tts;
    private readonly ILogger<VoiceInputService> _logger;

    private WaveInEvent?      _waveIn;
    private List<byte>        _audioBuffer = [];
    private bool              _isRecording;
    private CancellationTokenSource? _maxTimeCts;
    private readonly object   _lock = new();
    private VoicePttMode      _pttMode;
    private bool              _audioCuesEnabled;
    private string?           _cachedMicDevice;
    private int               _cachedMaxRecordingSeconds = 30;
    private int               _cachedMinRecordingMs = 300;

    public event EventHandler<VoiceInputStateChangedEventArgs>? StateChanged;

    public VoiceInputService(
        IGlobalHotkeyService hotkey,
        ISpeechRecognitionEngine primaryStt,
        ISpeechRecognitionEngine fallbackStt,
        IPipelineOrchestrator orchestrator,
        IVoiceTriggerMatcher voiceTriggerMatcher,
        IConversationHistoryRepository conversationHistory,
        ISettingsRepository settings,
        ITtsService tts,
        ILogger<VoiceInputService> logger)
    {
        _hotkey              = hotkey;
        _primaryStт          = primaryStt;
        _fallbackStт         = fallbackStt;
        _orchestrator        = orchestrator;
        _voiceTriggerMatcher = voiceTriggerMatcher;
        _conversationHistory = conversationHistory;
        _settings            = settings;
        _tts                 = tts;
        _logger              = logger;
    }

    public void Start()
    {
        _hotkey.HotkeyPressed  += OnHotkeyPressed;
        _hotkey.HotkeyReleased += OnHotkeyReleased;
        _ = ApplyHotkeySettingsAsync();
    }

    public void Stop()
    {
        _hotkey.HotkeyPressed  -= OnHotkeyPressed;
        _hotkey.HotkeyReleased -= OnHotkeyReleased;
        _hotkey.Unregister();
        StopRecording(submit: false);
    }

    private async Task ApplyHotkeySettingsAsync()
    {
        var s = await _settings.GetAsync().ConfigureAwait(false);
        if (!s.VoiceInputEnabled) return;

        _pttMode = s.VoicePttMode;
        _audioCuesEnabled = s.VoiceAudioCuesEnabled;
        _cachedMicDevice = s.VoiceMicrophoneDevice;
        _cachedMaxRecordingSeconds = s.VoiceMaxRecordingSeconds;
        _cachedMinRecordingMs = s.VoiceMinRecordingMs;
        var mods = (HotkeyModifiers)s.VoiceHotkeyModifiers;
        _hotkey.Register(mods, s.VoiceHotkeyKey);
    }

    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        bool startingRecording = false;
        lock (_lock)
        {
            if (_pttMode == VoicePttMode.Hold)
            {
                if (!_isRecording)
                {
                    _isRecording = true;
                    startingRecording = true;
                }
            }
            else
            {
                if (_isRecording)
                    StopRecording(submit: true);
                else
                {
                    _isRecording = true;
                    startingRecording = true;
                }
            }
        }

        if (startingRecording)
        {
            _tts.Stop();
            RaiseStateChanged(VoiceInputState.Listening);
            if (_audioCuesEnabled) _ = PlayToneAsync(880f, 120);
            StartRecording();
        }
    }

    private void OnHotkeyReleased(object? sender, EventArgs e)
    {
        if (_pttMode != VoicePttMode.Hold) return;
        lock (_lock)
        {
            if (_isRecording)
                StopRecording(submit: true);
        }
    }

    private void StartRecording()
    {
        int deviceNumber = ResolveDeviceNumber(_cachedMicDevice);
        int maxMs = _cachedMaxRecordingSeconds * 1000;
        bool started = false;

        lock (_lock)
        {
            _audioBuffer = [];

            try
            {
                _waveIn = new WaveInEvent
                {
                    DeviceNumber       = deviceNumber,
                    WaveFormat         = new WaveFormat(16000, 16, 1),
                    BufferMilliseconds = 50,
                };
                _waveIn.DataAvailable    += OnDataAvailable;
                _waveIn.RecordingStopped += OnRecordingStopped;
                _waveIn.StartRecording();
                started = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to open microphone for recording");
                _isRecording = false;
                _waveIn?.Dispose();
                _waveIn = null;
            }

            if (started)
            {
                _maxTimeCts = new CancellationTokenSource();
                _ = Task.Delay(maxMs, _maxTimeCts.Token).ContinueWith(t =>
                {
                    if (!t.IsCanceled) StopRecording(submit: true);
                });
            }
        }

        if (!started)
            RaiseStateChanged(VoiceInputState.Idle);
    }

    private void StopRecording(bool submit)
    {
        byte[]? audio = null;
        lock (_lock)
        {
            if (!_isRecording) return;
            _isRecording = false;
            _maxTimeCts?.Cancel();
            _maxTimeCts = null;

            _waveIn?.StopRecording();

            if (submit && _audioBuffer.Count > 0)
                audio = _audioBuffer.ToArray();

            _audioBuffer = [];
        }

        if (audio != null)
            _ = ProcessAudioAsync(audio);
        else
            RaiseStateChanged(VoiceInputState.Idle);
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        lock (_lock)
        {
            if (_isRecording)
                _audioBuffer.AddRange(e.Buffer.AsSpan(0, e.BytesRecorded).ToArray());
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        _waveIn?.Dispose();
        _waveIn = null;
    }

    private async Task ProcessAudioAsync(byte[] audio)
    {
        if (_audioCuesEnabled)
            await PlayToneAsync(440f, 100).ConfigureAwait(false);

        int durationMs = (int)(audio.Length / (16000.0 * 2) * 1000);
        if (durationMs < _cachedMinRecordingMs)
        {
            _logger.LogDebug("Voice recording too short ({Ms}ms), discarding", durationMs);
            RaiseStateChanged(VoiceInputState.Idle);
            return;
        }

        RaiseStateChanged(VoiceInputState.Transcribing);

        string? text = await _primaryStт.TranscribeAsync(audio).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(text))
            text = await _fallbackStт.TranscribeAsync(audio).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(text))
        {
            _logger.LogWarning("Voice transcription produced no text");
            RaiseStateChanged(VoiceInputState.Idle);
            return;
        }

        _logger.LogInformation("Voice input transcribed: {Text}", text);
        RaiseStateChanged(VoiceInputState.Thinking);

        var s = await _settings.GetAsync().ConfigureAwait(false);
        try
        {
            // Phase 7A: check voice-triggered configs before falling through to free-form
            var voiceMatches = await _voiceTriggerMatcher
                .FindVoiceMatchesAsync(text).ConfigureAwait(false);

            if (voiceMatches.Count > 0)
            {
                await RunVoiceTriggeredAsync(text, voiceMatches).ConfigureAwait(false);
            }
            else
            {
                await RunFreeFormPipelineAsync(text, s).ConfigureAwait(false);
            }
        }
        finally
        {
            RaiseStateChanged(VoiceInputState.Idle);
        }
    }

    /// <summary>
    /// Phase 7A: one or more configs matched the voice input — run each.
    /// Does NOT append to conversation history.
    /// </summary>
    private async Task RunVoiceTriggeredAsync(string spokenText, IReadOnlyList<EventConfigurationModel> configs)
    {
        var safeText = EscapeForJson(spokenText);
        var triggerJson = $"{{\"event\":\"VoiceInput\",\"query\":\"{safeText}\"}}";
        var triggerEvent = new ParsedJournalEvent("VoiceInput", triggerJson);

        foreach (var config in configs)
            await _orchestrator.RunDirectAsync(triggerEvent, config).ConfigureAwait(false);
    }

    /// <summary>
    /// Phase 7B: free-form path — load conversation history, run AI, save exchange.
    /// </summary>
    private async Task RunFreeFormPipelineAsync(string spokenText, SettingsModel s)
    {
        // Load rolling history window
        var history = await _conversationHistory
            .GetWindowAsync(s.ConversationHistoryMaxTurns, s.ConversationHistoryMaxAgeHours)
            .ConfigureAwait(false);

        var config = new EventConfigurationModel
        {
            Title                = "Voice Query",
            IsEnabled            = true,
            TriggerEvent         = "VoiceInput",
            ProcessingType       = ScriptProcessingType.Ai,
            Prompt               = !string.IsNullOrWhiteSpace(s.VoiceContextPrompt)
                                     ? s.VoiceContextPrompt
                                     : SettingsModel.DefaultVoiceContextPrompt,
            ModelOverride        = s.VoiceModelOverride,
            TtsVoiceMode         = s.VoiceTtsVoiceMode,
            TtsVoiceOverride     = s.VoiceTtsVoiceOverride,
            AiIncludeStatus      = s.VoiceIncludeStatus,
            AiIncludeNavRoute    = s.VoiceIncludeNavRoute,
            AiIncludeMarket      = s.VoiceIncludeMarket,
            AiIncludeOutfitting  = s.VoiceIncludeOutfitting,
            AiIncludeShipyard    = s.VoiceIncludeShipyard,
            AiIncludeShipLocker  = s.VoiceIncludeShipLocker,
            AiIncludeModulesInfo = s.VoiceIncludeModulesInfo,
            AiSessionKeys        = [.. s.VoiceSessionKeys],
            DisplayTitle         = false,
            AnnounceTitle        = false,
            ShowOverlayNotification = true,
            Priority             = AnnouncementPriority.High,
            ConversationHistory  = history,
        };

        var safeText = EscapeForJson(spokenText);
        var triggerJson = $"{{\"event\":\"VoiceInput\",\"query\":\"{safeText}\"}}";
        var triggerEvent = new ParsedJournalEvent("VoiceInput", triggerJson);

        var response = await _orchestrator.RunDirectAsync(triggerEvent, config).ConfigureAwait(false);

        // Persist the exchange so subsequent queries have context
        await _conversationHistory.AddAsync(new ConversationHistoryModel
        {
            Role      = "user",
            Content   = spokenText,
            Timestamp = DateTime.UtcNow,
        }).ConfigureAwait(false);

        var assistantText = response?.AnnouncedOutput ?? response?.DisplayedOutput;
        if (!string.IsNullOrWhiteSpace(assistantText))
        {
            await _conversationHistory.AddAsync(new ConversationHistoryModel
            {
                Role      = "assistant",
                Content   = assistantText,
                Timestamp = DateTime.UtcNow,
            }).ConfigureAwait(false);
        }

        await _conversationHistory
            .TrimAsync(s.ConversationHistoryMaxTurns, s.ConversationHistoryMaxAgeHours)
            .ConfigureAwait(false);
    }

    private static Task PlayToneAsync(float frequency, int durationMs, float amplitude = 0.25f)
    {
        return Task.Run(() =>
        {
            try
            {
                const int sampleRate = 44100;
                int sampleCount = sampleRate * durationMs / 1000;
                var buffer = new byte[sampleCount * 2];
                int fadeLen = Math.Min(200, sampleCount / 4);

                for (int i = 0; i < sampleCount; i++)
                {
                    float env = i < fadeLen ? (float)i / fadeLen
                              : i > sampleCount - fadeLen ? (float)(sampleCount - i) / fadeLen
                              : 1f;
                    float sample = amplitude * env * (float)Math.Sin(2 * Math.PI * frequency * i / sampleRate);
                    short value = (short)(sample * short.MaxValue);
                    buffer[i * 2]     = (byte)(value & 0xFF);
                    buffer[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
                }

                using var ms = new MemoryStream(buffer);
                using var provider = new RawSourceWaveStream(ms, new WaveFormat(sampleRate, 16, 1));
                using var player = new WaveOutEvent();
                var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                player.PlaybackStopped += (_, _) => tcs.TrySetResult(true);
                player.Init(provider);
                player.Play();
                tcs.Task.Wait();
            }
            catch { /* audio cue failure is non-fatal */ }
        });
    }

    private void RaiseStateChanged(VoiceInputState state)
    {
        StateChanged?.Invoke(this, new VoiceInputStateChangedEventArgs { State = state });
    }

    private static int ResolveDeviceNumber(string? deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName)) return 0;

        int count = WaveIn.DeviceCount;
        for (int i = 0; i < count; i++)
        {
            var caps = WaveIn.GetCapabilities(i);
            if (caps.ProductName.StartsWith(deviceName, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return 0;
    }

    private static string EscapeForJson(string text)
        => text.Replace("\\", "\\\\").Replace("\"", "'").Replace("\n", " ").Replace("\r", "");

    public void Dispose()
    {
        Stop();
        _hotkey.Dispose();
    }
}
