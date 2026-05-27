namespace EDAI.Tests.Scripting;

/// <summary>
/// Tests that compile and execute Roslyn scripts end-to-end through ScriptingService.
/// These are integration-style tests — first run is slower due to Roslyn JIT warm-up.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ScriptingServiceExecutionTests
{
    private readonly ScriptingService _service = new(NullLogger<ScriptingService>.Instance);

    private static ScriptGlobals MakeGlobals(string? triggerJson = null)
    {
        var session = new Mock<ISessionService>();
        session.Setup(s => s.ReadJson()).Returns((string?)null);
        return new ScriptGlobals(session.Object)
        {
            Trigger = triggerJson != null ? JsonNode.Parse(triggerJson) : null,
        };
    }

    // ── EvaluateConditionAsync ────────────────────────────────────────────────

    [Fact]
    public async Task EvaluateConditionAsync_ReturnTrue_ReturnsTrue()
    {
        var (passed, error) = await _service.EvaluateConditionAsync("return true;", MakeGlobals());
        Assert.True(passed);
        Assert.Null(error);
    }

    [Fact]
    public async Task EvaluateConditionAsync_ReturnFalse_ReturnsFalse()
    {
        var (passed, error) = await _service.EvaluateConditionAsync("return false;", MakeGlobals());
        Assert.False(passed);
        Assert.Null(error);
    }

    [Fact]
    public async Task EvaluateConditionAsync_ArithmeticComparison_ReturnsTrue()
    {
        var (passed, _) = await _service.EvaluateConditionAsync("return 2 + 2 == 4;", MakeGlobals());
        Assert.True(passed);
    }

    [Fact]
    public async Task EvaluateConditionAsync_EmptyScript_ReturnsTrue()
    {
        var (passed, error) = await _service.EvaluateConditionAsync("", MakeGlobals());
        Assert.True(passed);
        Assert.Null(error);
    }

    [Fact]
    public async Task EvaluateConditionAsync_AccessTriggerEventField_ReturnsTrue()
    {
        var globals = MakeGlobals("""{"event":"FSDJump","StarSystem":"Sol"}""");
        var (passed, _) = await _service.EvaluateConditionAsync(
            """return Trigger?["event"]?.ToString() == "FSDJump";""", globals);
        Assert.True(passed);
    }

    [Fact]
    public async Task EvaluateConditionAsync_AccessTriggerEventField_ReturnsFalse()
    {
        var globals = MakeGlobals("""{"event":"Docked"}""");
        var (passed, error) = await _service.EvaluateConditionAsync(
            """return Trigger?["event"]?.ToString() == "FSDJump";""", globals);
        Assert.False(passed);
        Assert.Null(error);
    }

    [Fact]
    public async Task EvaluateConditionAsync_NullTrigger_NullSafeReturnsTrue()
    {
        var globals = MakeGlobals(null);
        var (passed, _) = await _service.EvaluateConditionAsync("return Trigger == null;", globals);
        Assert.True(passed);
    }

    [Fact]
    public async Task EvaluateConditionAsync_SecurityViolation_ReturnsFalseWithError()
    {
        var (passed, error) = await _service.EvaluateConditionAsync(
            "var a = typeof(string).Assembly; return true;", MakeGlobals());
        Assert.False(passed);
        Assert.NotNull(error);
        Assert.Contains("Security violation", error);
    }

    [Fact]
    public async Task EvaluateConditionAsync_SameScriptTwice_UsesCachedCompilation()
    {
        var script = "return 1 == 1;";
        var globals = MakeGlobals();
        var (r1, _) = await _service.EvaluateConditionAsync(script, globals);
        var (r2, _) = await _service.EvaluateConditionAsync(script, globals);
        Assert.True(r1);
        Assert.True(r2);
    }

    [Fact]
    public async Task EvaluateConditionAsync_RuntimeException_ReturnsFalseWithError()
    {
        var (passed, error) = await _service.EvaluateConditionAsync(
            "throw new Exception(\"boom\"); return true;", MakeGlobals());
        Assert.False(passed);
        Assert.NotNull(error);
        Assert.Contains("Exception", error);
        Assert.Contains("boom", error);
    }

    // ── RunProcessScriptAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task RunProcessScriptAsync_SetsAnnouncement_ReturnsIt()
    {
        var globals = MakeGlobals();
        var result = await _service.RunProcessScriptAsync(
            """Result.Announcement = "Hello Commander";""", globals);
        Assert.Equal("Hello Commander", result.Announcement);
    }

    [Fact]
    public async Task RunProcessScriptAsync_SetsDisplay_ReturnsIt()
    {
        var globals = MakeGlobals();
        var result = await _service.RunProcessScriptAsync(
            """Result.Display = "Sol";""", globals);
        Assert.Equal("Sol", result.Display);
    }

    [Fact]
    public async Task RunProcessScriptAsync_SetsCustomField_ReturnsIt()
    {
        var globals = MakeGlobals();
        var result = await _service.RunProcessScriptAsync(
            """Result["risk"] = "critical";""", globals);
        Assert.Equal("critical", result["risk"]);
    }

    [Fact]
    public async Task RunProcessScriptAsync_EmptyScript_ReturnsEmptyResult()
    {
        var globals = MakeGlobals();
        var result = await _service.RunProcessScriptAsync("", globals);
        Assert.Null(result.Announcement);
        Assert.Null(result.Display);
    }

    [Fact]
    public async Task RunProcessScriptAsync_SecurityViolation_SetsError()
    {
        var globals = MakeGlobals();
        var result = await _service.RunProcessScriptAsync(
            """var a = typeof(string).Assembly; Result.Announcement = "bad";""", globals);
        Assert.Null(result.Announcement);
        Assert.NotNull(result.Error);
        Assert.Contains("Security violation", result.Error);
    }

    [Fact]
    public async Task RunProcessScriptAsync_UsesTriggerData_ComputesDerivedValue()
    {
        var globals = MakeGlobals("""{"event":"FSDJump","StarSystem":"Sol"}""");
        var result = await _service.RunProcessScriptAsync(
            """
            var system = Trigger?["StarSystem"]?.ToString() ?? "Unknown";
            Result.Announcement = $"Arrived at {system}";
            """, globals);
        Assert.Equal("Arrived at Sol", result.Announcement);
    }

    [Fact]
    public async Task RunProcessScriptAsync_RuntimeException_SetsError()
    {
        var globals = MakeGlobals();
        var result = await _service.RunProcessScriptAsync(
            "throw new Exception(\"boom\");", globals);
        Assert.Null(result.Announcement);
        Assert.NotNull(result.Error);
        Assert.Contains("Exception", result.Error);
        Assert.Contains("boom", result.Error);
    }

    // ── RunForTestAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task RunForTestAsync_ConditionScript_ReturnsTrueString()
    {
        var globals = MakeGlobals();
        var result = await _service.RunForTestAsync("return true;", isProcessScript: false, globals);
        Assert.Equal("true", result);
    }

    [Fact]
    public async Task RunForTestAsync_ConditionScript_ReturnsFalseString()
    {
        var globals = MakeGlobals();
        var result = await _service.RunForTestAsync("return false;", isProcessScript: false, globals);
        Assert.Equal("false", result);
    }

    [Fact]
    public async Task RunForTestAsync_ProcessScript_ReturnsJsonResult()
    {
        var globals = MakeGlobals();
        var result = await _service.RunForTestAsync(
            """Result.Announcement = "test";""", isProcessScript: true, globals);
        Assert.Contains("\"Announcement\"", result);
        Assert.Contains("\"test\"", result);
    }

    [Fact]
    public async Task RunForTestAsync_SecurityViolation_ThrowsInvalidOperationException()
    {
        var globals = MakeGlobals();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.RunForTestAsync(
                "var a = typeof(string).Assembly; return true;",
                isProcessScript: false,
                globals));
    }

    [Fact]
    public async Task RunForTestAsync_ProcessScript_RuntimeException_ReturnsErrorString()
    {
        var globals = MakeGlobals();
        var result = await _service.RunForTestAsync(
            "throw new System.InvalidOperationException(\"boom\");",
            isProcessScript: true,
            globals);
        Assert.Contains("InvalidOperationException", result);
        Assert.Contains("boom", result);
    }

    [Fact]
    public async Task RunForTestAsync_ConditionScript_RuntimeException_ReturnsErrorString()
    {
        var globals = MakeGlobals();
        var result = await _service.RunForTestAsync(
            "throw new System.InvalidOperationException(\"boom\"); return true;",
            isProcessScript: false,
            globals);
        Assert.Contains("InvalidOperationException", result);
        Assert.Contains("boom", result);
    }

    [Fact]
    public async Task RunForTestAsync_ProcessScript_NullDereference_ReturnsErrorString()
    {
        var globals = MakeGlobals();
        var result = await _service.RunForTestAsync(
            "string s = null; Result.Display = s.ToUpper();",
            isProcessScript: true,
            globals);
        Assert.Contains("NullReferenceException", result);
    }

    [Fact]
    public async Task RunForTestAsync_EmptyConditionScript_ReturnsFalseString()
    {
        var globals = MakeGlobals();
        var result = await _service.RunForTestAsync("", isProcessScript: false, globals);
        Assert.Equal("false", result);
    }

    [Fact]
    public async Task RunForTestAsync_EmptyProcessScript_ReturnsEmptyJson()
    {
        var globals = MakeGlobals();
        var result = await _service.RunForTestAsync("", isProcessScript: true, globals);
        Assert.Equal("{}", result);
    }

    // ── RunGlobalTestAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task RunGlobalTestAsync_EmptyClassSource_ReturnsNoScriptMessage()
    {
        var result = await _service.RunGlobalTestAsync("", "1 + 1");
        Assert.Equal("No script to run.", result);
    }

    [Fact]
    public async Task RunGlobalTestAsync_EmptyTestExpression_ReturnsEnterExpressionMessage()
    {
        var result = await _service.RunGlobalTestAsync("public static class H { }", "");
        Assert.Equal("Enter a test expression above.", result);
    }

    [Fact]
    public async Task RunGlobalTestAsync_StringMethod_ReturnsResult()
    {
        var result = await _service.RunGlobalTestAsync(
            "public static class H { public static string Join(string a, string b) => a + \" \" + b; }",
            "H.Join(\"Hello\", \"World\")");
        Assert.Equal("Hello World", result);
    }

    [Fact]
    public async Task RunGlobalTestAsync_SecurityViolation_ThrowsInvalidOperationException()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.RunGlobalTestAsync(
                "public static class H { public static string Bad() => typeof(string).Assembly.FullName!; }",
                "H.Bad()"));
    }

    [Fact]
    public async Task RunGlobalTestAsync_NullExpressionResult_ReturnsNullString()
    {
        var result = await _service.RunGlobalTestAsync(
            "public static class H { public static string? Null() => null; }",
            "H.Null()");
        Assert.Equal("(null)", result);
    }

    [Fact]
    public async Task RunGlobalTestAsync_RuntimeException_ReturnsErrorString()
    {
        var result = await _service.RunGlobalTestAsync(
            "public static class H { public static string Boom() => throw new System.InvalidOperationException(\"crash\"); }",
            "H.Boom()");
        Assert.Contains("InvalidOperationException", result);
        Assert.Contains("crash", result);
    }

    // ── UpdateGlobalScripts ───────────────────────────────────────────────────

    [Fact]
    public async Task UpdateGlobalScripts_NoMatchingUsingStatic_ScriptRunsNormally()
    {
        // Globals that are not referenced by `using static X;` are not injected.
        // The script should still compile and run correctly.
        var global = new GlobalScriptModel
        {
            Name   = "NotUsed",
            Script = "public static class NotUsed { }",
        };
        _service.UpdateGlobalScripts([global]);

        var globals = MakeGlobals();
        var result  = await _service.RunProcessScriptAsync("Result.Announcement = \"ok\";", globals);
        Assert.Equal("ok", result.Announcement);
    }

    [Fact]
    public async Task UpdateGlobalScripts_EmptyList_DoesNotBreakScriptExecution()
    {
        _service.UpdateGlobalScripts([]);

        var globals = MakeGlobals();
        var result  = await _service.RunProcessScriptAsync(
            """Result.Announcement = "still works";""", globals);
        Assert.Equal("still works", result.Announcement);
    }
}
