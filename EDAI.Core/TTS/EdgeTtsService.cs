using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using NAudio.Wave;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.TTS;

public sealed class EdgeVoiceInfo
{
    public string ShortName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Locale { get; init; } = string.Empty;
    public string Gender { get; init; } = string.Empty;
}

public sealed class EdgeTtsService : ITtsService, IDisposable
{
    private const string TrustedClientToken = "6A5AA1D4EAFF4E9FB37E23D68491D6F4";

    private const string WssBase =
        "wss://speech.platform.bing.com/consumer/speech/synthesize/readaloud/edge/v1" +
        "?TrustedClientToken=" + TrustedClientToken;

    private const string VoicesUrl =
        "https://speech.platform.bing.com/consumer/speech/synthesize/readaloud/voices/list" +
        "?trustedclienttoken=" + TrustedClientToken;

    private const string SecMsGecVersion = "1-143.0.3650.75";
    private const string UserAgentString =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
        "(KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0";
    private const string OriginHeader = "chrome-extension://jdiccldimpdaibmpdkjnbmckianbfold";

    private static readonly string[] AllowedLocales = ["en-US", "en-GB"];

    // ── Connection pool ────────────────────────────────────────────────────────
    //
    // Each slot wraps a single ClientWebSocket kept alive across requests.
    // Slots are checked out via the bounded channel (acts as a semaphore).
    // On checkout, ConnectSlotAsync ensures the socket is open; if the server
    // has closed it (idle timeout or close frame) the slot reconnects.
    // After a request, the slot is returned to the channel WITHOUT closing.

    private const int PoolSize = 3;

    private sealed class ConnectionSlot
    {
        public ClientWebSocket? Socket;
        public HttpMessageInvoker? Invoker;
        public bool IsOpen => Socket?.State == WebSocketState.Open;

        public void Invalidate()
        {
            try { Socket?.Dispose(); } catch { }
            try { Invoker?.Dispose(); } catch { }
            Socket  = null;
            Invoker = null;
        }
    }

    private readonly ILogger<EdgeTtsService> _logger;
    private readonly Channel<ConnectionSlot> _pool;
    private readonly SemaphoreSlim _speechLock = new(1, 1); // serialises direct (non-composite) calls
    private readonly object _currentCtsLock = new();
    private CancellationTokenSource? _currentCts;
    private List<EdgeVoiceInfo> _voiceCache = [];
    private bool _disposed;

    public bool IsEnabled { get; set; } = true;
    public string CurrentVoice { get; set; } = "en-US-AriaNeural";
    public double Rate { get; set; } = 1.0;
    public double Pitch { get; set; } = 1.0;

    public EdgeTtsService(ILogger<EdgeTtsService> logger)
    {
        _logger = logger;
        _pool   = Channel.CreateBounded<ConnectionSlot>(PoolSize);
        for (int i = 0; i < PoolSize; i++)
            _pool.Writer.TryWrite(new ConnectionSlot());
    }

    // ── ITtsService ────────────────────────────────────────────────────────────

    public IReadOnlyList<string> GetAvailableVoices()
        => _voiceCache.Select(v => v.ShortName).ToList();

    public void SetVoice(string voiceName) => CurrentVoice = voiceName;

    public void SetProsody(int ratePercent, int pitchHz)
    {
        Rate  = 1.0 + ratePercent / 100.0;
        Pitch = 1.0 + pitchHz    / 100.0;
    }

    public void Enqueue(string text)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(text)) return;
        _ = Task.Run(() => SpeakCoreAsync(text, CancellationToken.None));
    }

    public Task SpeakAndWaitAsync(string text, CancellationToken ct = default)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(text)) return Task.CompletedTask;
        return SpeakCoreAsync(text, ct);
    }

    public void Stop()
    {
        lock (_currentCtsLock)
            _currentCts?.Cancel();
    }

    // ── Edge-specific ──────────────────────────────────────────────────────────

    public IReadOnlyList<EdgeVoiceInfo> GetEdgeVoices() => _voiceCache;

    public async Task LoadVoicesAsync()
    {
        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.Add("User-Agent", UserAgentString);

            var json = await http.GetStringAsync(VoicesUrl);
            using var doc = JsonDocument.Parse(json);

            var voices = new List<EdgeVoiceInfo>();
            foreach (var v in doc.RootElement.EnumerateArray())
            {
                var locale = v.GetProperty("Locale").GetString() ?? string.Empty;
                if (!AllowedLocales.Contains(locale)) continue;

                var shortName = v.GetProperty("ShortName").GetString() ?? string.Empty;
                var gender    = v.GetProperty("Gender").GetString()    ?? string.Empty;

                var baseName = shortName
                    .Replace($"{locale}-", string.Empty)
                    .Replace("Neural", string.Empty)
                    .Trim();

                voices.Add(new EdgeVoiceInfo
                {
                    ShortName   = shortName,
                    DisplayName = $"{baseName} ({gender})",
                    Locale      = locale,
                    Gender      = gender,
                });
            }

            _voiceCache = voices;
            _logger.LogInformation("Loaded {Count} Edge TTS voices (en-US / en-GB)", voices.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load Edge TTS voice list — voices will be unavailable until next restart");
        }
    }

    /// <summary>
    /// Establishes all pool connections in parallel so the first real request
    /// pays no handshake cost.
    /// </summary>
    public async Task PreWarmAsync(CancellationToken ct = default)
    {
        var slots = new List<ConnectionSlot>(PoolSize);
        while (slots.Count < PoolSize && _pool.Reader.TryRead(out var s))
            slots.Add(s);

        await Task.WhenAll(slots.Select(async slot =>
        {
            try   { await ConnectSlotAsync(slot, ct); }
            catch (Exception ex) { _logger.LogWarning(ex, "Edge TTS pre-warm connection failed"); }
        }));

        foreach (var slot in slots)
            _pool.Writer.TryWrite(slot);

        var openCount = slots.Count(s => s.IsOpen);
        _logger.LogInformation(
            "Edge TTS connection pool pre-warmed ({Open}/{Total} connections ready)",
            openCount, slots.Count);
    }

    // ── Connection pool helpers ────────────────────────────────────────────────

    private async Task<ConnectionSlot> AcquireAsync(CancellationToken ct)
    {
        var slot = await _pool.Reader.ReadAsync(ct);
        try
        {
            await ConnectSlotAsync(slot, ct);
        }
        catch
        {
            _pool.Writer.TryWrite(slot); // return before propagating
            throw;
        }
        return slot;
    }

    private void Release(ConnectionSlot slot) => _pool.Writer.TryWrite(slot);

    private async Task ConnectSlotAsync(ConnectionSlot slot, CancellationToken ct)
    {
        if (slot.IsOpen) return;

        slot.Invalidate(); // dispose any dead socket

        var (secMsGec, connectionId) = GenerateSecMsGec();
        var muid = Guid.NewGuid().ToString("N").ToUpperInvariant();
        var url  = $"{WssBase}&ConnectionId={connectionId}" +
                   $"&Sec-MS-GEC={secMsGec}&Sec-MS-GEC-Version={SecMsGecVersion}";

        var ws      = new ClientWebSocket();
        var invoker = new HttpMessageInvoker(new System.Net.Http.SocketsHttpHandler());
        try
        {
            ws.Options.SetRequestHeader("User-Agent",       UserAgentString);
            ws.Options.SetRequestHeader("Origin",           OriginHeader);
            ws.Options.SetRequestHeader("Cookie",           $"muid={muid};");
            ws.Options.SetRequestHeader("Pragma",           "no-cache");
            ws.Options.SetRequestHeader("Cache-Control",    "no-cache");
            ws.Options.SetRequestHeader("Accept-Language",  "en-US,en;q=0.9");
            ws.Options.SetRequestHeader("Accept-Encoding",  "gzip, deflate, br");

            await ws.ConnectAsync(new Uri(url), invoker, ct);
            slot.Socket  = ws;
            slot.Invoker = invoker;
        }
        catch
        {
            ws.Dispose();
            invoker.Dispose();
            throw;
        }
    }

    // ── Core speech logic ──────────────────────────────────────────────────────

    private async Task SpeakCoreAsync(string text, CancellationToken ct)
    {
        await _speechLock.WaitAsync(ct);

        CancellationTokenSource? linked = null;
        try
        {
            linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
            lock (_currentCtsLock)
                _currentCts = linked;

            var audioBytes = await FetchAudioAsync(text, CurrentVoice, Rate, Pitch, linked.Token);
            if (audioBytes.Length > 0)
                await PlayMp3Async(audioBytes, linked.Token);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Edge TTS speech failed (voice='{Voice}')", CurrentVoice);
        }
        finally
        {
            lock (_currentCtsLock)
            {
                if (ReferenceEquals(_currentCts, linked))
                    _currentCts = null;
            }
            linked?.Dispose();
            _speechLock.Release();
        }
    }

    /// <summary>
    /// Fetches MP3 audio from Edge TTS for <paramref name="text"/>.
    /// Acquires a pool connection (reconnects if server has closed it), sends
    /// the SSML, collects all binary audio frames until turn.end, then returns
    /// the slot to the pool WITHOUT closing the socket.
    /// </summary>
    internal async Task<byte[]> FetchAudioAsync(
        string text, string voice, double rate, double pitch, CancellationToken ct)
    {
        var slot = await AcquireAsync(ct);
        try
        {
            try
            {
                return await FetchOnSlotAsync(slot, text, voice, rate, pitch, ct);
            }
            catch (OperationCanceledException) { throw; }
            catch
            {
                // Stale pooled connection (server closed without close handshake) —
                // reconnect once and retry before giving up.
                slot.Invalidate();
                await ConnectSlotAsync(slot, ct);
                return await FetchOnSlotAsync(slot, text, voice, rate, pitch, ct);
            }
        }
        catch (OperationCanceledException) { throw; }
        catch
        {
            slot.Invalidate();
            throw;
        }
        finally
        {
            Release(slot);
        }
    }

    private async Task<byte[]> FetchOnSlotAsync(
        ConnectionSlot slot, string text, string voice, double rate, double pitch,
        CancellationToken ct)
    {
        var ws = slot.Socket!;
        var timestamp = DateTime.UtcNow.ToString(
            "ddd MMM dd yyyy HH:mm:ss 'GMT+0000 (Coordinated Universal Time)'");

        // 1. Send audio format config
        var config =
            $"X-Timestamp:{timestamp}\r\n" +
            "Content-Type:application/json; charset=utf-8\r\n" +
            "Path:speech.config\r\n\r\n" +
            """{"context":{"synthesis":{"audio":{"metadataoptions":{"sentenceBoundaryEnabled":"false","wordBoundaryEnabled":"false"},"outputFormat":"audio-24khz-48kbitrate-mono-mp3"}}}}""";

        await ws.SendAsync(Encoding.UTF8.GetBytes(config), WebSocketMessageType.Text, true, ct);

        // 2. Send SSML
        var safeText = System.Security.SecurityElement.Escape(text) ?? text;
        string speechContent;
        if (Math.Abs(rate - 1.0) < 0.001 && Math.Abs(pitch - 1.0) < 0.001)
        {
            speechContent = safeText;
        }
        else
        {
            var ratePct = FormatProsodyRate(rate);
            var pitchHz = FormatProsodyPitchHz(pitch);
            speechContent = $"<prosody rate='{ratePct}' pitch='{pitchHz}'>{safeText}</prosody>";
        }

        var ssml =
            $"X-Timestamp:{timestamp}\r\n" +
            $"X-RequestId:{Guid.NewGuid():N}\r\n" +
            "Content-Type:application/ssml+xml\r\n" +
            "Path:ssml\r\n\r\n" +
            $"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'>" +
            $"<voice name='{voice}'>{speechContent}</voice></speak>";

        await ws.SendAsync(Encoding.UTF8.GetBytes(ssml), WebSocketMessageType.Text, true, ct);

        // 3. Collect audio frames until turn.end
        var audioBuffer   = new List<byte>(64 * 1024);
        var receiveBuffer = new byte[16 * 1024];

        while (ws.State == WebSocketState.Open)
        {
            using var ms = new MemoryStream();
            WebSocketReceiveResult result;
            do
            {
                result = await ws.ReceiveAsync(receiveBuffer, ct);
                ms.Write(receiveBuffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                // Server closed the connection — mark slot dead so it reconnects next use.
                slot.Invalidate();
                break;
            }

            var frame = ms.ToArray();

            if (result.MessageType == WebSocketMessageType.Binary)
            {
                if (frame.Length > 2)
                {
                    var headerLen  = (frame[0] << 8) | frame[1];
                    var audioStart = 2 + headerLen;
                    if (audioStart < frame.Length)
                        audioBuffer.AddRange(frame.AsSpan(audioStart).ToArray());
                }
            }
            else
            {
                // "Path:turn.end" signals the response is complete.
                // Do NOT close the socket — return it to the pool for reuse.
                if (Encoding.UTF8.GetString(frame).Contains("Path:turn.end"))
                    break;
            }
        }

        return audioBuffer.ToArray();
    }

    // ── Utility ────────────────────────────────────────────────────────────────

    private static (string secMsGec, string connectionId) GenerateSecMsGec()
    {
        var ticks = DateTime.UtcNow.ToFileTimeUtc();
        ticks -= ticks % 3_000_000_000L;

        var input    = $"{ticks}{TrustedClientToken}";
        var hash     = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        var secMsGec = Convert.ToHexString(hash);

        var connectionId = Guid.NewGuid().ToString("N");
        return (secMsGec, connectionId);
    }

    private static string FormatProsodyRate(double value)
    {
        var pct = (int)Math.Round((value - 1.0) * 100);
        return pct >= 0 ? $"+{pct}%" : $"{pct}%";
    }

    private static string FormatProsodyPitchHz(double value)
    {
        var hz = (int)Math.Round((value - 1.0) * 100);
        return hz >= 0 ? $"+{hz}Hz" : $"{hz}Hz";
    }

    internal static Task PlayMp3PublicAsync(byte[] mp3Bytes, CancellationToken ct)
        => PlayMp3Async(mp3Bytes, ct);

    private static async Task PlayMp3Async(byte[] mp3Bytes, CancellationToken ct)
    {
        using var ms     = new MemoryStream(mp3Bytes);
        using var reader = new Mp3FileReader(ms);
        using var player = new WaveOutEvent();

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        player.PlaybackStopped += (_, _) => tcs.TrySetResult(true);
        ct.Register(() => { player.Stop(); tcs.TrySetCanceled(ct); },
                    useSynchronizationContext: false);

        player.Init(reader);
        player.Play();
        await tcs.Task;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _pool.Writer.Complete();
        while (_pool.Reader.TryRead(out var slot))
            slot.Invalidate();
        _speechLock.Dispose();
    }
}
