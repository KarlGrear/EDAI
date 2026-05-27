using EDAI.Core.Input;

namespace EDAI.Tests.Scripting;

public sealed class ScriptInputGlobalTests
{
    private static ScriptInputGlobal MakeGlobal(
        bool isConditionScript = false,
        bool gameInputAllowed = false,
        string? clipboardText = null,
        double waitMultiplier = 1.0)
    {
        var clipboard = new Mock<IClipboardService>();
        clipboard.Setup(c => c.GetText()).Returns(clipboardText);
        var binds = new Mock<IBindsReader>();
        return new ScriptInputGlobal(binds.Object, clipboard.Object,
            waitMultiplier, isConditionScript, gameInputAllowed);
    }

    // ── GetClipboard — available everywhere ──────────────────────────────────

    [Fact]
    public void GetClipboard_ConditionScript_NoPermission_ReturnsValue()
    {
        var global = MakeGlobal(isConditionScript: true, gameInputAllowed: false, clipboardText: "hello");
        Assert.Equal("hello", global.GetClipboard());
    }

    [Fact]
    public void GetClipboard_ProcessScript_NoPermission_ReturnsValue()
    {
        var global = MakeGlobal(isConditionScript: false, gameInputAllowed: false, clipboardText: "world");
        Assert.Equal("world", global.GetClipboard());
    }

    [Fact]
    public void GetClipboard_NullReturn_ReturnsNull()
    {
        var global = MakeGlobal(clipboardText: null);
        Assert.Null(global.GetClipboard());
    }

    // ── Condition-script guard ───────────────────────────────────────────────

    [Fact]
    public async Task Press_ConditionScript_ThrowsInvalidOperation()
    {
        var global = MakeGlobal(isConditionScript: true, gameInputAllowed: true);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => global.Press("Key_Space"));
        Assert.Contains("condition scripts", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Hold_ConditionScript_ThrowsInvalidOperation()
    {
        var global = MakeGlobal(isConditionScript: true, gameInputAllowed: true);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => global.Hold("Key_Space", 500));
        Assert.Contains("condition scripts", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Wait_ConditionScript_ThrowsInvalidOperation()
    {
        var global = MakeGlobal(isConditionScript: true, gameInputAllowed: true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => global.Wait(100));
    }

    [Fact]
    public async Task SetClipboard_ConditionScript_ThrowsInvalidOperation()
    {
        var global = MakeGlobal(isConditionScript: true, gameInputAllowed: true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => global.SetClipboard("text"));
    }

    // ── Permission guard ─────────────────────────────────────────────────────

    [Fact]
    public async Task Press_NoPermission_ThrowsInvalidOperation()
    {
        var global = MakeGlobal(isConditionScript: false, gameInputAllowed: false);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => global.Press("Key_Space"));
        Assert.Contains("Allow Game Input", ex.Message);
    }

    [Fact]
    public async Task Hold_NoPermission_ThrowsInvalidOperation()
    {
        var global = MakeGlobal(isConditionScript: false, gameInputAllowed: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => global.Hold("Key_Space", 500));
    }

    [Fact]
    public async Task Wait_NoPermission_ThrowsInvalidOperation()
    {
        var global = MakeGlobal(isConditionScript: false, gameInputAllowed: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => global.Wait(100));
    }

    [Fact]
    public async Task SetClipboard_NoPermission_ThrowsInvalidOperation()
    {
        var global = MakeGlobal(isConditionScript: false, gameInputAllowed: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => global.SetClipboard("text"));
    }

    // ── PressBinding — unknown key returns false ─────────────────────────────

    [Fact]
    public async Task PressBinding_UnknownAction_ReturnsFalse()
    {
        var binds = new Mock<IBindsReader>();
        binds.Setup(b => b[It.IsAny<string>()]).Returns((KeyBinding?)null);
        var clipboard = new Mock<IClipboardService>();
        var global = new ScriptInputGlobal(binds.Object, clipboard.Object, 1.0,
            isConditionScript: false, gameInputAllowed: true);

        var result = await global.PressBinding("NonExistentAction");
        Assert.False(result);
    }

    [Fact]
    public async Task PressBinding_BindingWithUnmappedKey_ReturnsFalse()
    {
        var binds = new Mock<IBindsReader>();
        binds.Setup(b => b["SomeAction"]).Returns(new KeyBinding { PrimaryKey = "Key_UNMAPPED_XXXXX" });
        var clipboard = new Mock<IClipboardService>();
        var global = new ScriptInputGlobal(binds.Object, clipboard.Object, 1.0,
            isConditionScript: false, gameInputAllowed: true);

        var result = await global.PressBinding("SomeAction");
        Assert.False(result);
    }

    // ── Press — unknown key name returns false (no SendInput) ────────────────

    [Fact]
    public async Task Press_UnknownKeyName_ReturnsFalse()
    {
        var global = MakeGlobal(isConditionScript: false, gameInputAllowed: true);
        var result = await global.Press("Key_UNMAPPED_XYZ");
        Assert.False(result);
    }
}
