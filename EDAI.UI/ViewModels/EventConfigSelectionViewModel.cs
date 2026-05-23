using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.UI.Services;

namespace EDAI.UI.ViewModels;

public sealed partial class EventConfigSelectionViewModel : ObservableObject
{
    private readonly IEventConfigurationRepository _repo;
    private readonly ICategoryRepository _categoryRepo;
    private readonly INavigationService _navigation;
    private readonly IConfigExportService _exportService;
    private readonly IFileDialogService _fileDialogs;
    private readonly IDialogService _dialogs;

    public ObservableCollection<EventConfigRowViewModel> Rows { get; } = [];
    public ICollectionView RowsView { get; }

    public ObservableCollection<CategoryModel> Categories { get; } = [];

    [ObservableProperty] private CategoryModel _selectedCategory = CategoryModel.All;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private EventConfigRowViewModel? _selectedRow;

    public EventConfigSelectionViewModel(
        IEventConfigurationRepository repo,
        ICategoryRepository categoryRepo,
        INavigationService navigation,
        IConfigExportService exportService,
        IFileDialogService fileDialogs,
        IDialogService dialogs)
    {
        _repo = repo;
        _categoryRepo = categoryRepo;
        _navigation = navigation;
        _exportService = exportService;
        _fileDialogs = fileDialogs;
        _dialogs = dialogs;

        RowsView = CollectionViewSource.GetDefaultView(Rows);
        RowsView.Filter = ApplyFilter;
    }

    public async Task LoadAsync()
    {
        // Reset selection before clearing so the two-way ComboBox binding never
        // pushes null back through SelectedCategory while the collection is empty.
        SelectedCategory = CategoryModel.All;
        Rows.Clear();
        Categories.Clear();
        Categories.Add(CategoryModel.All);

        var cats = await _categoryRepo.GetAllAsync();
        foreach (var c in cats) Categories.Add(c);

        var configs = await _repo.GetAllAsync();
        foreach (var m in configs) Rows.Add(new EventConfigRowViewModel(m));
    }

    partial void OnSelectedCategoryChanged(CategoryModel value) => RowsView.Refresh();
    partial void OnSearchTextChanged(string value) => RowsView.Refresh();

    private bool ApplyFilter(object obj)
    {
        if (obj is not EventConfigRowViewModel row) return false;

        if (SelectedCategory != null && SelectedCategory != CategoryModel.All && row.CategoryName != SelectedCategory.Name)
            return false;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var search = SearchText.Trim();
            if (!row.Title.Contains(search, StringComparison.OrdinalIgnoreCase) &&
                !row.TriggerEvent.Contains(search, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    [RelayCommand]
    private async Task SaveEnabled(EventConfigRowViewModel row)
    {
        await _repo.SetEnabledAsync(row.Id, row.IsEnabled);
        row.IsPendingSave = false;
    }

    [RelayCommand]
    private void CancelEnabled(EventConfigRowViewModel row)
    {
        row.IsEnabled = !row.IsEnabled;
        row.IsPendingSave = false;
    }

    [RelayCommand]
    private void NewConfig() =>
        _navigation.ShowEventConfigEdit(null, async () => await LoadAsync());

    [RelayCommand]
    private void EditConfig(EventConfigRowViewModel? row)
    {
        if (row == null) return;
        _navigation.ShowEventConfigEdit(row.Id, async () => await LoadAsync());
    }

    [RelayCommand]
    private void TestConfig(EventConfigRowViewModel? row) =>
        _navigation.ShowTest(row?.Id);

    [RelayCommand]
    private async Task DeleteConfig(EventConfigRowViewModel? row)
    {
        if (row == null) return;
        if (!_dialogs.Confirm("Delete Configuration", $"Delete '{row.Title}'? This cannot be undone."))
            return;
        await _repo.DeleteAsync(row.Id);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DuplicateConfig(EventConfigRowViewModel? row)
    {
        if (row == null) return;
        var original = await _repo.GetByIdAsync(row.Id);
        if (original == null) return;

        var title = await ResolveUniqueTitleAsync(original.Title, "Copy", excludePipelineId: null);

        var copy = new EventConfigurationModel
        {
            PipelineId             = Guid.NewGuid(),
            LastModified           = DateTime.UtcNow,
            Title                  = title,
            Description            = original.Description,
            CategoryId             = original.CategoryId,
            IsEnabled              = original.IsEnabled,
            TriggerEvent           = original.TriggerEvent,
            TriggerConditionScript = original.TriggerConditionScript,
            TriggerTimeoutMs       = original.TriggerTimeoutMs,
            Prompt                 = original.Prompt,
            DisplayTitle           = original.DisplayTitle,
            AnnounceTitle          = original.AnnounceTitle,
            ShowOverlayNotification   = original.ShowOverlayNotification,
            ProcessingType         = original.ProcessingType,
            ProcessScript          = original.ProcessScript,
            ModelOverride          = original.ModelOverride,
            TestTriggerJson        = original.TestTriggerJson,
            TtsVoiceMode           = original.TtsVoiceMode,
            TtsVoiceOverride       = original.TtsVoiceOverride,
            TtsRateBase            = original.TtsRateBase,
            TtsRateVariability     = original.TtsRateVariability,
            TtsPitchBase           = original.TtsPitchBase,
            TtsPitchVariability    = original.TtsPitchVariability,
            AiIncludeStatus        = original.AiIncludeStatus,
            AiIncludeNavRoute      = original.AiIncludeNavRoute,
            AiIncludeMarket        = original.AiIncludeMarket,
            AiIncludeOutfitting    = original.AiIncludeOutfitting,
            AiIncludeShipyard      = original.AiIncludeShipyard,
            AiIncludeShipLocker    = original.AiIncludeShipLocker,
            AiIncludeModulesInfo   = original.AiIncludeModulesInfo,
            AiSessionKeys          = [.. original.AiSessionKeys],
        };

        await _repo.AddAsync(copy);
        await LoadAsync();
    }

    // Returns a title that doesn't collide with any existing config.
    // If baseName is free it's returned as-is; otherwise "baseName - suffix",
    // "baseName - suffix (2)", etc. are tried until one is free.
    // excludePipelineId skips the config with that PipelineId when checking collisions
    // (used when updating an existing config so it doesn't collide with itself).
    private async Task<string> ResolveUniqueTitleAsync(string baseName, string suffix, Guid? excludePipelineId)
    {
        var all = await _repo.GetAllAsync();
        var taken = all
            .Where(c => excludePipelineId == null || c.PipelineId != excludePipelineId)
            .Select(c => c.Title)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!taken.Contains(baseName)) return baseName;

        var candidate = $"{baseName} - {suffix}";
        if (!taken.Contains(candidate)) return candidate;

        for (int i = 2; ; i++)
        {
            candidate = $"{baseName} - {suffix} ({i})";
            if (!taken.Contains(candidate)) return candidate;
        }
    }

    [RelayCommand]
    private void OpenScriptDesigner() => _navigation.ShowScriptDesigner();

    [RelayCommand]
    private void ManageCategories() =>
        _navigation.ShowCategoryManagement(async () => await LoadAsync());

    [RelayCommand]
    private async Task ExportConfig(EventConfigRowViewModel? row)
    {
        if (row == null) return;

        var config = await _repo.GetByIdAsync(row.Id);
        if (config == null) return;

        var safeName = string.Concat(config.Title.Split(Path.GetInvalidFileNameChars()));
        var path = _fileDialogs.SaveFile(
            title: "Export Configuration",
            defaultFileName: $"{safeName}.edai.json",
            filter: "EDAI Configuration (*.edai.json)|*.edai.json|JSON files (*.json)|*.json|All files (*.*)|*.*");

        if (path == null) return;

        try
        {
            var json = _exportService.Serialize(config);
            await File.WriteAllTextAsync(path, json);
        }
        catch (Exception ex)
        {
            _dialogs.ShowError("Export Error", $"Export failed:\n{ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ImportConfig()
    {
        var path = _fileDialogs.OpenFile(
            title: "Import Configuration",
            filter: "EDAI Configuration (*.edai.json)|*.edai.json|JSON files (*.json)|*.json|All files (*.*)|*.*");

        if (path == null) return;

        string json;
        try
        {
            json = await File.ReadAllTextAsync(path);
        }
        catch (Exception ex)
        {
            _dialogs.ShowError("Import Error", $"Could not read file:\n{ex.Message}");
            return;
        }

        var (valid, error, payload) = _exportService.Deserialize(json);
        if (!valid || payload == null)
        {
            _dialogs.ShowError("Import Error", $"Invalid configuration file:\n{error}");
            return;
        }

        // Check for an existing config with the same PipelineId.
        EventConfigurationModel? existing = null;
        if (payload.PipelineId != Guid.Empty)
            existing = await _repo.GetByPipelineIdAsync(payload.PipelineId);

        // If the existing config is newer than what we're importing, ask the user to confirm.
        if (existing != null && existing.LastModified > payload.LastModified)
        {
            if (!_dialogs.Confirm("Existing Config is Newer",
                    $"The existing configuration '{existing.Title}' was last modified on {existing.LastModified:g} UTC.\n" +
                    $"The configuration you are importing was last modified on {payload.LastModified:g} UTC.\n\n" +
                    $"The existing config is newer than the config you are trying to import. Do you wish to import anyway?"))
                return;
        }

        // Resolve category by name — create it if it doesn't exist yet.
        int? categoryId = null;
        if (!string.IsNullOrWhiteSpace(payload.CategoryName))
        {
            var cats = await _categoryRepo.GetAllAsync();
            var match = cats.FirstOrDefault(c =>
                string.Equals(c.Name, payload.CategoryName, StringComparison.OrdinalIgnoreCase));

            if (match != null)
            {
                categoryId = match.Id;
            }
            else
            {
                var created = await _categoryRepo.AddAsync(payload.CategoryName);
                categoryId = created.Id;
            }
        }

        if (existing != null)
        {
            // Update the existing record; preserve PipelineId, LastModified, and enabled state.
            var updated = new EventConfigurationModel
            {
                Id                     = existing.Id,
                PipelineId             = payload.PipelineId,
                LastModified           = payload.LastModified,
                Title                  = payload.Title,
                Description            = payload.Description,
                CategoryId             = categoryId,
                CategoryName           = payload.CategoryName,
                IsEnabled              = existing.IsEnabled, // don't silently disable a running config
                TriggerEvent           = payload.TriggerEvent,
                TriggerConditionScript = payload.TriggerConditionScript,
                TriggerTimeoutMs       = payload.TriggerTimeoutMs,
                ProcessingType         = payload.ProcessingType,
                ProcessScript          = payload.ProcessScript,
                Prompt                 = payload.Prompt,
                ModelOverride          = payload.ModelOverride,
                DisplayTitle           = payload.DisplayTitle,
                AnnounceTitle          = payload.AnnounceTitle,
                ShowOverlayNotification   = payload.ShowOverlayNotification,
                TtsVoiceMode           = payload.TtsVoiceMode,
                TtsVoiceOverride       = payload.TtsVoiceOverride,
                TtsRateBase            = payload.TtsRateBase,
                TtsRateVariability     = payload.TtsRateVariability,
                TtsPitchBase           = payload.TtsPitchBase,
                TtsPitchVariability    = payload.TtsPitchVariability,
                AiIncludeStatus        = payload.AiIncludeStatus,
                AiIncludeNavRoute      = payload.AiIncludeNavRoute,
                AiIncludeMarket        = payload.AiIncludeMarket,
                AiIncludeOutfitting    = payload.AiIncludeOutfitting,
                AiIncludeShipyard      = payload.AiIncludeShipyard,
                AiIncludeShipLocker    = payload.AiIncludeShipLocker,
                AiIncludeModulesInfo   = payload.AiIncludeModulesInfo,
                AiSessionKeys          = [.. payload.AiSessionKeys],
                Priority               = payload.Priority,
            };

            await _repo.UpdateAsync(updated);
            await LoadAsync();

            _dialogs.ShowInfo("Import Complete", $"'{payload.Title}' updated successfully.");
        }
        else
        {
            // New config — resolve any title conflict with a different existing config.
            var title = await ResolveUniqueTitleAsync(payload.Title, "Copy", excludePipelineId: payload.PipelineId);

            var newConfig = new EventConfigurationModel
            {
                PipelineId             = payload.PipelineId,
                LastModified           = payload.LastModified,
                Title                  = title,
                Description            = payload.Description,
                CategoryId             = categoryId,
                CategoryName           = payload.CategoryName,
                IsEnabled              = false, // require explicit enable after review
                TriggerEvent           = payload.TriggerEvent,
                TriggerConditionScript = payload.TriggerConditionScript,
                TriggerTimeoutMs       = payload.TriggerTimeoutMs,
                ProcessingType         = payload.ProcessingType,
                ProcessScript          = payload.ProcessScript,
                Prompt                 = payload.Prompt,
                ModelOverride          = payload.ModelOverride,
                DisplayTitle           = payload.DisplayTitle,
                AnnounceTitle          = payload.AnnounceTitle,
                ShowOverlayNotification   = payload.ShowOverlayNotification,
                TtsVoiceMode           = payload.TtsVoiceMode,
                TtsVoiceOverride       = payload.TtsVoiceOverride,
                TtsRateBase            = payload.TtsRateBase,
                TtsRateVariability     = payload.TtsRateVariability,
                TtsPitchBase           = payload.TtsPitchBase,
                TtsPitchVariability    = payload.TtsPitchVariability,
                AiIncludeStatus        = payload.AiIncludeStatus,
                AiIncludeNavRoute      = payload.AiIncludeNavRoute,
                AiIncludeMarket        = payload.AiIncludeMarket,
                AiIncludeOutfitting    = payload.AiIncludeOutfitting,
                AiIncludeShipyard      = payload.AiIncludeShipyard,
                AiIncludeShipLocker    = payload.AiIncludeShipLocker,
                AiIncludeModulesInfo   = payload.AiIncludeModulesInfo,
                AiSessionKeys          = [.. payload.AiSessionKeys],
                Priority               = payload.Priority,
            };

            await _repo.AddAsync(newConfig);
            await LoadAsync();

            _dialogs.ShowInfo("Import Complete",
                $"'{title}' imported successfully.\n\nThe configuration has been added as disabled — enable it when you're ready.");
        }
    }
}
