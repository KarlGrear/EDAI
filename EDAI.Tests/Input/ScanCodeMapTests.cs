using EDAI.Core.Input;

namespace EDAI.Tests.Input;

public sealed class ScanCodeMapTests
{
    [Fact]
    public void TryGet_KnownKey_ReturnsTrue()
    {
        var result = ScanCodeMap.TryGet("Key_Space", out var scan, out var ext);
        Assert.True(result);
        Assert.Equal((ushort)0x39, scan);
        Assert.False(ext);
    }

    [Fact]
    public void TryGet_UnknownKey_ReturnsFalseAndZero()
    {
        var result = ScanCodeMap.TryGet("Key_Unknown_XYZ", out var scan, out var ext);
        Assert.False(result);
        Assert.Equal((ushort)0, scan);
        Assert.False(ext);
    }

    [Fact]
    public void TryGet_CaseInsensitive_ReturnsTrue()
    {
        Assert.True(ScanCodeMap.TryGet("KEY_SPACE", out _, out _));
        Assert.True(ScanCodeMap.TryGet("key_space", out _, out _));
    }

    [Fact]
    public void TryGet_ExtendedNavigationKey_ExtendedIsTrue()
    {
        var result = ScanCodeMap.TryGet("Key_RightArrow", out _, out var ext);
        Assert.True(result);
        Assert.True(ext);
    }

    [Fact]
    public void TryGet_NonExtendedKey_ExtendedIsFalse()
    {
        var result = ScanCodeMap.TryGet("Key_A", out _, out var ext);
        Assert.True(result);
        Assert.False(ext);
    }

    [Fact]
    public void TryGet_FunctionKey_ReturnsTrue()
    {
        Assert.True(ScanCodeMap.TryGet("Key_F1", out _, out _));
        Assert.True(ScanCodeMap.TryGet("Key_F12", out _, out _));
    }

    [Fact]
    public void AllKeyNames_IsNonEmpty()
    {
        Assert.NotEmpty(ScanCodeMap.AllKeyNames);
    }

    [Theory]
    [InlineData('A')] [InlineData('Z')] [InlineData('M')]
    public void AllKeyNames_ContainsAlphaKeys(char c)
    {
        Assert.Contains($"Key_{c}", ScanCodeMap.AllKeyNames, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Key_1")] [InlineData("Key_0")] [InlineData("Key_9")]
    public void AllKeyNames_ContainsNumberRowKeys(string keyName)
    {
        Assert.True(ScanCodeMap.TryGet(keyName, out _, out _));
    }
}
