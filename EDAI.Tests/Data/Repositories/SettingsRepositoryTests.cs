using EDAI.Tests.Data;

namespace EDAI.Tests.Data.Repositories;

public sealed class SettingsRepositoryTests
{
    private static (SettingsRepository repo, SqliteDbFixture db) Create()
    {
        var db = new SqliteDbFixture();
        return (new SettingsRepository(db.Factory), db);
    }

    // ── GetAsync defaults ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetAsync_WhenEmpty_CreatesRecord()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();

            Assert.NotNull(settings);
            await using var ctx = new EdaiDbContext(db.Options);
            Assert.Single(ctx.Settings);
        }
    }

    [Fact]
    public async Task GetAsync_CalledTwice_DoesNotDuplicateRecord()
    {
        var (repo, db) = Create();
        using (db)
        {
            await repo.GetAsync();
            await repo.GetAsync();

            await using var ctx = new EdaiDbContext(db.Options);
            Assert.Single(ctx.Settings);
        }
    }

    [Fact]
    public async Task GetAsync_AppliesEdgeTtsLanguageDefault()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();

            Assert.Equal("en-US", settings.EdgeTtsLanguage);
        }
    }

    [Fact]
    public async Task GetAsync_AppliesEdgeTtsVoiceDefault()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();

            Assert.Equal("en-US-AvaNeural", settings.EdgeTtsVoice);
        }
    }

    [Fact]
    public async Task GetAsync_AppliesResponseLogRetentionLimitDefault()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();

            Assert.Equal(500, settings.ResponseLogRetentionLimit);
        }
    }

    [Fact]
    public async Task GetAsync_AppliesWindowSizeDefaults()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();

            Assert.Equal(900, settings.TestWindowWidth);
            Assert.Equal(680, settings.TestWindowHeight);
            Assert.Equal(960, settings.ScriptDesignerWidth);
            Assert.Equal(700, settings.ScriptDesignerHeight);
        }
    }

    [Fact]
    public async Task GetAsync_AppliesPresetBehaviorDefault()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();

            Assert.Equal(PresetImportBehavior.Prompt, settings.PresetNewConfigBehavior);
            Assert.Equal(PresetImportBehavior.Prompt, settings.PresetUpdatedConfigBehavior);
        }
    }

    [Fact]
    public async Task GetAsync_AppliesNotificationDefaults()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();

            Assert.Equal(0.85, settings.NotificationOpacity);
            Assert.Equal(8, settings.NotificationDisplayDuration);
            Assert.Equal(600, settings.NotificationFadeDuration);
            Assert.Equal(5, settings.NotificationMaxStack);
            Assert.Equal(380, settings.NotificationWidth);
        }
    }

    // ── SaveAsync round-trip ──────────────────────────────────────────────────

    [Fact]
    public async Task SaveAsync_PersistsAndLoadsBack()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();
            settings.OpenAiModel = "gpt-4o";
            settings.TtsEnabled = true;
            settings.AlwaysOnTop = true;
            settings.ResponseLogRetentionLimit = 100;
            settings.PresetNewConfigBehavior = PresetImportBehavior.Automatic;

            await repo.SaveAsync(settings);
            var loaded = await repo.GetAsync();

            Assert.Equal("gpt-4o", loaded.OpenAiModel);
            Assert.True(loaded.TtsEnabled);
            Assert.True(loaded.AlwaysOnTop);
            Assert.Equal(100, loaded.ResponseLogRetentionLimit);
            Assert.Equal(PresetImportBehavior.Automatic, loaded.PresetNewConfigBehavior);
        }
    }

    [Fact]
    public async Task SaveAsync_ApiKeyRoundTripViaEncryption()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();
            settings.OpenAiApiKey = "sk-test-key-12345";
            settings.ClaudeApiKey = "sk-ant-test-key-67890";

            await repo.SaveAsync(settings);
            var loaded = await repo.GetAsync();

            Assert.Equal("sk-test-key-12345", loaded.OpenAiApiKey);
            Assert.Equal("sk-ant-test-key-67890", loaded.ClaudeApiKey);
        }
    }

    [Fact]
    public async Task SaveAsync_VoiceSessionKeys_RoundTrip()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();
            settings.VoiceSessionKeys = ["key1", "key2", "key3"];

            await repo.SaveAsync(settings);
            var loaded = await repo.GetAsync();

            Assert.Equal(["key1", "key2", "key3"], loaded.VoiceSessionKeys);
        }
    }

    [Fact]
    public async Task SaveAsync_ResponseLogRetentionLimitZero_ClampedTo500()
    {
        var (repo, db) = Create();
        using (db)
        {
            var settings = await repo.GetAsync();
            settings.ResponseLogRetentionLimit = 0;

            await repo.SaveAsync(settings);
            var loaded = await repo.GetAsync();

            Assert.Equal(500, loaded.ResponseLogRetentionLimit);
        }
    }
}
