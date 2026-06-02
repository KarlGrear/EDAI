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

    // ── Aux-file injection ────────────────────────────────────────────────────

    [Fact]
    public void Build_AiIncludeStatus_AppendsStatusContent()
    {
        var auxReader = new Mock<IJournalAuxFileReader>();
        auxReader.Setup(r => r.Read("status")).Returns("""{"Flags":0}""");
        auxReader.Setup(r => r.Read(It.Is<string>(s => s != "status"))).Returns((string?)null);
        var sessionSvc = new Mock<ISessionService>();
        sessionSvc.Setup(s => s.ReadJson()).Returns((string?)null);
        var builder = new PromptBuilder(auxReader.Object, sessionSvc.Object);

        var ctx = new PipelineContext
        {
            Config = new EventConfigurationModel { Title = "T", Prompt = "p", AiIncludeStatus = true },
            TriggeringEvent = new ParsedJournalEvent("TestEvent", "{}"),
        };

        var result = builder.Build(ctx);
        Assert.Contains("Status.json", result);
        Assert.Contains("""{"Flags":0}""", result);
    }

    [Fact]
    public void Build_AiIncludeNavRoute_AppendsNavRouteContent()
    {
        var auxReader = new Mock<IJournalAuxFileReader>();
        auxReader.Setup(r => r.Read("navroute")).Returns("""{"Route":[]}""");
        auxReader.Setup(r => r.Read(It.Is<string>(s => s != "navroute"))).Returns((string?)null);
        var sessionSvc = new Mock<ISessionService>();
        sessionSvc.Setup(s => s.ReadJson()).Returns((string?)null);
        var builder = new PromptBuilder(auxReader.Object, sessionSvc.Object);

        var ctx = new PipelineContext
        {
            Config = new EventConfigurationModel { Title = "T", Prompt = "p", AiIncludeNavRoute = true },
            TriggeringEvent = new ParsedJournalEvent("TestEvent", "{}"),
        };

        var result = builder.Build(ctx);
        Assert.Contains("NavRoute.json", result);
        Assert.Contains("""{"Route":[]}""", result);
    }

    [Fact]
    public void Build_NoAuxFilesEnabled_DoesNotAppendAuxContent()
    {
        // Even though the reader would return data, all include flags are false — nothing injected
        var auxReader = new Mock<IJournalAuxFileReader>();
        auxReader.Setup(r => r.Read(It.IsAny<string>())).Returns("""{"data":"present"}""");
        var sessionSvc = new Mock<ISessionService>();
        sessionSvc.Setup(s => s.ReadJson()).Returns((string?)null);
        var builder = new PromptBuilder(auxReader.Object, sessionSvc.Object);

        var result = builder.Build(SimpleContext()); // default config: all flags false
        Assert.DoesNotContain("Status.json", result);
        Assert.DoesNotContain("NavRoute.json", result);
        Assert.DoesNotContain("""{"data":"present"}""", result);
    }

    [Fact]
    public void Build_MultipleAuxFiles_AllAppended()
    {
        var auxReader = new Mock<IJournalAuxFileReader>();
        auxReader.Setup(r => r.Read("status")).Returns("""{"Flags":1}""");
        auxReader.Setup(r => r.Read("navroute")).Returns("""{"Route":[]}""");
        auxReader.Setup(r => r.Read(It.Is<string>(s => s != "status" && s != "navroute"))).Returns((string?)null);
        var sessionSvc = new Mock<ISessionService>();
        sessionSvc.Setup(s => s.ReadJson()).Returns((string?)null);
        var builder = new PromptBuilder(auxReader.Object, sessionSvc.Object);

        var ctx = new PipelineContext
        {
            Config = new EventConfigurationModel { Title = "T", Prompt = "p", AiIncludeStatus = true, AiIncludeNavRoute = true },
            TriggeringEvent = new ParsedJournalEvent("TestEvent", "{}"),
        };

        var result = builder.Build(ctx);
        Assert.Contains("Status.json", result);
        Assert.Contains("NavRoute.json", result);
    }

    // ── Session-key injection ─────────────────────────────────────────────────

    [Fact]
    public void Build_WithMatchingSessionKey_InjectsKeyValue()
    {
        var auxReader = new Mock<IJournalAuxFileReader>();
        auxReader.Setup(r => r.Read(It.IsAny<string>())).Returns((string?)null);
        var sessionSvc = new Mock<ISessionService>();
        sessionSvc.Setup(s => s.ReadJson()).Returns("""{"myKey":"helloWorld","other":"ignored"}""");
        var builder = new PromptBuilder(auxReader.Object, sessionSvc.Object);

        var ctx = new PipelineContext
        {
            Config = new EventConfigurationModel { Title = "T", Prompt = "p", AiSessionKeys = ["myKey"] },
            TriggeringEvent = new ParsedJournalEvent("TestEvent", "{}"),
        };

        var result = builder.Build(ctx);
        Assert.Contains("Session variables", result);
        Assert.Contains("myKey", result);
        Assert.Contains("helloWorld", result);
        Assert.DoesNotContain("ignored", result);
    }

    [Fact]
    public void Build_WithSessionKey_KeyAbsentFromSession_OmitsSessionSection()
    {
        var auxReader = new Mock<IJournalAuxFileReader>();
        auxReader.Setup(r => r.Read(It.IsAny<string>())).Returns((string?)null);
        var sessionSvc = new Mock<ISessionService>();
        sessionSvc.Setup(s => s.ReadJson()).Returns("""{"otherKey":"someValue"}""");
        var builder = new PromptBuilder(auxReader.Object, sessionSvc.Object);

        var ctx = new PipelineContext
        {
            Config = new EventConfigurationModel { Title = "T", Prompt = "p", AiSessionKeys = ["missingKey"] },
            TriggeringEvent = new ParsedJournalEvent("TestEvent", "{}"),
        };

        var result = builder.Build(ctx);
        Assert.DoesNotContain("Session variables", result);
    }
}
