namespace EDAI.Core.Interfaces;

/// <summary>
/// Wraps Windows Text-to-Speech (<see cref="System.Speech.Synthesis.SpeechSynthesizer"/>)
/// with a background queue so TTS never blocks the UI or pipeline threads.
/// </summary>
public interface ITtsService
{
    /// <summary>
    /// Global enabled flag. When <c>false</c>, calls to <see cref="Enqueue"/> are silently
    /// ignored. Can be toggled at runtime without restarting.
    /// </summary>
    bool IsEnabled { get; set; }

    /// <summary>Returns the names of all SAPI voices installed on this machine.</summary>
    IReadOnlyList<string> GetAvailableVoices();

    /// <summary>
    /// Selects the voice used for speech. If the name is not found, logs a warning
    /// and leaves the current voice unchanged.
    /// </summary>
    void SetVoice(string voiceName);

    /// <summary>
    /// Sets the speaking rate and pitch before the next utterance.
    /// <paramref name="ratePercent"/> is an offset in percent (0 = normal, +10 = 10% faster).
    /// <paramref name="pitchHz"/> is an offset in Hz (0 = normal, +50 = 50 Hz higher).
    /// </summary>
    void SetProsody(int ratePercent, int pitchHz);

    /// <summary>
    /// Adds <paramref name="text"/> to the TTS queue. Returns immediately.
    /// No-op when <see cref="IsEnabled"/> is <c>false</c> or text is blank.
    /// </summary>
    void Enqueue(string text);

    /// <summary>
    /// Enqueues <paramref name="text"/> and returns a <see cref="Task"/> that completes
    /// only after that specific utterance has finished being spoken. The task respects
    /// <paramref name="ct"/> — if cancelled, speech stops immediately and the task
    /// transitions to cancelled so the caller is unblocked.
    /// No-op (returns completed task) when <see cref="IsEnabled"/> is <c>false</c> or text is blank.
    /// </summary>
    Task SpeakAndWaitAsync(string text, CancellationToken ct = default);

    /// <summary>
    /// Immediately stops any in-progress speech. Safe to call from any thread.
    /// No-op when nothing is playing.
    /// </summary>
    void Stop();
}
