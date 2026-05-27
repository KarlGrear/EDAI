namespace EDAI.Tests.Scripting;

public sealed class GlobalScriptInjectorTests
{
    // ── Assemble ─────────────────────────────────────────────────────────────

    [Fact]
    public void Assemble_NoGlobals_ReturnsScriptUnchanged()
    {
        var script = "var x = 1;";
        var result = GlobalScriptInjector.Assemble(script, []);
        Assert.Equal(script, result);
    }

    [Fact]
    public void Assemble_NoUsingStatics_ReturnsScriptUnchanged()
    {
        var script = "var x = 1;";
        var globals = new List<GlobalScriptModel>
        {
            new() { Name = "Helpers", Script = "public static class Helpers { }" },
        };
        var result = GlobalScriptInjector.Assemble(script, globals);
        Assert.Equal(script, result);
    }

    [Fact]
    public void Assemble_UsingStaticPresent_PrependsMatchingGlobal()
    {
        var script = "using static Helpers;\nvar x = MyFunc();";
        var globals = new List<GlobalScriptModel>
        {
            new() { Name = "Helpers", Script = "public static class Helpers { public static int MyFunc() => 42; }" },
        };
        var result = GlobalScriptInjector.Assemble(script, globals);
        // using static directives must precede type declarations (Roslyn CS1529)
        Assert.StartsWith("using static Helpers;", result);
        Assert.Contains("public static class Helpers", result);
    }

    [Fact]
    public void Assemble_MultipleUsings_PrependsBothInOrder()
    {
        var script = "using static Alpha;\nusing static Beta;\nvar x = 1;";
        var globals = new List<GlobalScriptModel>
        {
            new() { Name = "Alpha", Script = "public static class Alpha { }" },
            new() { Name = "Beta",  Script = "public static class Beta { }" },
        };
        var result = GlobalScriptInjector.Assemble(script, globals);
        var alphaPos = result.IndexOf("public static class Alpha");
        var betaPos  = result.IndexOf("public static class Beta");
        Assert.True(alphaPos < betaPos, "Alpha should be prepended before Beta (follows using order)");
    }

    [Fact]
    public void Assemble_UnreferencedGlobalNotIncluded()
    {
        var script = "using static Alpha;\nvar x = 1;";
        var globals = new List<GlobalScriptModel>
        {
            new() { Name = "Alpha",   Script = "public static class Alpha { }" },
            new() { Name = "Ignored", Script = "public static class Ignored { }" },
        };
        var result = GlobalScriptInjector.Assemble(script, globals);
        Assert.DoesNotContain("class Ignored", result);
    }

    [Fact]
    public void Assemble_DuplicateUsingStaticOnlyInjectsOnce()
    {
        var script = "using static Helpers;\nusing static Helpers;\nvar x = 1;";
        var globals = new List<GlobalScriptModel>
        {
            new() { Name = "Helpers", Script = "public static class Helpers { }" },
        };
        var result = GlobalScriptInjector.Assemble(script, globals);
        Assert.Equal(1, CountOccurrences(result, "public static class Helpers"));
    }

    [Fact]
    public void Assemble_EmptyScript_ReturnsUnchanged()
    {
        var globals = new List<GlobalScriptModel>
        {
            new() { Name = "Helpers", Script = "public static class Helpers { }" },
        };
        Assert.Equal("", GlobalScriptInjector.Assemble("", globals));
    }

    // ── InsertUsingStatic ────────────────────────────────────────────────────

    [Fact]
    public void InsertUsingStatic_EmptyScript_InsertsDirective()
    {
        var result = GlobalScriptInjector.InsertUsingStatic("", "Helpers");
        Assert.Contains("using static Helpers;", result);
    }

    [Fact]
    public void InsertUsingStatic_AlreadyPresent_ReturnsUnchanged()
    {
        var script = "using static Helpers;\nvar x = 1;";
        var result = GlobalScriptInjector.InsertUsingStatic(script, "Helpers");
        Assert.Equal(script, result);
    }

    [Fact]
    public void InsertUsingStatic_NoExistingUsings_InsertsAtTop()
    {
        var script = "var x = 1;";
        var result = GlobalScriptInjector.InsertUsingStatic(script, "Helpers");
        var lines = result.Split('\n');
        Assert.Equal("using static Helpers;", lines[0].TrimEnd('\r'));
    }

    [Fact]
    public void InsertUsingStatic_AfterLeadingComment_InsertsAfterComment()
    {
        var script = "// This is a description\nvar x = 1;";
        var result = GlobalScriptInjector.InsertUsingStatic(script, "Helpers");
        var lines = result.Split('\n');
        Assert.StartsWith("// This is a description", lines[0]);
        Assert.Equal("using static Helpers;", lines[1].TrimEnd('\r'));
    }

    [Fact]
    public void InsertUsingStatic_AlphabeticalOrdering_InsertsBeforeLater()
    {
        var script = "using static Zeta;\nvar x = 1;";
        var result = GlobalScriptInjector.InsertUsingStatic(script, "Alpha");
        var lines = result.Split('\n');
        Assert.Equal("using static Alpha;", lines[0].TrimEnd('\r'));
        Assert.Equal("using static Zeta;", lines[1].TrimEnd('\r'));
    }

    [Fact]
    public void InsertUsingStatic_AlphabeticalOrdering_InsertsAfterEarlier()
    {
        var script = "using static Alpha;\nvar x = 1;";
        var result = GlobalScriptInjector.InsertUsingStatic(script, "Zeta");
        var lines = result.Split('\n');
        Assert.Equal("using static Alpha;", lines[0].TrimEnd('\r'));
        Assert.Equal("using static Zeta;", lines[1].TrimEnd('\r'));
    }

    [Fact]
    public void InsertUsingStatic_AlphabeticalOrdering_InsertsBetween()
    {
        var script = "using static Alpha;\nusing static Zeta;\nvar x = 1;";
        var result = GlobalScriptInjector.InsertUsingStatic(script, "Mira");
        var lines = result.Split('\n');
        Assert.Equal("using static Alpha;", lines[0].TrimEnd('\r'));
        Assert.Equal("using static Mira;", lines[1].TrimEnd('\r'));
        Assert.Equal("using static Zeta;", lines[2].TrimEnd('\r'));
    }

    [Fact]
    public void InsertUsingStatic_MultiLineComment_InsertsAfterWholeBlock()
    {
        var script = "// Line one\n// Line two\nvar x = 1;";
        var result = GlobalScriptInjector.InsertUsingStatic(script, "Helpers");
        var lines = result.Split('\n');
        Assert.StartsWith("// Line one", lines[0]);
        Assert.StartsWith("// Line two", lines[1]);
        Assert.Equal("using static Helpers;", lines[2].TrimEnd('\r'));
    }

    // ── ParseReferencedNames ─────────────────────────────────────────────────

    [Fact]
    public void ParseReferencedNames_Empty_ReturnsEmptyList()
    {
        Assert.Empty(GlobalScriptInjector.ParseReferencedNames("var x = 1;"));
    }

    [Fact]
    public void ParseReferencedNames_SingleUsing_ReturnsSingleName()
    {
        var script = "using static Helpers;\nvar x = 1;";
        var names = GlobalScriptInjector.ParseReferencedNames(script);
        Assert.Single(names);
        Assert.Equal("Helpers", names[0]);
    }

    [Fact]
    public void ParseReferencedNames_MultipleUsings_ReturnsAllInOrder()
    {
        var script = "using static Alpha;\nusing static Beta;\nusing static Gamma;\n";
        var names = GlobalScriptInjector.ParseReferencedNames(script);
        Assert.Equal(["Alpha", "Beta", "Gamma"], names);
    }

    [Fact]
    public void ParseReferencedNames_IgnoresRegularUsing()
    {
        var script = "using System;\nusing static Helpers;\n";
        var names = GlobalScriptInjector.ParseReferencedNames(script);
        Assert.Single(names);
        Assert.Equal("Helpers", names[0]);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static int CountOccurrences(string text, string pattern)
    {
        int count = 0, index = 0;
        while ((index = text.IndexOf(pattern, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += pattern.Length;
        }
        return count;
    }
}
