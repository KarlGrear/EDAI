using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.UI.Validators;
using Microsoft.Extensions.Logging;

namespace EDAI.UI.ViewModels;

public sealed partial class TestViewModel : ObservableValidator
{
    private readonly IJournalParser _parser;
    private readonly IPipelineOrchestrator _orchestrator;
    private readonly IOutputDispatcher _dispatcher;
    private readonly IEventConfigurationRepository _configRepo;
    private readonly ILogger<TestViewModel> _logger;

    [ObservableProperty]
    [CustomValidation(typeof(JsonValidator), nameof(JsonValidator.ValidateJsonLines))]
    private string _inputJson = string.Empty;
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private EventConfigurationModel? _selectedConfig;

    public ObservableCollection<ResponseDisplayItem> TestResponses { get; } = [];

    /// <summary>Null entry represents "All Configurations" (normal trigger-matched pipeline).</summary>
    public ObservableCollection<EventConfigurationModel?> Configs { get; } = [];

    public TestViewModel(
        IJournalParser parser,
        IPipelineOrchestrator orchestrator,
        IOutputDispatcher dispatcher,
        IEventConfigurationRepository configRepo,
        ILogger<TestViewModel> logger)
    {
        _parser = parser;
        _orchestrator = orchestrator;
        _dispatcher = dispatcher;
        _configRepo = configRepo;
        _logger = logger;

        _dispatcher.ResponseReceived += OnResponseReceived;
    }

    public async Task LoadAsync(int? preselectedConfigId = null)
    {
        Configs.Clear();
        Configs.Add(null); // "All Configurations"

        var all = await _configRepo.GetAllAsync();
        foreach (var c in all) Configs.Add(c);

        SelectedConfig = preselectedConfigId.HasValue
            ? all.FirstOrDefault(c => c.Id == preselectedConfigId.Value)
            : null;
    }

    [RelayCommand]
    private async Task RunTest()
    {
        if (IsRunning) return;
        IsRunning = true;
        TestResponses.Clear();

        try
        {
            var lines = ExtractJsonLines(InputJson);

            EventConfigurationModel? configToUse = SelectedConfig != null
                ? await _configRepo.GetByIdAsync(SelectedConfig.Id) ?? SelectedConfig
                : null;

            foreach (var line in lines)
            {
                var parsed = _parser.TryParse(line);
                if (parsed == null) continue;

                if (configToUse != null)
                    await _orchestrator.ProcessWithConfigAsync(parsed, configToUse);
                else
                    await _orchestrator.ProcessAsync(parsed);
            }
        }
        finally
        {
            IsRunning = false;
        }
    }

    // Supports both pretty-printed single-object JSON and JSONL (one object per line).
    private static IEnumerable<string> ExtractJsonLines(string input)
    {
        var trimmed = input.Trim();
        if (trimmed.StartsWith('{'))
        {
            string? compacted = TryCompact(trimmed);
            if (compacted != null)
                return [compacted];
        }

        return input.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string? TryCompact(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetRawText();
        }
        catch { return null; }
    }

    private void OnResponseReceived(object? sender, AiResponseReceivedEventArgs e)
    {
        var item = new ResponseDisplayItem
        {
            ConfigTitle = e.ConfigTitle,
            DisplayTitle = e.DisplayTitle,
            Text = e.DisplayedOutput,
            Timestamp = e.Timestamp,
        };
        System.Windows.Application.Current.Dispatcher.InvokeAsync(
            () => TestResponses.Insert(0, item));
    }
}
