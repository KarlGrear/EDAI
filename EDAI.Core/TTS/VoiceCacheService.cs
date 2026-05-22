using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.TTS;

/// <summary>
/// Caches Edge TTS audio files on disk to avoid redundant API calls.
/// Cache key: SHA-256 of "normalizedPhrase|voiceName|language|rate|pitch".
/// Files are stored under cacheDirectory sharded by the first 2 chars of the hash.
/// Hot cache: most-recently-used 30 clips kept in memory to avoid disk I/O on repeated phrases.
/// </summary>
public sealed class VoiceCacheService
{
    private readonly IVoiceCacheRepository _repo;
    private readonly string _cacheDirectory;
    private readonly ILogger<VoiceCacheService> _logger;

    // In-memory LRU — LinkedList head = MRU, tail = LRU.
    private const int HotCacheCapacity = 30;
    private readonly LinkedList<(string Hash, byte[] Audio)> _hotList = new();
    private readonly Dictionary<string, LinkedListNode<(string Hash, byte[] Audio)>> _hotIndex = new();
    private readonly Lock _hotLock = new();

    public VoiceCacheService(
        IVoiceCacheRepository repo,
        string cacheDirectory,
        ILogger<VoiceCacheService> logger)
    {
        _repo           = repo;
        _cacheDirectory = cacheDirectory;
        _logger         = logger;
    }

    public async Task<byte[]?> GetCachedAudioAsync(
        string phrase, string voiceName, string language, double rate, double pitch)
    {
        var hash = ComputeHash(phrase, voiceName, language, rate, pitch);

        // 1. Hot cache (memory — no I/O)
        var hot = TryGetHot(hash);
        if (hot is not null) return hot;

        // 2. Disk cache
        var entry = await _repo.GetByHashAsync(hash);
        if (entry is null) return null;

        if (!File.Exists(entry.FilePath))
        {
            await _repo.DeleteByHashAsync(hash);
            return null;
        }

        await _repo.UpdateUsageAsync(hash);
        var bytes = await File.ReadAllBytesAsync(entry.FilePath);
        AddHot(hash, bytes); // promote to hot cache for next call
        return bytes;
    }

    public async Task StoreCachedAudioAsync(
        string phrase, string voiceName, string language, double rate, double pitch,
        byte[] audioBytes)
    {
        var hash     = ComputeHash(phrase, voiceName, language, rate, pitch);
        var filePath = BuildFilePath(hash);

        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        await File.WriteAllBytesAsync(filePath, audioBytes);

        var now = DateTime.UtcNow;
        await _repo.InsertAsync(new VoiceCacheModel
        {
            Hash      = hash,
            Phrase    = NormalizePhrase(phrase),
            VoiceName = voiceName,
            Language  = language,
            Rate      = rate,
            Pitch     = pitch,
            FilePath  = filePath,
            CreatedAt = now,
            LastUsed  = now,
            UseCount  = 1,
        });

        AddHot(hash, audioBytes);
        _logger.LogDebug("Voice cache stored: hash={Hash}, voice={Voice}", hash[..8], voiceName);
    }

    public async Task<(int filesDeleted, int dbRowsDeleted)> ClearCacheAsync()
    {
        // Flush hot cache
        lock (_hotLock)
        {
            _hotList.Clear();
            _hotIndex.Clear();
        }

        int filesDeleted = 0;
        if (Directory.Exists(_cacheDirectory))
        {
            foreach (var file in Directory.GetFiles(_cacheDirectory, "*.mp3", SearchOption.AllDirectories))
            {
                try
                {
                    File.Delete(file);
                    filesDeleted++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Voice cache: could not delete file '{Path}'", file);
                }
            }
        }

        int dbRowsDeleted = await _repo.ClearAllAsync();

        _logger.LogInformation(
            "Voice cache cleared. Removed {Files} file{FS} and {Rows} database {RS}.",
            filesDeleted, filesDeleted == 1 ? "" : "s",
            dbRowsDeleted, dbRowsDeleted == 1 ? "entry" : "entries");

        return (filesDeleted, dbRowsDeleted);
    }

    public static string ComputeHash(
        string phrase, string voiceName, string language, double rate, double pitch)
    {
        var normalized = NormalizePhrase(phrase);
        var key = $"{normalized}|{voiceName}|{language}|{rate:F2}|{pitch:F2}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string NormalizePhrase(string phrase)
    {
        var collapsed = Regex.Replace(phrase.Trim(), @"\s+", " ");
        return collapsed.ToLowerInvariant();
    }

    // ── Hot cache helpers ──────────────────────────────────────────────────────

    private byte[]? TryGetHot(string hash)
    {
        lock (_hotLock)
        {
            if (!_hotIndex.TryGetValue(hash, out var node)) return null;
            // Move to front (MRU)
            _hotList.Remove(node);
            _hotList.AddFirst(node);
            return node.Value.Audio;
        }
    }

    private void AddHot(string hash, byte[] audio)
    {
        lock (_hotLock)
        {
            if (_hotIndex.TryGetValue(hash, out var existing))
            {
                _hotList.Remove(existing);
                _hotIndex.Remove(hash);
            }

            // Evict LRU tail when at capacity
            while (_hotList.Count >= HotCacheCapacity)
            {
                var lru = _hotList.Last!;
                _hotIndex.Remove(lru.Value.Hash);
                _hotList.RemoveLast();
            }

            var node = _hotList.AddFirst((hash, audio));
            _hotIndex[hash] = node;
        }
    }

    private string BuildFilePath(string hash)
    {
        var shard = hash[..2];
        return Path.Combine(_cacheDirectory, shard, hash + ".mp3");
    }
}
