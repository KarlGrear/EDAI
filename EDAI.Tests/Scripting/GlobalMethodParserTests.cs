using EDAI.Core.Scripting;

namespace EDAI.Tests.Scripting;

public sealed class GlobalMethodParserTests
{
    // ── Empty / whitespace input ──────────────────────────────────────────────

    [Fact]
    public void Parse_EmptySource_ReturnsEmpty()
    {
        var result = GlobalMethodParser.Parse("MyClass", "");
        Assert.Empty(result);
    }

    [Fact]
    public void Parse_WhitespaceSource_ReturnsEmpty()
    {
        var result = GlobalMethodParser.Parse("MyClass", "   \t\n  ");
        Assert.Empty(result);
    }

    // ── Method filtering ──────────────────────────────────────────────────────

    [Fact]
    public void Parse_PublicStaticMethods_AreReturned()
    {
        const string source = """
            public static class MyClass
            {
                public static void DoThing() { }
                public static string GetValue(int x) => x.ToString();
            }
            """;

        var result = GlobalMethodParser.Parse("MyClass", source);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, m => m.MethodName == "DoThing");
        Assert.Contains(result, m => m.MethodName == "GetValue");
    }

    [Fact]
    public void Parse_NonPublicMethods_AreExcluded()
    {
        const string source = """
            public static class MyClass
            {
                private static void Hidden() { }
                protected static void AlsoHidden() { }
                internal static void InternalMethod() { }
                public static void Visible() { }
            }
            """;

        var result = GlobalMethodParser.Parse("MyClass", source);

        Assert.Single(result);
        Assert.Equal("Visible", result[0].MethodName);
    }

    [Fact]
    public void Parse_NonStaticPublicMethods_AreExcluded()
    {
        const string source = """
            public class MyClass
            {
                public void InstanceMethod() { }
                public static void StaticMethod() { }
            }
            """;

        var result = GlobalMethodParser.Parse("MyClass", source);

        Assert.Single(result);
        Assert.Equal("StaticMethod", result[0].MethodName);
    }

    // ── ClassName propagation ─────────────────────────────────────────────────

    [Fact]
    public void Parse_AllResultsHaveCorrectClassName()
    {
        const string source = """
            public static class Helpers
            {
                public static void A() { }
                public static void B() { }
            }
            """;

        var result = GlobalMethodParser.Parse("Helpers", source);

        Assert.All(result, m => Assert.Equal("Helpers", m.ClassName));
    }

    // ── Signature format ──────────────────────────────────────────────────────

    [Fact]
    public void Parse_VoidNoParams_SignatureIsCorrect()
    {
        const string source = """
            public static class C
            {
                public static void DoThing() { }
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Single(result);
        Assert.Equal("void DoThing()", result[0].Signature);
    }

    [Fact]
    public void Parse_ReturnTypeWithParams_SignatureIsCorrect()
    {
        const string source = """
            public static class C
            {
                public static string GetName(int id, bool flag) => "";
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Single(result);
        Assert.Equal("string GetName(int id, bool flag)", result[0].Signature);
    }

    [Fact]
    public void Parse_SingleParam_SignatureHasNoTrailingComma()
    {
        const string source = """
            public static class C
            {
                public static int Square(int x) => x * x;
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Single(result);
        Assert.Equal("int Square(int x)", result[0].Signature);
    }

    // ── XML doc comment extraction ────────────────────────────────────────────

    [Fact]
    public void Parse_MethodWithSummaryDoc_ExtractsDescription()
    {
        const string source = """
            public static class C
            {
                /// <summary>Computes the answer.</summary>
                public static int Compute() => 42;
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Single(result);
        Assert.Equal("Computes the answer.", result[0].Description);
    }

    [Fact]
    public void Parse_MethodWithoutDocComment_DescriptionIsNull()
    {
        const string source = """
            public static class C
            {
                public static void Undocumented() { }
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Single(result);
        Assert.Null(result[0].Description);
    }

    [Fact]
    public void Parse_MethodWithMultiLineSummary_ExtractsText()
    {
        const string source = """
            public static class C
            {
                /// <summary>
                /// First line.
                /// Second line.
                /// </summary>
                public static void Multi() { }
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Single(result);
        Assert.NotNull(result[0].Description);
        Assert.Contains("First line.", result[0].Description);
        Assert.Contains("Second line.", result[0].Description);
    }

    [Fact]
    public void Parse_DocCommentWithOtherTags_OnlySummaryIsExtracted()
    {
        const string source = """
            public static class C
            {
                /// <summary>Does the thing.</summary>
                /// <param name="x">The input value.</param>
                /// <returns>A string.</returns>
                public static string DoThing(int x) => x.ToString();
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Single(result);
        Assert.Equal("Does the thing.", result[0].Description);
    }

    // ── Method ordering ───────────────────────────────────────────────────────

    [Fact]
    public void Parse_PreservesDeclarationOrder()
    {
        const string source = """
            public static class C
            {
                public static void First() { }
                public static void Second() { }
                public static void Third() { }
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Equal(3, result.Count);
        Assert.Equal("First",  result[0].MethodName);
        Assert.Equal("Second", result[1].MethodName);
        Assert.Equal("Third",  result[2].MethodName);
    }

    // ── Async / Task return types ─────────────────────────────────────────────

    [Fact]
    public void Parse_AsyncMethod_IsIncluded()
    {
        const string source = """
            using System.Threading.Tasks;
            public static class C
            {
                public static async Task<string> FetchAsync(string url) => "";
            }
            """;

        var result = GlobalMethodParser.Parse("C", source);

        Assert.Single(result);
        Assert.Equal("FetchAsync", result[0].MethodName);
    }
}
