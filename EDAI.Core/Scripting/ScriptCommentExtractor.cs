namespace EDAI.Core.Scripting;

/// <summary>
/// Extracts the leading documentation comment block from a C# script for display as a
/// read-only description preview. Strips comment syntax so only the plain text remains.
///
/// Supported styles (whichever appears first at the top of the script):
///   // Single-line: a contiguous run of // lines at the start of the script.
///   /* Block */: the first /* ... */ block at the start of the script.
/// </summary>
public static class ScriptCommentExtractor
{
    public static string? ExtractLeadingComment(string? scriptSource)
    {
        if (string.IsNullOrWhiteSpace(scriptSource)) return null;

        var lines = scriptSource.Split('\n');

        // Try contiguous // lines at the top, skipping any leading blank lines.
        var slashLines = new List<string>();
        bool inComment = false;
        foreach (var raw in lines)
        {
            var trimmed = raw.TrimEnd('\r').Trim();
            if (trimmed.StartsWith("//"))
            {
                inComment = true;
                slashLines.Add(trimmed[2..].TrimStart());
            }
            else if (!inComment && string.IsNullOrEmpty(trimmed))
                continue;
            else
                break;
        }
        if (slashLines.Count > 0)
        {
            var text = string.Join(Environment.NewLine, slashLines).Trim();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        // Try /* */ block at the top.
        var source = scriptSource.TrimStart();
        if (!source.StartsWith("/*")) return null;

        var end = source.IndexOf("*/", 2, StringComparison.Ordinal);
        if (end < 0) return null;

        var block = source[2..end];
        var blockLines = block.Split('\n')
            .Select(l => l.TrimEnd('\r').Trim().TrimStart('*').Trim())
            .Where(l => !string.IsNullOrEmpty(l));

        var result = string.Join(Environment.NewLine, blockLines).Trim();
        return string.IsNullOrWhiteSpace(result) ? null : result;
    }
}
