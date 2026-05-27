using EDAI.Core.Input;

namespace EDAI.Tests.Input;

public sealed class BindsParserTests : IDisposable
{
    private readonly string _tempDir;

    public BindsParserTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "BindsParserTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private BindsParser CreateParser(string presetName, string bindsXml)
    {
        File.WriteAllText(Path.Combine(_tempDir, "StartPreset.start"), presetName);
        File.WriteAllText(Path.Combine(_tempDir, presetName + ".binds"), bindsXml);
        return new BindsParser(NullLogger<BindsParser>.Instance, _tempDir);
    }

    private static string SimpleBinds(string actionName, string key, string? modifier = null)
    {
        var modXml = modifier is null ? "" : $"""<Modifier Device="Keyboard" Key="{modifier}" />""";
        return $"""
            <Root>
              <{actionName}>
                <Primary Device="Keyboard" Key="{key}">{modXml}</Primary>
                <Secondary Device="{"{NoDevice}"}" Key="" />
              </{actionName}>
            </Root>
            """;
    }

    [Fact]
    public void UnknownAction_ReturnsNull()
    {
        using var parser = CreateParser("Custom", SimpleBinds("PrimaryFire", "Key_Space"));
        Assert.Null(parser["NonExistentAction"]);
    }

    [Fact]
    public void HasKeyboard_UnknownAction_ReturnsFalse()
    {
        using var parser = CreateParser("Custom", SimpleBinds("PrimaryFire", "Key_Space"));
        Assert.False(parser.HasKeyboard("NonExistentAction"));
    }

    [Fact]
    public void ParsesPrimaryKeyboardBinding()
    {
        using var parser = CreateParser("Custom", SimpleBinds("PrimaryFire", "Key_Space"));
        var binding = parser["PrimaryFire"];
        Assert.NotNull(binding);
        Assert.Equal("Key_Space", binding!.PrimaryKey);
    }

    [Fact]
    public void HasKeyboard_KnownAction_ReturnsTrue()
    {
        using var parser = CreateParser("Custom", SimpleBinds("PrimaryFire", "Key_Space"));
        Assert.True(parser.HasKeyboard("PrimaryFire"));
    }

    [Fact]
    public void ParsesPrimaryModifier()
    {
        using var parser = CreateParser("Custom", SimpleBinds("PrimaryFire", "Key_Space", "Key_LeftShift"));
        var binding = parser["PrimaryFire"];
        Assert.NotNull(binding);
        Assert.Equal("Key_LeftShift", binding!.PrimaryModifier);
    }

    [Fact]
    public void SkipsNoDeviceEntries()
    {
        var xml = """
            <Root>
              <PrimaryFire>
                <Primary Device="{NoDevice}" Key="" />
                <Secondary Device="{NoDevice}" Key="" />
              </PrimaryFire>
            </Root>
            """;
        using var parser = CreateParser("Custom", xml);
        Assert.Null(parser["PrimaryFire"]);
        Assert.False(parser.HasKeyboard("PrimaryFire"));
    }

    [Fact]
    public void IsHold_BindingWithHoldValue_ReturnsTrue()
    {
        var xml = """
            <Root>
              <PrimaryFire>
                <Primary Device="Keyboard" Key="Key_Space" />
                <Hold Value="1" />
              </PrimaryFire>
            </Root>
            """;
        using var parser = CreateParser("Custom", xml);
        Assert.True(parser.IsHold("PrimaryFire"));
    }

    [Fact]
    public void IsHold_BindingWithoutHold_ReturnsFalse()
    {
        using var parser = CreateParser("Custom", SimpleBinds("PrimaryFire", "Key_Space"));
        Assert.False(parser.IsHold("PrimaryFire"));
    }

    [Fact]
    public void EmptyDirectory_NoStartPreset_ReturnsNull()
    {
        // No StartPreset.start — parser should not throw
        using var parser = new BindsParser(NullLogger<BindsParser>.Instance, _tempDir);
        Assert.Null(parser["PrimaryFire"]);
    }

    [Fact]
    public void CaseInsensitiveLookup_ReturnsBinding()
    {
        using var parser = CreateParser("Custom", SimpleBinds("PrimaryFire", "Key_Space"));
        Assert.NotNull(parser["primaryfire"]);
        Assert.NotNull(parser["PRIMARYFIRE"]);
    }

    [Fact]
    public void MultipleActions_AllParsed()
    {
        var xml = """
            <Root>
              <PrimaryFire>
                <Primary Device="Keyboard" Key="Key_Space" />
              </PrimaryFire>
              <GalaxyMapOpen>
                <Primary Device="Keyboard" Key="Key_M" />
              </GalaxyMapOpen>
            </Root>
            """;
        using var parser = CreateParser("Custom", xml);
        Assert.NotNull(parser["PrimaryFire"]);
        Assert.NotNull(parser["GalaxyMapOpen"]);
    }
}
