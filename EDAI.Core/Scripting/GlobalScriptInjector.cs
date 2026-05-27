using System.Text;
using System.Text.RegularExpressions;
using EDAI.Core.Models;

namespace EDAI.Core.Scripting;

public static class GlobalScriptInjector
{
    private static readonly Regex UsingStaticRe = new(
        @"^[ \t]*using\s+static\s+(\w+)\s*;[ \t]*\r?$",
        RegexOptions.Compiled | RegexOptions.Multiline);

    // Assemble: inject class bodies for every `using static X;` directive that references a known
    // global, and move those directives to the very top so they precede all type declarations.
    // Roslyn requires using clauses before any other namespace-level elements (CS1529).
    public static string Assemble(string script, IReadOnlyList<GlobalScriptModel> enabledGlobals)
    {
        if (string.IsNullOrWhiteSpace(script) || enabledGlobals.Count == 0)
            return script;

        var lookup = enabledGlobals.ToDictionary(g => g.Name, StringComparer.Ordinal);
        var injected = new List<GlobalScriptModel>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (Match m in UsingStaticRe.Matches(script))
        {
            var name = m.Groups[1].Value;
            if (lookup.TryGetValue(name, out var global) && seen.Add(name))
                injected.Add(global);
        }

        if (injected.Count == 0) return script;

        // Strip the matched using static lines from the original script so they don't
        // appear a second time after the class bodies.
        var injectedNames = new HashSet<string>(injected.Select(g => g.Name), StringComparer.Ordinal);
        var strippedScript = UsingStaticRe.Replace(script, m =>
            injectedNames.Contains(m.Groups[1].Value) ? "" : m.Value);

        var sb = new StringBuilder();
        // 1. using static directives at the very top (before any type declarations)
        foreach (var global in injected)
            sb.AppendLine($"using static {global.Name};");
        sb.AppendLine();
        // 2. injected class bodies
        foreach (var global in injected)
        {
            sb.AppendLine(global.Script.TrimEnd());
            sb.AppendLine();
        }
        // 3. remainder of the original script
        sb.Append(strippedScript);
        return sb.ToString();
    }

    // Insert `using static ClassName;` after the leading comment block,
    // alphabetically among any existing using static lines.
    // Returns the script unchanged if the directive is already present.
    public static string InsertUsingStatic(string script, string className)
    {
        var directive = $"using static {className};";
        if (script.Contains(directive, StringComparison.Ordinal))
            return script;

        var lines = script.Split('\n');
        int commentEnd = FindCommentEndLine(lines);

        // Find the block of existing using static lines immediately after the comment
        int firstUsing = -1;
        int lastUsing  = -1;
        for (int i = commentEnd; i < lines.Length; i++)
        {
            var t = lines[i].TrimEnd('\r').Trim();
            if (IsUsingStaticLine(t))
            {
                if (firstUsing < 0) firstUsing = i;
                lastUsing = i;
            }
            else if (firstUsing >= 0 && !string.IsNullOrEmpty(t))
                break;
        }

        int insertAt;
        if (firstUsing < 0)
        {
            insertAt = commentEnd;
        }
        else
        {
            insertAt = lastUsing + 1;
            for (int i = firstUsing; i <= lastUsing; i++)
            {
                var existing = ExtractName(lines[i].TrimEnd('\r').Trim());
                if (existing != null &&
                    string.Compare(className, existing, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    insertAt = i;
                    break;
                }
            }
        }

        var lineList = lines.ToList();
        // Preserve the line-ending style of the surrounding lines
        var eol = lines.Length > 0 && lines[0].EndsWith('\r') ? "\r" : "";
        lineList.Insert(insertAt, directive + eol);
        return string.Join('\n', lineList);
    }

    // Returns all global class names referenced by `using static X;` in the script.
    public static IReadOnlyList<string> ParseReferencedNames(string script)
    {
        var names = new List<string>();
        foreach (Match m in UsingStaticRe.Matches(script))
            names.Add(m.Groups[1].Value);
        return names;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    // Returns the line index at which the leading comment block ends.
    private static int FindCommentEndLine(string[] lines)
    {
        bool sawComment = false;
        for (int i = 0; i < lines.Length; i++)
        {
            var t = lines[i].TrimEnd('\r').Trim();
            if (t.StartsWith("//"))
            {
                sawComment = true;
            }
            else if (!sawComment && string.IsNullOrEmpty(t))
            {
                continue; // leading blank lines before the comment
            }
            else
            {
                return i;
            }
        }
        return lines.Length;
    }

    private static bool IsUsingStaticLine(string trimmed) =>
        trimmed.StartsWith("using static ", StringComparison.Ordinal) && trimmed.EndsWith(';');

    private static string? ExtractName(string trimmed)
    {
        if (!IsUsingStaticLine(trimmed)) return null;
        return trimmed["using static ".Length..].TrimEnd(';').Trim();
    }
}
