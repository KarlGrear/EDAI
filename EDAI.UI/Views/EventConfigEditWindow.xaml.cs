using System.Windows;
using EDAI.Core.Interfaces;
using EDAI.UI.Services;
using EDAI.UI.ViewModels;

namespace EDAI.UI.Views;

public partial class EventConfigEditWindow : Window
{
    private readonly EventConfigEditViewModel _viewModel;
    private readonly IScriptingService        _scriptingService;
    private readonly ISessionService          _sessionService;
    private readonly ISettingsRepository      _settingsRepo;
    private readonly IGlobalScriptRepository  _globalScriptRepo;
    private readonly SnippetBrowserWindow     _snippetBrowser;
    private readonly SnippetManagerWindow     _snippetManager;

    public EventConfigEditWindow(
        EventConfigEditViewModel viewModel,
        IScriptingService scriptingService,
        ISessionService sessionService,
        ISettingsRepository settingsRepo,
        IGlobalScriptRepository globalScriptRepo,
        SnippetBrowserWindow snippetBrowser,
        SnippetManagerWindow snippetManager)
    {
        _viewModel      = viewModel;
        _scriptingService = scriptingService;
        _sessionService = sessionService;
        _settingsRepo   = settingsRepo;
        _globalScriptRepo = globalScriptRepo;
        _snippetBrowser = snippetBrowser;
        _snippetManager = snippetManager;
        DataContext     = viewModel;
        InitializeComponent();
        _viewModel.CloseRequested += (_, _) => Close();

        viewModel.OpenScriptDesigner = (isProcessScript, existingScript, testTriggerJson) =>
        {
            var designerVm = new ScriptDesignerViewModel(
                _scriptingService, _sessionService, _globalScriptRepo);
            designerVm.Setup(isProcessScript, existingScript, testTriggerJson);

            // Apply button updates the parent form live without closing the designer
            designerVm.OnApplyEventScript = (script, testJson) =>
            {
                if (isProcessScript)
                    viewModel.ProcessScript = string.IsNullOrWhiteSpace(script) ? null : script;
                else
                    viewModel.TriggerConditionScript = string.IsNullOrWhiteSpace(script) ? null : script;
                if (!string.IsNullOrWhiteSpace(testJson))
                    viewModel.TestTriggerJson = testJson;
            };

            var window = new ScriptDesignerWindow(designerVm, _snippetBrowser, _snippetManager, _settingsRepo)
                { Owner = this };
            if (window.ShowDialog() == true)
                return (window.ResultScript, window.ResultTestJson);
            return null;
        };
    }

    public async Task LoadAsync(int? configId = null)
    {
        await _viewModel.LoadAsync(configId);
    }
}
