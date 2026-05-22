namespace EDAI.Tests.Scripting;

public sealed class ScriptCommentExtractorTests
{
    [Fact]
    public void NullInput_ReturnsNull()
        => Assert.Null(ScriptCommentExtractor.ExtractLeadingComment(null));

    [Fact]
    public void EmptyInput_ReturnsNull()
        => Assert.Null(ScriptCommentExtractor.ExtractLeadingComment(""));

    [Fact]
    public void WhitespaceInput_ReturnsNull()
        => Assert.Null(ScriptCommentExtractor.ExtractLeadingComment("   "));

    [Fact]
    public void SingleSlashLine_ReturnsText()
    {
        var result = ScriptCommentExtractor.ExtractLeadingComment("// Hello world\nvar x = 1;");
        Assert.Equal("Hello world", result);
    }

    [Fact]
    public void MultipleContiguousSlashLines_ReturnsAllText()
    {
        var script = "// Line one\n// Line two\nvar x = 1;";
        var result = ScriptCommentExtractor.ExtractLeadingComment(script);
        Assert.Equal($"Line one{Environment.NewLine}Line two", result);
    }

    [Fact]
    public void SlashLinesStopAtCodeLine_OnlyLeadingCommentReturned()
    {
        var script = "// First\n// Second\nvar x = 1;\n// Third";
        var result = ScriptCommentExtractor.ExtractLeadingComment(script);
        Assert.Equal($"First{Environment.NewLine}Second", result);
    }

    [Fact]
    public void BlockComment_ReturnsContent()
    {
        var script = "/* This is a description */\nvar x = 1;";
        var result = ScriptCommentExtractor.ExtractLeadingComment(script);
        Assert.Equal("This is a description", result);
    }

    [Fact]
    public void MultilineBlockComment_ReturnsAllLines()
    {
        var script = "/*\n  First line\n  Second line\n*/\nvar x = 1;";
        var result = ScriptCommentExtractor.ExtractLeadingComment(script);
        Assert.Equal($"First line{Environment.NewLine}Second line", result);
    }

    [Fact]
    public void NoLeadingComment_ReturnsNull()
    {
        var script = "var x = 1;\n// comment after code";
        var result = ScriptCommentExtractor.ExtractLeadingComment(script);
        Assert.Null(result);
    }

    [Fact]
    public void SlashCommentWithEmptyBody_ReturnsNull()
    {
        var script = "//\nvar x = 1;";
        var result = ScriptCommentExtractor.ExtractLeadingComment(script);
        Assert.Null(result);
    }

    [Fact]
    public void BlockCommentUnclosed_ReturnsNull()
    {
        var script = "/* unclosed comment\nvar x = 1;";
        var result = ScriptCommentExtractor.ExtractLeadingComment(script);
        Assert.Null(result);
    }

    [Fact]
    public void LeadingBlankLine_SlashComment_ReturnsText()
    {
        var result = ScriptCommentExtractor.ExtractLeadingComment("\n// Hello world\nvar x = 1;");
        Assert.Equal("Hello world", result);
    }

    [Fact]
    public void LeadingCrLfBlankLine_SlashComment_ReturnsText()
    {
        var result = ScriptCommentExtractor.ExtractLeadingComment("\r\n// Hello world\r\nvar x = 1;");
        Assert.Equal("Hello world", result);
    }

    [Fact]
    public void MultipleLeadingBlankLines_SlashComment_ReturnsText()
    {
        var result = ScriptCommentExtractor.ExtractLeadingComment("\n\n// Hello world\nvar x = 1;");
        Assert.Equal("Hello world", result);
    }
}
