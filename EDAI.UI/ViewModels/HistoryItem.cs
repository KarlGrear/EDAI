using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EDAI.UI.ViewModels;

public sealed partial class HistoryItem : ObservableObject
{
    public required string ConfigTitle { get; init; }
    public required string? DisplayedOutput { get; init; }
    public required string PromptSent { get; init; }
    public required string RawAiResponse { get; init; }
    public required DateTime Timestamp { get; init; }
    public required string TriggeringEventType { get; init; }
    public required string TriggeringEventJson { get; init; }

    [ObservableProperty] private bool _isExpanded;
    [ObservableProperty] private bool _isJsonExpanded;

    public bool IsAiGenerated => !string.IsNullOrEmpty(PromptSent);

    public string TimestampDisplay => Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

    public string Summary
    {
        get
        {
            var text = DisplayedOutput ?? string.Empty;
            return text.Length > 100 ? text[..97] + "…" : text;
        }
    }

    public string FormattedTriggeringJson
    {
        get
        {
            if (string.IsNullOrEmpty(TriggeringEventJson)) return string.Empty;
            try
            {
                using var doc = JsonDocument.Parse(TriggeringEventJson);
                return JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions { WriteIndented = true });
            }
            catch { return TriggeringEventJson; }
        }
    }

    [RelayCommand]
    private void ToggleJson() => IsJsonExpanded = !IsJsonExpanded;
}
