namespace EDAI.Tests.Pipeline;

public sealed class PromptBuilderTests
{
    private static PromptBuilder MakeBuilder()
    {
        var auxReader = new Mock<IJournalAuxFileReader>();
        auxReader.Setup(r => r.Read(It.IsAny<string>())).Returns((string?)null);
        var sessionSvc = new Mock<ISessionService>();
        sessionSvc.Setup(s => s.ReadJson()).Returns((string?)null);
        return new PromptBuilder(auxReader.Object, sessionSvc.Object);
    }

    private static PipelineContext SimpleContext(
        string prompt = "Analyze this event.",
        string triggerRaw = """{"event":"FSDJump","StarSystem":"Sol"}""")
    {
        var config = new EventConfigurationModel
        {
            Title = "Test",
            Prompt = prompt,
        };
        return new PipelineContext
        {
            Config = config,
            TriggeringEvent = new ParsedJournalEvent("FSDJump", triggerRaw),
        };
    }

    [Fact]
    public void Build_BasicPrompt_IncludesPromptText()
    {
        var result = MakeBuilder().Build(SimpleContext("Tell me about this jump."));
        Assert.Contains("Tell me about this jump.", result);
    }

    [Fact]
    public void Build_AutoInjectsTriggerJson()
    {
        var ctx = SimpleContext(triggerRaw: """{"event":"FSDJump","StarSystem":"Sol"}""");
        var result = MakeBuilder().Build(ctx);
        Assert.Contains("""{"event":"FSDJump","StarSystem":"Sol"}""", result);
    }

    [Fact]
    public void Build_IncludesJournalEventDataLabel()
    {
        var result = MakeBuilder().Build(SimpleContext());
        Assert.Contains("Journal event data:", result);
    }

    [Fact]
    public void Build_IncludesSchemaInstruction()
    {
        var result = MakeBuilder().Build(SimpleContext());
        Assert.Contains("Display", result);
        Assert.Contains("Announcement", result);
    }

    [Fact]
    public void Build_SetsBuiltPromptOnContext()
    {
        var ctx = SimpleContext("Hello");
        MakeBuilder().Build(ctx);
        Assert.NotNull(ctx.BuiltPrompt);
        Assert.Contains("Hello", ctx.BuiltPrompt);
    }

    [Fact]
    public void Build_BuiltPromptMatchesReturnValue()
    {
        var ctx = SimpleContext();
        var builder = MakeBuilder();
        var returned = builder.Build(ctx);
        Assert.Equal(returned, ctx.BuiltPrompt);
    }

    [Fact]
    public void Build_EmptyPrompt_StillIncludesTriggerJson()
    {
        var ctx = SimpleContext(prompt: "");
        var result = MakeBuilder().Build(ctx);
        Assert.Contains("Journal event data:", result);
    }

    [Fact]
    public void SystemPersona_ContainsEliteDangerous()
    {
        Assert.Contains("Elite Dangerous", PromptBuilder.SystemPersona);
    }

    [Fact]
    public void SystemPersona_InstructsJsonOnlyResponse()
    {
        Assert.Contains("JSON", PromptBuilder.SystemPersona);
    }
}
