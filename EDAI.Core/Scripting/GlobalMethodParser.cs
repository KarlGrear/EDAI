using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EDAI.Core.Scripting;

public sealed record GlobalMethodInfo(
    string ClassName,
    string MethodName,
    string Signature,
    string? Description
);

/// <summary>
/// Parses a global script class source and returns metadata for every public static method.
/// </summary>
public static class GlobalMethodParser
{
    public static IReadOnlyList<GlobalMethodInfo> Parse(string className, string source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return [];

        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        var results = new List<GlobalMethodInfo>();

        foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            var modifiers = method.Modifiers;
            if (!modifiers.Any(SyntaxKind.PublicKeyword) || !modifiers.Any(SyntaxKind.StaticKeyword))
                continue;

            results.Add(new GlobalMethodInfo(
                className,
                method.Identifier.Text,
                BuildSignature(method),
                ExtractSummary(method)));
        }

        return results;
    }

    private static string BuildSignature(MethodDeclarationSyntax method)
    {
        var parameters = string.Join(", ", method.ParameterList.Parameters.Select(p =>
            $"{p.Type} {p.Identifier.Text}"));
        return $"{method.ReturnType} {method.Identifier.Text}({parameters})";
    }

    private static string? ExtractSummary(MethodDeclarationSyntax method)
    {
        var docTrivia = method.GetLeadingTrivia()
            .Select(t => t.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>()
            .FirstOrDefault();

        if (docTrivia is null) return null;

        var summary = docTrivia.Content
            .OfType<XmlElementSyntax>()
            .FirstOrDefault(e => e.StartTag.Name.LocalName.Text == "summary");

        if (summary is null) return null;

        return string.Concat(
                summary.Content.OfType<XmlTextSyntax>()
                    .SelectMany(t => t.TextTokens)
                    .Select(t => t.ValueText))
            .Trim();
    }
}
