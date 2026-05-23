using EDAI.Core.OpenAI;

namespace EDAI.Tests.OpenAI;

public sealed class WhisperSpeechEngineTests
{
    private static WhisperSpeechEngine MakeEngine(string? apiKey)
    {
        var settings = new Mock<ISettingsRepository>();
        settings.Setup(s => s.GetAsync())
                .ReturnsAsync(new SettingsModel { OpenAiApiKey = apiKey });
        return new WhisperSpeechEngine(settings.Object, NullLogger<WhisperSpeechEngine>.Instance);
    }

    [Fact]
    public async Task TranscribeAsync_NullApiKey_ReturnsNull()
    {
        var engine = MakeEngine(null);
        var result = await engine.TranscribeAsync(new byte[1600]);
        Assert.Null(result);
    }

    [Fact]
    public async Task TranscribeAsync_EmptyApiKey_ReturnsNull()
    {
        var engine = MakeEngine(string.Empty);
        var result = await engine.TranscribeAsync(new byte[1600]);
        Assert.Null(result);
    }

    [Fact]
    public async Task TranscribeAsync_WhitespaceApiKey_ReturnsNull()
    {
        var engine = MakeEngine("   ");
        var result = await engine.TranscribeAsync(new byte[1600]);
        Assert.Null(result);
    }

    [Fact]
    public void IsAvailable_AlwaysTrue()
    {
        // Whisper checks availability at call time via API key — not via hardware
        var engine = MakeEngine(null);
        Assert.True(engine.IsAvailable);
    }
}
