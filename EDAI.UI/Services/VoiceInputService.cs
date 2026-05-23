using System.Text.Json;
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
///   4. Transcribed text is fed into the pipeline as a VoiceInput event against a
///      synthetic EventConfigurationModel built from VoiceInput settings.
/// </summary>
public sealed class VoiceInputService : IVoiceInputService, IDisposable
{
    private readonly IGlobalHotkeyService _hotkey;
    private readonly ISpeechRecognitionEngine _primaryStт;
    private readonly ISpeechRecognitionEngine _fallbackStт;
    private readonly IPipelineOrchestrator _orchestrator;
    private readonly ISettingsRepository _settings;
    private readonly ITtsService _tts;
    private readonly ILogger<VoiceInputService> _logger;

    private WaveInEvent?      _waveIn;
    private List<byte>        _audioBuffer = [];
    private bool              _isRecording;
    private CancellationTokenSource? _maxTimeCts;
    private readonly object   _lock = new();
    private VoicePttMode      _pttMode;

    public event EventHandler<VoiceInputStateChangedEventArgs>? StateChanged;

    public VoiceInputService(
        IGlobalHotkeyService hotkey,
        ISpeechRecognitionEngine primaryStt,
        ISpeechRecognitionEngine fallbackStt,
        IPipelineOrchestrator orchestrator,
        ISettingsRepository settings,
        ITtsService tts,
        ILogger<VoiceInputService> logger)
    {
        _hotkey      = hotkey;
        _primaryStт  = primaryStt;
        _fallbackStт = fallbackStt;
        _orchestrator = orchestrator;
        _settings    = settings;
        _tts         = tts;
        _logger      = logger;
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
        var mods = (HotkeyModifiers)s.VoiceHotkeyModifiers;
        _hotkey.Register(mods, s.VoiceHotkeyKey);
    }

    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        lock (_lock)
        {
            if (_pttMode == VoicePttMode.Hold)
            {
                if (!_isRecording)
                    _ = StartRecordingAsync();
            }
            else
            {
                if (_isRecording)
                    StopRecording(submit: true);
                else
                    _ = StartRecordingAsync();
            }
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

    private async Task StartRecordingAsync()
    {
        var s = await _settings.GetAsync().ConfigureAwait(false);
        if (!s.VoiceInputEnabled) return;

        // Interrupt any active TTS so the user can record immediately
        _tts.Stop();

        lock (_lock)
        {
            _audioBuffer = [];
            _isRecording = true;

            int deviceNumber = ResolveDeviceNumber(s.VoiceMicrophoneDevice);
            _waveIn = new WaveInEvent
            {
                DeviceNumber  = deviceNumber,
                WaveFormat    = new WaveFormat(16000, 16, 1),
                BufferMilliseconds = 50,
            };
            _waveIn.DataAvailable    += OnDataAvailable;
            _waveIn.RecordingStopped += OnRecordingStopped;
            _waveIn.StartRecording();

            // Auto-stop after max recording duration
            _maxTimeCts = new CancellationTokenSource();
            var maxMs = s.VoiceMaxRecordingSeconds * 1000;
            _ = Task.Delay(maxMs, _maxTimeCts.Token).ContinueWith(t =>
            {
                if (!t.IsCanceled) StopRecording(submit: true);
            });
        }

        RaiseStateChanged(VoiceInputState.Listening);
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
        var s = await _settings.GetAsync().ConfigureAwait(false);

        // Check minimum recording duration (too short = likely accidental press)
        int durationMs = (int)(audio.Length / (16000.0 * 2) * 1000); // 16kHz, 16-bit
        if (durationMs < s.VoiceMinRecordingMs)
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

        try
        {
            await RunVoicePipelineAsync(text, s).ConfigureAwait(false);
        }
        finally
        {
            RaiseStateChanged(VoiceInputState.Idle);
        }
    }

    private async Task RunVoicePipelineAsync(string spokenText, SettingsModel s)
    {
        // Build a synthetic config from the global voice settings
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
        };

        // Sanitize spoken text for JSON embedding
        var safeText = spokenText.Replace("\"", "'").Replace("\n", " ").Replace("\r", "");
        var triggerJson = $"{{\"event\":\"VoiceInput\",\"query\":\"{safeText}\"}}";
        var triggerEvent = new ParsedJournalEvent("VoiceInput", triggerJson);

        await _orchestrator.ProcessWithConfigAsync(triggerEvent, config).ConfigureAwait(false);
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
        return 0; // fallback to default
    }

    public void Dispose()
    {
        Stop();
        _hotkey.Dispose();
    }
}
