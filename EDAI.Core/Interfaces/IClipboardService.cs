namespace EDAI.Core.Interfaces;

/// <summary>
/// Clipboard read/write. Implemented in EDAI.UI so clipboard operations
/// run on the WPF dispatcher thread (STA required by OLE clipboard).
/// </summary>
public interface IClipboardService
{
    string? GetText();
    Task SetTextAsync(string text);
}
