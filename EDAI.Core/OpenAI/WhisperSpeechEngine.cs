using System.IO;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;
using OpenAI.Audio;

namespace EDAI.Core.OpenAI;

/// <summary>
/// Transcribes audio using OpenAI's Whisper API.
/// Requires a valid OpenAI API key in settings.
/// </summary>
public sealed class WhisperSpeechEngine : ISpeechRecognitionEngine
{
    private readonly ISettingsRepository _settings;
    private readonly ILogger<WhisperSpeechEngine> _logger;

    public bool IsAvailable => true; // availability checked at call time via API key

    public WhisperSpeechEngine(ISettingsRepository settings, ILogger<WhisperSpeechEngine> logger)
    {
        _settings = settings;
        _logger   = logger;
    }

    public async Task<string?> TranscribeAsync(byte[] pcm16Audio, CancellationToken cancellationToken = default)
    {
        var settingsModel = await _settings.GetAsync().ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(settingsModel.OpenAiApiKey))
        {
            _logger.LogWarning("Whisper transcription skipped: no OpenAI API key configured");
            return null;
        }

        try
        {
            var openAiClient = new global::OpenAI.OpenAIClient(
                new System.ClientModel.ApiKeyCredential(settingsModel.OpenAiApiKey));
            var client = openAiClient.GetAudioClient("whisper-1");

            // Wrap raw PCM-16 (16kHz, mono) in a WAV container the API can parse
            var wavBytes = PcmToWav(pcm16Audio, sampleRate: 16000, channels: 1, bitsPerSample: 16);
            using var ms = new MemoryStream(wavBytes);

            var options = new AudioTranscriptionOptions
            {
                ResponseFormat = AudioTranscriptionFormat.Text,
            };

            var result = await client.TranscribeAudioAsync(ms, "audio.wav", options, cancellationToken)
                                     .ConfigureAwait(false);

            var text = result.Value.Text?.Trim();
            return string.IsNullOrEmpty(text) ? null : text;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Whisper transcription failed");
            return null;
        }
    }

    private static byte[] PcmToWav(byte[] pcmData, int sampleRate, int channels, int bitsPerSample)
    {
        int byteRate    = sampleRate * channels * (bitsPerSample / 8);
        int blockAlign  = channels * (bitsPerSample / 8);
        int dataLength  = pcmData.Length;
        int fileLength  = 36 + dataLength;

        using var ms = new MemoryStream(fileLength + 8);
        using var bw = new BinaryWriter(ms);

        // RIFF chunk
        bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(fileLength);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

        // fmt sub-chunk
        bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16);            // sub-chunk size
        bw.Write((short)1);      // PCM format
        bw.Write((short)channels);
        bw.Write(sampleRate);
        bw.Write(byteRate);
        bw.Write((short)blockAlign);
        bw.Write((short)bitsPerSample);

        // data sub-chunk
        bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        bw.Write(dataLength);
        bw.Write(pcmData);

        return ms.ToArray();
    }
}
