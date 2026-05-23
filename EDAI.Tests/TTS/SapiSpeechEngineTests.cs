using EDAI.Core.TTS;

namespace EDAI.Tests.TTS;

public sealed class SapiSpeechEngineTests
{
    [Fact]
    public async Task TranscribeAsync_CancelledToken_ThrowsOperationCanceled()
    {
        var engine = new SapiSpeechEngine(NullLogger<SapiSpeechEngine>.Instance);

        // If SAPI is unavailable the method returns null before touching the token,
        // so this test only applies when the engine is available.
        if (!engine.IsAvailable) return;

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => engine.TranscribeAsync(new byte[1600], cts.Token));
    }

    [Fact]
    public async Task TranscribeAsync_WhenUnavailable_ReturnsNull()
    {
        // SapiSpeechEngine returns null immediately when IsAvailable is false.
        // We validate this by constructing the engine (IsAvailable reflects hardware)
        // and, when unavailable, confirming the fast-path return.
        var engine = new SapiSpeechEngine(NullLogger<SapiSpeechEngine>.Instance);

        if (engine.IsAvailable)
        {
            // Can't force unavailability without reflection; skip.
            return;
        }

        var result = await engine.TranscribeAsync(new byte[1600]);
        Assert.Null(result);
    }
}
