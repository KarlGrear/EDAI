using EDAI.Core.Interfaces;

namespace EDAI.Core.Input;

internal sealed class NullClipboardService : IClipboardService
{
    public static readonly NullClipboardService Instance = new();
    private NullClipboardService() { }

    public string? GetText() => null;
    public Task SetTextAsync(string text) => Task.CompletedTask;
}
