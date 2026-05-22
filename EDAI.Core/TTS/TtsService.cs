using System.Collections.Concurrent;
using System.Speech.Synthesis;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.TTS;

public sealed class TtsService : ITtsService, IDisposable
{
    private readonly ILogger<TtsService> _logger;
    private readonly SpeechSynthesizer _synth = new();

    // Each item carries the text and an optional TCS. When TCS is non-null the worker
    // signals it after the utterance finishes, allowing SpeakAndWaitAsync callers to await
    // completion of that specific utterance.
    private readonly BlockingCollection<(string Text, TaskCompletionSource<bool>? Tcs)> _queue =
        new(new ConcurrentQueue<(string, TaskCompletionSource<bool>?)>());

    private readonly Thread _worker;
    private bool _disposed;

    public bool IsEnabled { get; set; } = true;

    public TtsService(ILogger<TtsService> logger)
    {
        _logger = logger;
        _worker = new Thread(Consume) { IsBackground = true, Name = "TtsWorker" };
        _worker.Start();
    }

    private static readonly string[] AllowedCultures = ["en-US", "en-GB"];

    public IReadOnlyList<string> GetAvailableVoices()
        => _synth.GetInstalledVoices()
                 .Where(v => v.Enabled && AllowedCultures.Contains(v.VoiceInfo.Culture.Name))
                 .Select(v => v.VoiceInfo.Name)
                 .ToList();

    public void SetVoice(string voiceName)
    {
        try { _synth.SelectVoice(voiceName); }
        catch (Exception ex) { _logger.LogWarning(ex, "Could not select TTS voice '{Voice}'", voiceName); }
    }

    public void SetProsody(int ratePercent, int pitchHz)
    {
        // SAPI Rate is -10 to +10; map percent offset at ~10% per unit.
        _synth.Rate = Math.Clamp(ratePercent / 10, -10, 10);
        // SAPI has no Hz pitch API — pitch is ignored.
    }

    /// <inheritdoc/>
    public void Enqueue(string text)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(text)) return;
        _queue.TryAdd((text, null));
    }

    /// <inheritdoc/>
    public Task SpeakAndWaitAsync(string text, CancellationToken ct = default)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(text)) return Task.CompletedTask;

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        // If the caller cancels, unblock the awaiter immediately and stop hardware speech.
        ct.Register(() =>
        {
            if (tcs.TrySetCanceled(ct))
                _synth.SpeakAsyncCancelAll();
        }, useSynchronizationContext: false);

        if (!_queue.TryAdd((text, tcs)))
            tcs.TrySetCanceled(); // queue completed (app shutting down)

        return tcs.Task;
    }

    /// <inheritdoc/>
    public void Stop() => _synth.SpeakAsyncCancelAll();

    private void Consume()
    {
        foreach (var (text, tcs) in _queue.GetConsumingEnumerable())
        {
            try
            {
                // Use async speech so that SpeakAsyncCancelAll() can interrupt mid-word.
                using var speechDone = new ManualResetEventSlim(false);

                void OnCompleted(object? sender, SpeakCompletedEventArgs e)
                {
                    _synth.SpeakCompleted -= OnCompleted;
                    speechDone.Set();
                }

                _synth.SpeakCompleted += OnCompleted;
                _synth.SpeakAsync(text);
                speechDone.Wait(); // blocks until utterance finishes or is cancelled

                tcs?.TrySetResult(true); // no-op if already cancelled
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "TTS speak failed");
                tcs?.TrySetException(ex);
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _queue.CompleteAdding();
        _synth.Dispose();
        _queue.Dispose();
    }
}
