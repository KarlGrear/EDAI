using System.Text.RegularExpressions;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.Pipeline;

/// <summary>
/// Matches transcribed voice text against voice-enabled event configurations.
/// Simple mode: all required words must appear in order (optional words in [brackets]).
/// Regex mode: the pattern is matched as a full .NET regex.
/// </summary>
public sealed class VoiceTriggerMatcher : IVoiceTriggerMatcher
{
    private readonly IEventConfigurationRepository _configRepo;
    private readonly ILogger<VoiceTriggerMatcher> _logger;

    public VoiceTriggerMatcher(
        IEventConfigurationRepository configRepo,
        ILogger<VoiceTriggerMatcher> logger)
    {
        _configRepo = configRepo;
        _logger     = logger;
    }

    public async Task<IReadOnlyList<EventConfigurationModel>> FindVoiceMatchesAsync(
        string transcribedText,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(transcribedText)) return [];

        var all = await _configRepo.GetEnabledAsync().ConfigureAwait(false);
        var voiceConfigs = all.Where(c =>
            c.TriggerType is TriggerType.Voice or TriggerType.Both &&
            !string.IsNullOrWhiteSpace(c.VoiceTriggerPatterns));

        var matches = new List<EventConfigurationModel>();
        foreach (var config in voiceConfigs)
        {
            if (MatchesAnyPattern(transcribedText, config))
            {
                _logger.LogDebug("Voice trigger matched: {Config}", config.Title);
                matches.Add(config);
            }
        }
        return matches;
    }

    private static bool MatchesAnyPattern(string text, EventConfigurationModel config)
    {
        var patterns = config.VoiceTriggerPatterns!
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var pattern in patterns)
        {
            if (string.IsNullOrWhiteSpace(pattern)) continue;
            bool matched = config.VoiceTriggerPatternMode == VoiceTriggerPatternMode.Regex
                ? MatchesRegex(text, pattern)
                : MatchesSimple(text, pattern);
            if (matched) return true;
        }
        return false;
    }

    /// <summary>
    /// Simple mode: all required words appear in the text in order.
    /// [word] means optional. Case-insensitive, punctuation ignored.
    /// </summary>
    private static bool MatchesSimple(string text, string pattern)
    {
        // Strip punctuation from input text and lowercase
        var cleanText = Regex.Replace(text.ToLowerInvariant(), @"[^\w\s]", " ");
        var textWords = cleanText.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // Parse pattern tokens — each is either required or optional
        var tokens = ParseSimpleTokens(pattern);
        if (tokens.Count == 0) return false;

        int textIndex = 0;
        foreach (var (word, optional) in tokens)
        {
            bool found = false;
            for (int i = textIndex; i < textWords.Length; i++)
            {
                if (string.Equals(textWords[i], word, StringComparison.OrdinalIgnoreCase))
                {
                    textIndex = i + 1;
                    found = true;
                    break;
                }
            }
            if (!found && !optional) return false;
        }
        return true;
    }

    private static List<(string Word, bool Optional)> ParseSimpleTokens(string pattern)
    {
        var tokens = new List<(string, bool)>();
        // Split on spaces, handle [optional] and required
        var parts = pattern.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            if (part.StartsWith('[') && part.EndsWith(']'))
            {
                var word = part[1..^1].Trim();
                if (!string.IsNullOrWhiteSpace(word))
                    tokens.Add((word.ToLowerInvariant(), true));
            }
            else
            {
                tokens.Add((part.ToLowerInvariant(), false));
            }
        }
        return tokens;
    }

    private static bool MatchesRegex(string text, string pattern)
    {
        try
        {
            return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        }
        catch
        {
            return false;
        }
    }
}
