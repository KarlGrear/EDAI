namespace EDAI.Tests.OpenAI;

public sealed class ResponseParserTests
{
    private static ResponseParser MakeParser()
        => new(NullLogger<ResponseParser>.Instance);

    [Fact]
    public void Parse_ValidJson_ExtractsDisplayAndAnnouncement()
    {
        var parser = MakeParser();
        var result = parser.Parse("""{"Display":"Hello","Announcement":"Hi there"}""");

        Assert.Equal("Hello", result.DisplayedOutput);
        Assert.Equal("Hi there", result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_CaseInsensitiveKeys_DisplayAndAnnouncement()
    {
        var parser = MakeParser();
        var result = parser.Parse("""{"display":"shown","announcement":"spoken"}""");

        Assert.Equal("shown", result.DisplayedOutput);
        Assert.Equal("spoken", result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_NullRawJson_ReturnsEmptyResponse()
    {
        var result = MakeParser().Parse(null);
        Assert.Null(result.DisplayedOutput);
        Assert.Null(result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_EmptyRawJson_ReturnsEmptyResponse()
    {
        var result = MakeParser().Parse("");
        Assert.Null(result.DisplayedOutput);
        Assert.Null(result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_WhitespaceRawJson_ReturnsEmptyResponse()
    {
        var result = MakeParser().Parse("   ");
        Assert.Null(result.DisplayedOutput);
        Assert.Null(result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_MalformedJson_ReturnsEmptyResponse()
    {
        var result = MakeParser().Parse("{bad json");
        Assert.Null(result.DisplayedOutput);
        Assert.Null(result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_OnlyDisplay_AnnouncementIsNull()
    {
        var result = MakeParser().Parse("""{"Display":"Hello"}""");
        Assert.Equal("Hello", result.DisplayedOutput);
        Assert.Null(result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_OnlyAnnouncement_DisplayIsNull()
    {
        var result = MakeParser().Parse("""{"Announcement":"Spoken"}""");
        Assert.Null(result.DisplayedOutput);
        Assert.Equal("Spoken", result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_EmptyStringDisplayField_TreatedAsNull()
    {
        var result = MakeParser().Parse("""{"Display":"","Announcement":"Hello"}""");
        Assert.Null(result.DisplayedOutput);
        Assert.Equal("Hello", result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_EmptyStringAnnouncementField_TreatedAsNull()
    {
        var result = MakeParser().Parse("""{"Display":"Hello","Announcement":""}""");
        Assert.Equal("Hello", result.DisplayedOutput);
        Assert.Null(result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_NonStringFieldValues_Ignored()
    {
        var result = MakeParser().Parse("""{"Display":"Hello","score":42,"active":true}""");
        Assert.Equal("Hello", result.DisplayedOutput);
        Assert.Null(result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_ExtraUnknownFields_DoNotAffectResult()
    {
        var result = MakeParser().Parse("""{"Display":"Hi","Announcement":"Hey","extra":"ignored"}""");
        Assert.Equal("Hi", result.DisplayedOutput);
        Assert.Equal("Hey", result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_MarkdownJsonCodeFence_Stripped()
    {
        var raw = "```json\n{\"Display\":\"Hello\",\"Announcement\":\"Hi\"}\n```";
        var result = MakeParser().Parse(raw);
        Assert.Equal("Hello", result.DisplayedOutput);
        Assert.Equal("Hi", result.AnnouncedOutput);
    }

    [Fact]
    public void Parse_MarkdownPlainCodeFence_Stripped()
    {
        var raw = "```\n{\"Display\":\"Hello\"}\n```";
        var result = MakeParser().Parse(raw);
        Assert.Equal("Hello", result.DisplayedOutput);
    }

    [Fact]
    public void Parse_MarkdownCodeFenceWithWhitespace_Stripped()
    {
        var raw = "  ```json\n  {\"Display\":\"Hello\"}\n  ```  ";
        var result = MakeParser().Parse(raw);
        Assert.Equal("Hello", result.DisplayedOutput);
    }
}
