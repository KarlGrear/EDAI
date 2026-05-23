namespace EDAI.Core.Interfaces;

public interface ISpeechRecognitionEngine
{
    /// <summary>
    /// Transcribes raw PCM-16 audio (16 kHz, mono, little-endian) to text.
    /// Returns null if transcription produced no usable text.
    /// </summary>
    Task<string?> TranscribeAsync(byte[] pcm16Audio, CancellationToken cancellationToken = default);

    bool IsAvailable { get; }
}
