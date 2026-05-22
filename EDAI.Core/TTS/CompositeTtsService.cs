using System.Text.RegularExpressions;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.TTS;

/// <summary>
/// Routes all ITtsService calls to either the Windows SAPI service or the Edge Neural
/// service based on <see cref="ActiveProvider"/>. Edge speech is routed through
/// <see cref="VoiceCacheService"/> to avoid redundant API calls for repeated phrases.
///
/// For Edge TTS, text longer than <see cref="ChunkThresholdChars"/> is split on sentence
/// boundaries. Each sentence is fetched concurrently (up to 3 parallel connections) and
/// played back in the original order as each fetch completes, so the user hears audio
/// within ~300 ms of the first sentence being ready rather than waiting for the full clip.
/// Registered as the concrete singleton and aliased as <see cref="ITtsService"/> in DI.
/// </summary>
public sealed class CompositeTtsService : ITtsService, IDisposable
{
    public const string ProviderSapi = "SAPI";
    public const string ProviderEdge = "EdgeNeural";

    // Only chunk texts longer than this — short announcements have no benefit from chunking.
    private const int ChunkThresholdChars = 120;
    private const int MaxConcurrentChunkFetches = 3;

    // Split after .!? when followed by whitespace + an uppercase letter or quote.
    // This avoids splitting on mid-sentence abbreviations like "e.g. something".
    private static readonly Regex SentenceBoundary = new(
        @"(?<=[.!?])\s+(?=[A-Z""‘“])", RegexOptions.Compiled);

    private readonly TtsService           _sapi;
    private readonly EdgeTtsService       _edge;
    private readonly VoiceCacheService    _cache;
    private readonly ILogger<CompositeTtsService> _logger;

    // CTS for the currently-playing Edge utterance — cancelled by Stop().
    private readonly object _edgeCtsLock = new();
    private CancellationTokenSource? _edgeCurrentCts;

    public string ActiveProvider { get; set; } = ProviderSapi;

    public CompositeTtsService(
        TtsService sapi,
        EdgeTtsService edge,
        VoiceCacheService cache,
        ILogger<CompositeTtsService> logger)
    {
        _sapi   = sapi;
        _edge   = edge;
        _cache  = cache;
        _logger = logger;
    }

    // ── ITtsService ────────────────────────────────────────────────────────────

    public bool IsEnabled
    {
        get => ActiveProvider == ProviderEdge ? _edge.IsEnabled : _sapi.IsEnabled;
        set
        {
            _sapi.IsEnabled = value;
            _edge.IsEnabled = value;
        }
    }

    public IReadOnlyList<string> GetAvailableVoices()
        => ActiveProvider == ProviderEdge
            ? _edge.GetAvailableVoices()
            : _sapi.GetAvailableVoices();

    public void SetVoice(string voiceName)
    {
        if (ActiveProvider == ProviderEdge)
            _edge.SetVoice(voiceName);
        else
            _sapi.SetVoice(voiceName);
    }

    public void SetProsody(int ratePercent, int pitchHz)
    {
        if (ActiveProvider == ProviderEdge)
            _edge.SetProsody(ratePercent, pitchHz);
        else
            _sapi.SetProsody(ratePercent, pitchHz);
    }

    public void Enqueue(string text)
    {
        if (ActiveProvider == ProviderEdge)
            _ = Task.Run(() => SpeakEdgeCachedAsync(text, CancellationToken.None));
        else
            _sapi.Enqueue(text);
    }

    public Task SpeakAndWaitAsync(string text, CancellationToken ct = default)
        => ActiveProvider == ProviderEdge
            ? SpeakEdgeCachedAsync(text, ct)
            : _sapi.SpeakAndWaitAsync(text, ct);

    public void Stop()
    {
        if (ActiveProvider == ProviderEdge)
        {
            lock (_edgeCtsLock)
                _edgeCurrentCts?.Cancel();
        }
        else
        {
            _sapi.Stop();
        }
    }

    // ── Configuration ──────────────────────────────────────────────────────────

    public void ConfigureEdge(string voice, string language, double rate, double pitch)
    {
        _edge.SetVoice(voice);
        _edge.Rate  = rate;
        _edge.Pitch = pitch;
        _ = language;
    }

    // ── Edge-specific helpers (used by SettingsViewModel) ─────────────────────

    public IReadOnlyList<EdgeVoiceInfo> GetEdgeVoices() => _edge.GetEdgeVoices();

    public Task LoadEdgeVoicesAsync() => _edge.LoadVoicesAsync();

    public Task PreWarmEdgeAsync(CancellationToken ct = default) => _edge.PreWarmAsync(ct);

    // ── Cache-aware Edge playback ──────────────────────────────────────────────

    private async Task SpeakEdgeCachedAsync(string text, CancellationToken ct)
    {
        if (!_edge.IsEnabled || string.IsNullOrWhiteSpace(text)) return;

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        lock (_edgeCtsLock)
            _edgeCurrentCts = linked;

        var effectiveCt = linked.Token;

        try
        {
            var voice    = _edge.CurrentVoice;
            var language = voice.Length >= 5 ? voice[..5] : "en-US";
            var rate     = _edge.Rate;
            var pitch    = _edge.Pitch;

            var chunks = text.Length > ChunkThresholdChars
                ? SplitSentences(text)
                : [text];

            if (chunks.Length == 1)
            {
                var audio = await FetchChunkAsync(text, voice, language, rate, pitch, effectiveCt);
                if (audio.Length > 0)
                    await EdgeTtsService.PlayMp3PublicAsync(audio, effectiveCt);
                return;
            }

            _logger.LogDebug("Edge TTS chunking '{Count}' sentences for parallel fetch", chunks.Length);

            // Start all chunk fetches immediately; the gate limits concurrency to 3.
            var gate       = new SemaphoreSlim(MaxConcurrentChunkFetches, MaxConcurrentChunkFetches);
            var fetchTasks = chunks
                .Select(chunk => FetchChunkThrottledAsync(chunk, voice, language, rate, pitch, gate, effectiveCt))
                .ToArray();

            // Play in original order — await each task in sequence.
            // Later chunks are already in flight while earlier ones are playing.
            foreach (var fetchTask in fetchTasks)
            {
                effectiveCt.ThrowIfCancellationRequested();
                var audio = await fetchTask;
                if (audio.Length > 0)
                    await EdgeTtsService.PlayMp3PublicAsync(audio, effectiveCt);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Edge TTS speech failed (voice='{Voice}')", _edge.CurrentVoice);
        }
        finally
        {
            lock (_edgeCtsLock)
            {
                if (ReferenceEquals(_edgeCurrentCts, linked))
                    _edgeCurrentCts = null;
            }
        }
    }

    private async Task<byte[]> FetchChunkThrottledAsync(
        string chunk, string voice, string language, double rate, double pitch,
        SemaphoreSlim gate, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            return await FetchChunkAsync(chunk, voice, language, rate, pitch, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<byte[]> FetchChunkAsync(
        string chunk, string voice, string language, double rate, double pitch,
        CancellationToken ct)
    {
        // Cache lookup is best-effort — never let a cache error prevent playback.
        byte[]? cached = null;
        try
        {
            cached = await _cache.GetCachedAudioAsync(chunk, voice, language, rate, pitch);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Voice cache lookup failed — falling back to API");
        }

        if (cached is { Length: > 0 })
        {
            _logger.LogDebug("TTS cache hit: '{Phrase}' (voice='{Voice}')",
                chunk.Length > 60 ? chunk[..57] + "..." : chunk, voice);
            return cached;
        }

        _logger.LogInformation("TTS calling Edge API (voice='{Voice}'): {Phrase}",
            voice, chunk.Length > 80 ? chunk[..77] + "..." : chunk);

        var audioBytes = await _edge.FetchAudioAsync(chunk, voice, rate, pitch, ct);
        if (audioBytes.Length == 0)
        {
            _logger.LogWarning("Edge TTS returned 0 bytes (voice='{Voice}')", voice);
            return audioBytes;
        }

        try { await _cache.StoreCachedAudioAsync(chunk, voice, language, rate, pitch, audioBytes); }
        catch (Exception ex) { _logger.LogWarning(ex, "Voice cache store failed — playing without caching"); }

        return audioBytes;
    }

    // ── Sentence splitting ─────────────────────────────────────────────────────

    public static string[] SplitSentences(string text)
    {
        var parts = SentenceBoundary.Split(text.Trim())
            .Select(p => p.Trim())
            .Where(p => p.Length > 0)
            .ToArray();

        return parts.Length >= 2 ? parts : [text];
    }

    public void Dispose()
    {
        _sapi.Dispose();
        _edge.Dispose();
    }
}
