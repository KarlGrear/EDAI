namespace EDAI.Tests.Matching;

public sealed class VoiceTriggerMatcherTests
{
    private static VoiceTriggerMatcher MakeMatcher(params EventConfigurationModel[] configs)
    {
        var repo = new Mock<IEventConfigurationRepository>();
        repo.Setup(r => r.GetEnabledAsync()).ReturnsAsync(configs.ToList());
        return new VoiceTriggerMatcher(repo.Object, NullLogger<VoiceTriggerMatcher>.Instance);
    }

    private static EventConfigurationModel VoiceConfig(int id, string patterns,
        VoiceTriggerPatternMode mode = VoiceTriggerPatternMode.Simple) => new()
    {
        Id                      = id,
        Title                   = $"Config {id}",
        IsEnabled               = true,
        TriggerType             = TriggerType.Voice,
        VoiceTriggerPatterns    = patterns,
        VoiceTriggerPatternMode = mode,
    };

    // ── Simple mode ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Simple_ExactWordMatch_ReturnsConfig()
    {
        var matcher = MakeMatcher(VoiceConfig(1, "jump system"));
        var results = await matcher.FindVoiceMatchesAsync("plot jump system course");
        Assert.Single(results);
    }

    [Fact]
    public async Task Simple_WordsInOrder_Matches()
    {
        var matcher = MakeMatcher(VoiceConfig(1, "plot course"));
        var results = await matcher.FindVoiceMatchesAsync("please plot a course to Sol");
        Assert.Single(results);
    }

    [Fact]
    public async Task Simple_WordsOutOfOrder_DoesNotMatch()
    {
        var matcher = MakeMatcher(VoiceConfig(1, "jump next"));
        var results = await matcher.FindVoiceMatchesAsync("next time we jump");
        Assert.Empty(results);
    }

    [Fact]
    public async Task Simple_OptionalWordPresent_Matches()
    {
        var matcher = MakeMatcher(VoiceConfig(1, "jump [to] system"));
        var results = await matcher.FindVoiceMatchesAsync("jump to the next system");
        Assert.Single(results);
    }

    [Fact]
    public async Task Simple_OptionalWordAbsent_StillMatches()
    {
        var matcher = MakeMatcher(VoiceConfig(1, "jump [to] system"));
        var results = await matcher.FindVoiceMatchesAsync("jump system now");
        Assert.Single(results);
    }

    [Fact]
    public async Task Simple_MultiplePatternLines_MatchesAny()
    {
        var matcher = MakeMatcher(VoiceConfig(1, "plot course\njump system"));
        var resultsFirst  = await matcher.FindVoiceMatchesAsync("let's plot a course");
        var resultsSecond = await matcher.FindVoiceMatchesAsync("jump to system");
        Assert.Single(resultsFirst);
        Assert.Single(resultsSecond);
    }

    [Fact]
    public async Task Simple_EmptyPatterns_DoesNotMatch()
    {
        var matcher = MakeMatcher(VoiceConfig(1, ""));
        var results = await matcher.FindVoiceMatchesAsync("anything at all");
        Assert.Empty(results);
    }

    [Fact]
    public async Task Simple_NullPatterns_DoesNotMatch()
    {
        var config = new EventConfigurationModel
        {
            Id = 1, Title = "C", IsEnabled = true,
            TriggerType = TriggerType.Voice,
            VoiceTriggerPatterns = null,
        };
        var repo = new Mock<IEventConfigurationRepository>();
        repo.Setup(r => r.GetEnabledAsync()).ReturnsAsync([config]);
        var matcher = new VoiceTriggerMatcher(repo.Object, NullLogger<VoiceTriggerMatcher>.Instance);
        var results = await matcher.FindVoiceMatchesAsync("anything");
        Assert.Empty(results);
    }

    [Fact]
    public async Task Simple_TriggerTypeBoth_IncludedInVoiceMatching()
    {
        var config = new EventConfigurationModel
        {
            Id = 1, Title = "C", IsEnabled = true,
            TriggerType             = TriggerType.Both,
            VoiceTriggerPatterns    = "jump system",
            VoiceTriggerPatternMode = VoiceTriggerPatternMode.Simple,
        };
        var repo = new Mock<IEventConfigurationRepository>();
        repo.Setup(r => r.GetEnabledAsync()).ReturnsAsync([config]);
        var matcher = new VoiceTriggerMatcher(repo.Object, NullLogger<VoiceTriggerMatcher>.Instance);
        var results = await matcher.FindVoiceMatchesAsync("jump system go");
        Assert.Single(results);
    }

    [Fact]
    public async Task Simple_TriggerTypeJournalEvent_ExcludedFromVoiceMatching()
    {
        var config = new EventConfigurationModel
        {
            Id = 1, Title = "C", IsEnabled = true,
            TriggerType             = TriggerType.JournalEvent,
            VoiceTriggerPatterns    = "jump system",
            VoiceTriggerPatternMode = VoiceTriggerPatternMode.Simple,
        };
        var repo = new Mock<IEventConfigurationRepository>();
        repo.Setup(r => r.GetEnabledAsync()).ReturnsAsync([config]);
        var matcher = new VoiceTriggerMatcher(repo.Object, NullLogger<VoiceTriggerMatcher>.Instance);
        var results = await matcher.FindVoiceMatchesAsync("jump system go");
        Assert.Empty(results);
    }

    // ── Regex mode ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Regex_MatchingPattern_ReturnsConfig()
    {
        var matcher = MakeMatcher(VoiceConfig(1, @"\bjump\b", VoiceTriggerPatternMode.Regex));
        var results = await matcher.FindVoiceMatchesAsync("let's jump now");
        Assert.Single(results);
    }

    [Fact]
    public async Task Regex_NonMatchingPattern_ReturnsEmpty()
    {
        var matcher = MakeMatcher(VoiceConfig(1, @"^dock$", VoiceTriggerPatternMode.Regex));
        var results = await matcher.FindVoiceMatchesAsync("let's dock at station");
        Assert.Empty(results);
    }

    [Fact]
    public async Task Regex_MultiplePatternLines_MatchesAny()
    {
        // Two lines: first doesn't match, second does — verifies any-line semantics.
        var matcher = MakeMatcher(VoiceConfig(1, "^dock$\njump to (\\w+)", VoiceTriggerPatternMode.Regex));
        var results = await matcher.FindVoiceMatchesAsync("jump to Sol");
        Assert.Single(results);
    }

    [Fact]
    public async Task Regex_InvalidPattern_DoesNotMatch()
    {
        var matcher = MakeMatcher(VoiceConfig(1, "[invalid(", VoiceTriggerPatternMode.Regex));
        var results = await matcher.FindVoiceMatchesAsync("anything");
        Assert.Empty(results);
    }

    // ── Case insensitivity ────────────────────────────────────────────────────

    [Fact]
    public async Task Simple_CaseInsensitive_Matches()
    {
        var matcher = MakeMatcher(VoiceConfig(1, "Jump System"));
        var results = await matcher.FindVoiceMatchesAsync("JUMP to a SYSTEM");
        Assert.Single(results);
    }

    // ── Multiple configs ──────────────────────────────────────────────────────

    [Fact]
    public async Task MultipleConfigs_AllMatchReturn()
    {
        var matcher = MakeMatcher(
            VoiceConfig(1, "jump system"),
            VoiceConfig(2, "plot course"));
        var results = await matcher.FindVoiceMatchesAsync("jump to system and plot a course");
        Assert.Equal(2, results.Count);
    }
}
