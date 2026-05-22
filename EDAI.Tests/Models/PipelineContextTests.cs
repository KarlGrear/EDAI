namespace EDAI.Tests.Models;

public sealed class PipelineContextTests
{
    private static EventConfigurationModel DefaultConfig => new() { Title = "Test" };

    [Fact]
    public void ParsedJournalEvent_IsRecord_EqualsOnValues()
    {
        var a = new ParsedJournalEvent("FSDJump", "{}");
        var b = new ParsedJournalEvent("FSDJump", "{}");
        Assert.Equal(a, b);
    }

    [Fact]
    public void ParsedJournalEvent_DifferentEventType_NotEqual()
    {
        var a = new ParsedJournalEvent("FSDJump", "{}");
        var b = new ParsedJournalEvent("Docked", "{}");
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void PipelineContext_BuiltPrompt_InitiallyNull()
    {
        var ctx = new PipelineContext
        {
            Config = DefaultConfig,
            TriggeringEvent = new ParsedJournalEvent("FSDJump", "{}"),
        };
        Assert.Null(ctx.BuiltPrompt);
    }

    [Fact]
    public void PipelineContext_BuiltPrompt_CanBeSet()
    {
        var ctx = new PipelineContext
        {
            Config = DefaultConfig,
            TriggeringEvent = new ParsedJournalEvent("FSDJump", "{}"),
        };
        ctx.BuiltPrompt = "Hello";
        Assert.Equal("Hello", ctx.BuiltPrompt);
    }

    [Fact]
    public void PipelineContext_RawAiResponse_CanBeSet()
    {
        var ctx = new PipelineContext
        {
            Config = DefaultConfig,
            TriggeringEvent = new ParsedJournalEvent("FSDJump", "{}"),
        };
        ctx.RawAiResponse = """{"Display":"Hi"}""";
        Assert.Equal("""{"Display":"Hi"}""", ctx.RawAiResponse);
    }

    [Fact]
    public void PipelineContext_ParsedResponse_CanBeSet()
    {
        var ctx = new PipelineContext
        {
            Config = DefaultConfig,
            TriggeringEvent = new ParsedJournalEvent("FSDJump", "{}"),
        };
        ctx.ParsedResponse = new AiResponse { DisplayedOutput = "Hi" };
        Assert.Equal("Hi", ctx.ParsedResponse.DisplayedOutput);
    }
}
