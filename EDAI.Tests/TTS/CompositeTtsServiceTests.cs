using EDAI.Core.TTS;

namespace EDAI.Tests.TTS;

public sealed class SentenceSplitterTests
{
    [Theory]
    [InlineData("Hello world.", new[] { "Hello world." })]
    [InlineData("Hello. World.", new[] { "Hello.", "World." })]
    [InlineData("Jump complete! Scanning system. Looks clear.", new[] { "Jump complete!", "Scanning system.", "Looks clear." })]
    [InlineData("Ready? Yes! Go.", new[] { "Ready?", "Yes!", "Go." })]
    public void SplitSentences_SplitsOnBoundaries(string input, string[] expected)
    {
        var result = CompositeTtsService.SplitSentences(input);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void SplitSentences_SingleSentence_ReturnsOriginal()
    {
        var result = CompositeTtsService.SplitSentences("No boundary here");
        Assert.Equal(["No boundary here"], result);
    }

    [Fact]
    public void SplitSentences_TrimsWhitespace()
    {
        var result = CompositeTtsService.SplitSentences("  Hello.  World.  ");
        Assert.Equal(["Hello.", "World."], result);
    }

    [Fact]
    public void SplitSentences_DoesNotSplitOnLowercaseAfterPeriod()
    {
        // "e.g. something" — period followed by space+lowercase must NOT produce a split
        var result = CompositeTtsService.SplitSentences("Use e.g. this approach. Works well.");
        // Only the boundary before "Works" (uppercase) should fire, not after "e.g."
        Assert.Equal(["Use e.g. this approach.", "Works well."], result);
    }
}
