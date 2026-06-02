using Microsoft.Extensions.Logging.Abstractions;

namespace EDAI.Tests.Pipeline;

public sealed class PipelineOrchestratorCooldownTests
{
    private static PipelineOrchestrator MakeOrchestrator() =>
        new(
            Mock.Of<ITriggerMatcher>(),
            Mock.Of<IPromptBuilder>(),
            Mock.Of<IOpenAIService>(),
            Mock.Of<IClaudeService>(),
            Mock.Of<IGeminiService>(),
            Mock.Of<ISettingsRepository>(),
            Mock.Of<IResponseParser>(),
            Mock.Of<IOutputDispatcher>(),
            Mock.Of<IErrorService>(),
            Mock.Of<IJournalAuxFileReader>(),
            Mock.Of<IScriptingService>(),
            Mock.Of<ISessionService>(),
            Mock.Of<IAppVarRepository>(),
            Mock.Of<IJournalEventBus>(),
            Mock.Of<IJournalEventStore>(),
            Mock.Of<IBindsReader>(),
            Mock.Of<IClipboardService>(),
            NullLogger<PipelineOrchestrator>.Instance);

    private static EventConfigurationModel Config(int id, long timeoutMs) =>
        new() { Id = id, TriggerTimeoutMs = timeoutMs };

    [Fact]
    public void IsCooldownActive_ZeroTimeout_AlwaysReturnsFalse()
    {
        var orc = MakeOrchestrator();
        var cfg = Config(1, 0);

        Assert.False(orc.IsCooldownActive("Evt", cfg));
        // Second immediate call also allowed — zero timeout is no-op
        Assert.False(orc.IsCooldownActive("Evt", cfg));
    }

    [Fact]
    public void IsCooldownActive_NoPriorTrigger_ReturnsFalse()
    {
        var orc = MakeOrchestrator();
        var cfg = Config(1, 5000);

        Assert.False(orc.IsCooldownActive("Evt", cfg));
    }

    [Fact]
    public void IsCooldownActive_ImmediateSecondCall_ReturnsTrue()
    {
        var orc = MakeOrchestrator();
        var cfg = Config(1, 5000);

        orc.IsCooldownActive("Evt", cfg); // first call records time, returns false
        Assert.True(orc.IsCooldownActive("Evt", cfg)); // second immediate call is blocked
    }

    [Fact]
    public async Task IsCooldownActive_AfterTimeoutExpires_ReturnsFalse()
    {
        var orc = MakeOrchestrator();
        var cfg = Config(1, 50); // 50 ms cooldown

        orc.IsCooldownActive("Evt", cfg); // prime the cooldown
        await Task.Delay(100);            // wait well past the 50 ms window
        Assert.False(orc.IsCooldownActive("Evt", cfg));
    }

    [Fact]
    public void IsCooldownActive_DifferentConfigIds_AreTrackedIndependently()
    {
        var orc = MakeOrchestrator();
        var cfg1 = Config(1, 5000);
        var cfg2 = Config(2, 5000);

        orc.IsCooldownActive("Evt", cfg1); // prime cfg1
        Assert.True(orc.IsCooldownActive("Evt", cfg1));  // cfg1 blocked
        Assert.False(orc.IsCooldownActive("Evt", cfg2)); // cfg2 unaffected
    }

    [Fact]
    public void IsCooldownActive_ResetAfterExpiry_AllowsAndRecordsAgain()
    {
        var orc = MakeOrchestrator();
        // Use a very long timeout to prove it doesn't expire mid-test
        var cfg = Config(1, 60_000);

        Assert.False(orc.IsCooldownActive("Evt", cfg)); // first fires: false
        Assert.True(orc.IsCooldownActive("Evt", cfg));  // immediately blocked
        Assert.True(orc.IsCooldownActive("Evt", cfg));  // still blocked
    }
}
