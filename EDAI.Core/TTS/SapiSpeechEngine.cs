using System.IO;
using System.Speech.Recognition;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.TTS;

/// <summary>
/// Offline fallback STT engine using Windows SAPI (System.Speech.Recognition).
/// Uses DictationGrammar for free-form speech recognition.
/// </summary>
public sealed class SapiSpeechEngine : ISpeechRecognitionEngine
{
    private readonly ILogger<SapiSpeechEngine> _logger;

    public bool IsAvailable { get; } = CheckAvailable();

    public SapiSpeechEngine(ILogger<SapiSpeechEngine> logger)
    {
        _logger = logger;
    }

    public Task<string?> TranscribeAsync(byte[] pcm16Audio, CancellationToken cancellationToken = default)
    {
        if (!IsAvailable) return Task.FromResult<string?>(null);

        return Task.Run(() => RunSapi(pcm16Audio, cancellationToken), cancellationToken);
    }

    private string? RunSapi(byte[] pcm16Audio, CancellationToken ct)
    {
        try
        {
            using var engine = new System.Speech.Recognition.SpeechRecognitionEngine();
            engine.LoadGrammar(new DictationGrammar());

            var wav = PcmToWav(pcm16Audio, sampleRate: 16000, channels: 1, bitsPerSample: 16);
            using var ms = new MemoryStream(wav);
            engine.SetInputToWaveStream(ms);

            var result = engine.Recognize();
            var text = result?.Text?.Trim();
            return string.IsNullOrEmpty(text) ? null : text;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SAPI transcription failed");
            return null;
        }
    }

    private static bool CheckAvailable()
    {
        try
        {
            using var engine = new System.Speech.Recognition.SpeechRecognitionEngine();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static byte[] PcmToWav(byte[] pcmData, int sampleRate, int channels, int bitsPerSample)
    {
        int byteRate   = sampleRate * channels * (bitsPerSample / 8);
        int blockAlign = channels * (bitsPerSample / 8);
        int dataLength = pcmData.Length;
        int fileLength = 36 + dataLength;

        using var ms = new MemoryStream(fileLength + 8);
        using var bw = new BinaryWriter(ms);

        bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(fileLength);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)channels);
        bw.Write(sampleRate);
        bw.Write(byteRate);
        bw.Write((short)blockAlign);
        bw.Write((short)bitsPerSample);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        bw.Write(dataLength);
        bw.Write(pcmData);

        return ms.ToArray();
    }
}
