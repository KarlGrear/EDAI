using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;

namespace EDAI.UI.ViewModels;

public sealed partial class HistoryViewModel : ObservableObject, IDisposable
{
    private readonly IResponseLogRepository _logRepo;
    private readonly IOutputDispatcher _dispatcher;
    private const int MaxHistory = 100;

    public ObservableCollection<HistoryItem> History { get; } = [];
    public ICollectionView HistoryView { get; }

    [ObservableProperty] private bool _isFiltered;

    private HashSet<HistoryItem>? _filterSet;

    public HistoryViewModel(IResponseLogRepository logRepo, IOutputDispatcher dispatcher)
    {
        _logRepo    = logRepo;
        _dispatcher = dispatcher;
        HistoryView = CollectionViewSource.GetDefaultView(History);
        _dispatcher.ResponseReceived += OnResponseReceived;
    }

    public async Task LoadAsync()
    {
        var records = await _logRepo.GetRecentAsync(MaxHistory);
        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            History.Clear();
            foreach (var r in records)
                History.Add(ToHistoryItem(r));
        });
    }

    public void ApplyFilter(IReadOnlyList<HistoryItem> items)
    {
        _filterSet = [..items];
        HistoryView.Filter = obj => obj is HistoryItem h && _filterSet.Contains(h);
        IsFiltered = true;
    }

    [RelayCommand]
    private void ClearFilter()
    {
        _filterSet = null;
        HistoryView.Filter = null;
        IsFiltered = false;
    }

    private void OnResponseReceived(object? sender, AiResponseReceivedEventArgs e)
    {
        var item = new HistoryItem
        {
            ConfigTitle         = e.ConfigTitle,
            DisplayedOutput     = e.DisplayedOutput,
            PromptSent          = e.PromptSent,
            RawAiResponse       = e.RawAiResponse,
            Timestamp           = e.Timestamp,
            TriggeringEventType = e.TriggeringEventType,
            TriggeringEventJson = e.TriggeringEventJson,
        };
        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            History.Insert(0, item);
            if (History.Count > MaxHistory)
                History.RemoveAt(History.Count - 1);
        });
    }

    private static HistoryItem ToHistoryItem(ResponseLogModel r) => new()
    {
        ConfigTitle         = r.ConfigTitle ?? $"Config #{r.EventConfigurationId}",
        DisplayedOutput     = r.DisplayedOutput,
        PromptSent          = r.PromptSent,
        RawAiResponse       = r.RawAiResponse,
        Timestamp           = r.Timestamp,
        TriggeringEventType = ParseEventType(r.TriggeringEventJson),
        TriggeringEventJson = r.TriggeringEventJson,
    };

    private static string ParseEventType(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("event", out var v)
                ? v.GetString() ?? string.Empty
                : string.Empty;
        }
        catch { return string.Empty; }
    }

    // 60s covers slow AI calls across multiple configs triggered by the same event,
    // while keeping distinct firings of the same event type separated.
    private static readonly TimeSpan MatchWindow = TimeSpan.FromSeconds(60);

    public IReadOnlyList<HistoryItem> FindMatchingItems(DateTime timestamp, string eventType)
    {
        if (History.Count == 0) return [];

        var windowEnd = timestamp.Add(MatchWindow);
        var matches = History
            .Where(h => h.TriggeringEventType == eventType
                     && h.Timestamp >= timestamp
                     && h.Timestamp <= windowEnd)
            .OrderBy(h => h.Timestamp)
            .ToList();
        if (matches.Count > 0) return matches;

        // Fallback: earliest response after the event fired regardless of type.
        var single = History.Where(h => h.Timestamp >= timestamp).MinBy(h => h.Timestamp)
            ?? History.MinBy(h => Math.Abs((h.Timestamp - timestamp).TotalMilliseconds));
        return single is null ? [] : [single];
    }

    public void Dispose() => _dispatcher.ResponseReceived -= OnResponseReceived;
}
