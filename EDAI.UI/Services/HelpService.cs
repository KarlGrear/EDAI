using System.Diagnostics;
using System.IO;
using EDAI.Core.Interfaces;

namespace EDAI.UI.Services;

public class HelpService : IHelpService
{
    private const string WikiBaseUrl = "https://github.com/KarlGrear/EDAI/wiki/";

    public void Open(string page, string? anchor = null)
    {
        var url = BuildUrl(page, anchor);
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    private static string BuildUrl(string page, string? anchor)
    {
#if DEBUG
        // Only open local files when there's no anchor — file:// URIs with #fragments
        // are not handled by Process.Start and cause a Win32Exception.
        if (anchor == null)
        {
            var repoRoot = FindRepoRoot();
            if (repoRoot != null)
            {
                var filePath = Path.Combine(repoRoot, "docs", "wiki", page + ".md");
                if (File.Exists(filePath))
                    return new Uri(filePath).AbsoluteUri;
            }
        }
#endif
        var wikiUrl = WikiBaseUrl + page;
        return anchor != null ? $"{wikiUrl}#{anchor}" : wikiUrl;
    }

#if DEBUG
    private static string? FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "docs", "wiki")))
                return dir.FullName;
            dir = dir.Parent;
        }
        return null;
    }
#endif
}
